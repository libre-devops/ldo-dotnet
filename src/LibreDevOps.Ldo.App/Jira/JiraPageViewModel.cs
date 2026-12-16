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
    public IEnumerable<PaletteItem> PaletteActions => HasProfile ? [new(AppTexts.PaletteJira.Format(), Name, this, CheckCommand)] : [];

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
    private readonly UiThread page = new();

    /// <summary>Makes the page over a profile's session, or without one.</summary>
    /// <param name="session">The Atlassian profile at work, or null when there is none.</param>
    /// <param name="settingsProblem">What was wrong with the settings file's Atlassian table, or null.</param>
    public JiraPageViewModel(AtlassianSession? session, Problem? settingsProblem)
        : base("jira", AppTexts.JiraName.Format())
    {
        this.session = session;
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
    [NotifyCanExecuteChangedFor(nameof(LookUpCommand))]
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
    [NotifyPropertyChangedFor(nameof(HasIssue), nameof(UpdatedText))]
    public partial JiraIssue? Issue { get; private set; }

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
