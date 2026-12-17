using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Jira;

/// <summary>
/// The Jira page: which site and account, whether the site takes the API token, where to give it
/// one, and an issue looked up by its key, which proves the reads work before a runbook records
/// anything. With no Atlassian profile it says how to add one, or what was wrong with it.
/// </summary>
public sealed partial class JiraPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(JiraPageViewModel));

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => HasProfile
        ? [new(AppTexts.PaletteJira.Format(), Name, this, CheckCommand), new(AppTexts.PaletteJiraSearch.Format(), Name, this, SearchCommand)]
        : [];

    /// <summary>An Atlassian profile as the settings file holds it: laid out as the CLI's config, with its keys.</summary>
    public const string Example = /*lang=json,strict*/ """
        {
          "atlassian": {
            "default_profile": "work",
            "profiles": {
              "work": { "site": "contoso", "email": "you@contoso.example" }
            }
          }
        }
        """;

    private readonly AtlassianSession? session;
    private readonly TimeProvider clock;

    // The query the last search sent, which a change runs again.
    private string? searched;
    private readonly UiThread page = new();

    /// <summary>Makes the page over a profile's session, or without one.</summary>
    /// <param name="session">The Atlassian profile at work, or null when there is none.</param>
    /// <param name="settingsProblem">What was wrong with the settings file's Atlassian table, or null.</param>
    /// <param name="clock">Tells the time, for a plan of changes gone stale.</param>
    public JiraPageViewModel(AtlassianSession? session, Problem? settingsProblem, TimeProvider clock)
        : base("jira", AppTexts.JiraName.Format())
    {
        this.session = session;
        this.clock = clock;
        ProfileName = session?.Profile.Name ?? string.Empty;
        Site = session?.Profile.Site.Host ?? string.Empty;
        Email = session?.Profile.Email ?? string.Empty;
        SecretName = session?.Profile.SecretName ?? string.Empty;
        SettingsProblemText = settingsProblem?.Text ?? string.Empty;
        SettingsProblemHint = settingsProblem?.Hint ?? string.Empty;
        Text = string.Empty;
        Detail = string.Empty;
        IssueKey = string.Empty;
        LookUpText = string.Empty;
        LookUpHint = string.Empty;
        Mosts = Choice.Siblings(
            new Choice(50, AppTexts.JiraFirst.Format(new TextValue("count", 50))) { IsChosen = true },
            new Choice(200, AppTexts.JiraFirst.Format(new TextValue("count", 200))),
            new Choice(1000, AppTexts.JiraFirst.Format(new TextValue("count", 1000))));
        if (session is not null)
        {
            session.SignIn.StatusChanged += (_, _) => page.Run(() => Show(session.SignIn.Status));
            Show(session.SignIn.Status);
        }
        else
        {
            (Tone, Text) = (SignInTone.Quiet, AppTexts.JiraStateNoProfile.Format());
        }
    }

    /// <summary>Whether there is an Atlassian profile to work with.</summary>
    public bool HasProfile => session is not null;

    /// <summary>Whether there is none, so the page says how to add one.</summary>
    public bool HasNoProfile => session is null;

    /// <summary>Where a token comes from, and the name it is kept under.</summary>
    public string TokenWhereText => AppTexts.JiraTokenWhere.Format(new TextValue("name", SecretName));

    /// <summary>The profile's name.</summary>
    public string ProfileName { get; }

    /// <summary>The site's host, such as contoso.atlassian.net.</summary>
    public string Site { get; }

    /// <summary>The account's email.</summary>
    public string Email { get; }

    /// <summary>The name the token is kept under in the secret store.</summary>
    public string SecretName { get; }

    /// <summary>What was wrong with the settings file's Atlassian table, or empty.</summary>
    public string SettingsProblemText { get; }

    /// <summary>What to do about it, or empty.</summary>
    public string SettingsProblemHint { get; }

    /// <summary>Whether the settings file's Atlassian table could not be used.</summary>
    public bool HasSettingsProblem => SettingsProblemText.Length > 0;

    /// <summary>Where the sign-in stands.</summary>
    [ObservableProperty]
    public partial AtlassianState State { get; private set; }

    /// <summary>The colour of its dot.</summary>
    [ObservableProperty]
    public partial SignInTone Tone { get; private set; }

    /// <summary>Who the token reads as, or where the sign-in stands, in a few words.</summary>
    [ObservableProperty]
    public partial string Text { get; private set; }

    /// <summary>More: the site and account, or what is wrong and what to do.</summary>
    [ObservableProperty]
    public partial string Detail { get; private set; }

    /// <summary>Whether the site has taken the token.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LookUpCommand), nameof(SearchCommand), nameof(ReadProjectsCommand), nameof(ChangeIssueCommand), nameof(ChangeTickedCommand))]
    public partial bool IsSignedIn { get; private set; }

    /// <summary>Whether a token is kept for the profile.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ForgetCommand))]
    public partial bool HasToken { get; private set; }

    /// <summary>The key of the issue to look up.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LookUpCommand))]
    public partial string IssueKey { get; set; }

    /// <summary>The issue looked up, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIssue), nameof(UpdatedText), nameof(IssueFacts))]
    [NotifyCanExecuteChangedFor(nameof(ChangeIssueCommand))]
    public partial JiraIssue? Issue { get; private set; }

    /// <summary>What else is known of the issue shown: its type, priority, project, reporter, labels and when it was made.</summary>
    public IReadOnlyList<Pim.DetailFact> IssueFacts => Issue is { } issue ? JiraWords.Facts(issue) : [];

    /// <summary>Whether an issue has been looked up.</summary>
    public bool HasIssue => Issue is not null;

    /// <summary>When the issue last changed, in UTC, or empty.</summary>
    public string UpdatedText => Issue?.Updated?.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Why the last look-up failed, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLookUpProblem))]
    public partial string LookUpText { get; private set; }

    /// <summary>Whether the last look-up failed.</summary>
    public bool HasLookUpProblem => LookUpText.Length > 0;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    public partial string LookUpHint { get; private set; }

    /// <summary>The JQL query a search sends; the issues not done, newest change first, to start with.</summary>
    [ObservableProperty]
    public partial string JqlText { get; set; } = JiraQueries.Default;

    /// <summary>How many issues a search reads at most.</summary>
    public IReadOnlyList<Choice> Mosts { get; }

    /// <summary>The projects the account can see, once read: choosing one searches its issues not done.</summary>
    public ObservableCollection<JiraProject> Projects { get; } = [];

    /// <summary>Whether the projects have been read.</summary>
    [ObservableProperty]
    public partial bool HasProjects { get; private set; }

    /// <summary>The issues the last search found.</summary>
    public ObservableCollection<JiraIssueRowViewModel> Results { get; } = [];

    /// <summary>Whether the last search found any.</summary>
    [ObservableProperty]
    public partial bool HasResults { get; private set; }

    /// <summary>How many the last search found, or that it found none; empty before one.</summary>
    [ObservableProperty]
    public partial string SearchText { get; private set; } = string.Empty;

    /// <summary>Whether a search or a read of the projects is under way.</summary>
    [ObservableProperty]
    public partial bool IsSearching { get; private set; }

    /// <summary>Why the last search or read of the projects failed, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearchProblem))]
    public partial string SearchProblemText { get; private set; } = string.Empty;

    /// <summary>What to do about it, or empty.</summary>
    [ObservableProperty]
    public partial string SearchProblemHint { get; private set; } = string.Empty;

    /// <summary>Whether the last search or read of the projects failed.</summary>
    public bool HasSearchProblem => SearchProblemText.Length > 0;

    /// <summary>How many issues found are ticked, to change together.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTicked), nameof(ChangeTickedText))]
    [NotifyCanExecuteChangedFor(nameof(ChangeTickedCommand), nameof(UntickAllCommand))]
    public partial int TickedCount { get; private set; }

    /// <summary>Whether any are ticked.</summary>
    public bool HasTicked => TickedCount > 0;

    /// <summary>The words on the button that changes those ticked.</summary>
    public string ChangeTickedText => AppTexts.JiraChangeTicked.FormatCount(TickedCount);

    /// <summary>The change panel, while it is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChange))]
    [NotifyCanExecuteChangedFor(nameof(ChangeIssueCommand), nameof(ChangeTickedCommand))]
    public partial JiraChangeViewModel? Change { get; private set; }

    /// <summary>Whether the change panel is open.</summary>
    public bool HasChange => Change is not null;

    /// <summary>What a search found, in words: how many, none, or that there are more than were read.</summary>
    /// <param name="found">What it found.</param>
    /// <returns>The words.</returns>
    public static string Said(JiraSearch found) => found switch
    {
        null => throw new ArgumentNullException(nameof(found)),
        { Issues.Count: 0 } => AppTexts.JiraFoundNone.Format(),
        { More: true } => AppTexts.JiraFoundMore.Format(new TextValue("count", found.Issues.Count)),
        _ => AppTexts.JiraFound.FormatCount(found.Issues.Count),
    };

    /// <summary>Tone and words for a sign-in state.</summary>
    /// <param name="state">The state.</param>
    /// <returns>Its tone and words.</returns>
    public static (SignInTone Tone, string Words) Look(AtlassianState state) => state switch
    {
        AtlassianState.NotChecked => (SignInTone.Quiet, AppTexts.ShellSignInNotChecked.Format()),
        AtlassianState.Checking => (SignInTone.Busy, AppTexts.ShellSignInChecking.Format()),
        AtlassianState.SignedIn => (SignInTone.Good, string.Empty),
        AtlassianState.NoToken => (SignInTone.Attention, AppTexts.JiraStateNoToken.Format()),
        AtlassianState.Refused => (SignInTone.Attention, AppTexts.JiraStateRefused.Format()),
        AtlassianState.Failed => (SignInTone.Bad, AppTexts.JiraStateFailed.Format()),
        _ => (SignInTone.Quiet, state.ToString()),
    };

    [RelayCommand]
    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        if (session is not null)
        {
            using RootSpan command = Spans.StartRoot("jira check");
            _ = await session.SignIn.CheckAsync(cancellationToken);
        }
    }

    // The token comes from a password box, which cannot be bound: the view hands it over and
    // clears the box. It is never held here.
    [RelayCommand]
    private async Task UseTokenAsync(string? token, CancellationToken cancellationToken)
    {
        if (session is not null && !string.IsNullOrWhiteSpace(token))
        {
            using RootSpan command = Spans.StartRoot("jira token");
            _ = await session.SignIn.UseTokenAsync(token, cancellationToken);
        }
    }

    [RelayCommand(CanExecute = nameof(HasToken))]
    private void Forget()
    {
        session?.SignIn.Forget();
        Issue = null;
        Show([]);
        SearchText = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanLookUp))]
    private async Task LookUpAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("jira look up");
        (LookUpText, LookUpHint) = (string.Empty, string.Empty);
        try
        {
            Issue = await session!.Jira.IssueAsync(IssueKey, cancellationToken);
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            (Issue, LookUpText, LookUpHint) = (null, problem.Text, problem.Hint ?? string.Empty);
        }
    }

    private bool CanLookUp() => IsSignedIn && IssueKey.Trim().Length > 0;

    /// <summary>Searches with the query typed, as <c>ldo jira issues</c> does, reading at most the number chosen.</summary>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>When it is done.</returns>
    [RelayCommand(CanExecute = nameof(IsSignedIn))]
    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("jira issues");
        int most = Mosts.First(choice => choice.IsChosen).Value;
        searched = JqlText;
        await ReadAsync(
            async token =>
            {
                JiraSearch found = await session!.Jira.SearchAsync(searched, most, token);
                Show(found.Issues);
                SearchText = Said(found);
            },
            cancellationToken);
    }

    /// <summary>Reads the projects the account can see, as <c>ldo jira projects</c> does.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When it is done.</returns>
    [RelayCommand(CanExecute = nameof(IsSignedIn))]
    private async Task ReadProjectsAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("jira projects");
        await ReadAsync(
            async token =>
            {
                IReadOnlyList<JiraProject> projects = await session!.Jira.ProjectsAsync(token);
                Projects.Clear();
                foreach (JiraProject project in projects)
                {
                    Projects.Add(project);
                }

                HasProjects = true;
            },
            cancellationToken);
    }

    /// <summary>Searches a project's issues not done, as <c>ldo jira issues --project</c> does.</summary>
    /// <param name="project">The project.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>When it is done.</returns>
    [RelayCommand]
    private async Task ChooseProjectAsync(JiraProject? project, CancellationToken cancellationToken)
    {
        if (project is not null)
        {
            JqlText = JiraQueries.ForProject(project.Key);
            await SearchAsync(cancellationToken);
        }
    }

    [RelayCommand]
    private void ChooseMost(Choice? choice)
    {
        foreach (Choice most in Mosts)
        {
            most.IsChosen = ReferenceEquals(most, choice ?? Mosts[0]);
        }
    }

    /// <summary>Shows an issue the search found, as a look-up would.</summary>
    /// <param name="row">The issue.</param>
    [RelayCommand]
    private void ChooseIssue(JiraIssueRowViewModel? row)
    {
        if (row is not null)
        {
            (Issue, IssueKey, LookUpText, LookUpHint) = (row.Issue, row.Key, string.Empty, string.Empty);
        }
    }

    private bool CanChangeIssue() => IsSignedIn && HasIssue && Change is null;

    private bool CanChangeTicked() => IsSignedIn && HasTicked && Change is null;

    /// <summary>Opens the change panel for the issue shown.</summary>
    [RelayCommand(CanExecute = nameof(CanChangeIssue))]
    private void ChangeIssue() => Open([Results.FirstOrDefault(row => row.Key == Issue!.Key) ?? new JiraIssueRowViewModel(Issue!)]);

    /// <summary>Opens the change panel for every issue ticked.</summary>
    [RelayCommand(CanExecute = nameof(CanChangeTicked))]
    private void ChangeTicked() => Open([.. Results.Where(row => row.IsTicked)]);

    [RelayCommand(CanExecute = nameof(HasTicked))]
    private void UntickAll()
    {
        foreach (JiraIssueRowViewModel row in Results)
        {
            row.IsTicked = false;
        }
    }

    /// <summary>Closes the change panel, unless it is reading or sending.</summary>
    [RelayCommand]
    private void CloseChange()
    {
        if (Change is { IsBusy: false })
        {
            Change = null;
        }
    }

    private void Open(IReadOnlyList<JiraIssueRowViewModel> rows) =>
        Change = new JiraChangeViewModel(rows, session!, clock, () => AfterChangeAsync(CancellationToken.None));

    // What was changed is read again: the search, and the issue shown.
    private async Task AfterChangeAsync(CancellationToken cancellationToken)
    {
        if (searched is not null)
        {
            int most = Mosts.First(choice => choice.IsChosen).Value;
            await ReadAsync(async token => Show((await session!.Jira.SearchAsync(searched, most, token)).Issues), cancellationToken);
        }

        if (Issue is { } shown)
        {
            try
            {
                Issue = await session!.Jira.IssueAsync(shown.Key, cancellationToken);
            }
            catch (LdoException error)
            {
                Problem problem = Problem.From(error);
                (LookUpText, LookUpHint) = (problem.Text, problem.Hint ?? string.Empty);
            }
        }
    }

    // The issues found, those ticked before staying ticked.
    private void Show(IReadOnlyList<JiraIssue> issues)
    {
        HashSet<string> ticked = [.. Results.Where(row => row.IsTicked).Select(row => row.Key)];
        foreach (JiraIssueRowViewModel row in Results)
        {
            row.PropertyChanged -= OnRowChanged;
        }

        Results.Clear();
        foreach (JiraIssue issue in issues)
        {
            JiraIssueRowViewModel row = new(issue) { IsTicked = ticked.Contains(issue.Key) };
            row.PropertyChanged += OnRowChanged;
            Results.Add(row);
        }

        HasResults = Results.Count > 0;
        CountTicked();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(JiraIssueRowViewModel.IsTicked))
        {
            CountTicked();
        }
    }

    private void CountTicked() => TickedCount = Results.Count(row => row.IsTicked);

    // A search or a read of the projects: one at a time, and what goes wrong said under the query.
    private async Task ReadAsync(Func<CancellationToken, Task> read, CancellationToken cancellationToken)
    {
        IsSearching = true;
        (SearchProblemText, SearchProblemHint) = (string.Empty, string.Empty);
        try
        {
            await read(cancellationToken);
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            (SearchProblemText, SearchProblemHint) = (problem.Text, problem.Hint ?? string.Empty);
        }
        finally
        {
            IsSearching = false;
        }
    }

    private void Show(AtlassianStatus status)
    {
        (SignInTone tone, string words) = Look(status.State);
        State = status.State;
        Tone = tone;
        Text = status.Who?.DisplayName ?? words;
        Detail = status switch
        {
            { Problem: { } problem } => string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()),
            { Who: { } who } => AppTexts.JiraSignedInAs.Format(new TextValue("site", Site), new TextValue("name", who.DisplayName)),
            _ => string.Empty,
        };
        IsSignedIn = status.State == AtlassianState.SignedIn;
        HasToken = status.TokenKept;
    }
}
