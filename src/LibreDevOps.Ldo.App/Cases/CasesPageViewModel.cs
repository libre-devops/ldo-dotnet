using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;

namespace LibreDevOps.Ldo.App.Cases;

/// <summary>
/// The Cases page: Defender XDR's cases through Microsoft Graph's beta case management, the ones
/// Defender made for incidents and the ones people made, with how each stands against its service
/// levels, and for the case chosen its tasks and activity. Those past their service level are
/// marked on the page and the rail. It only reads.
/// </summary>
public sealed partial class CasesPageViewModel : PageViewModel, IPaletteActions
{
    private const int All = 0;
    private const int Sla = 1;
    private const int Unassigned = 2;
    private const int FromIncidents = 3;
    private const int ByPeople = 4;

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(CasesPageViewModel));
    private readonly CaseReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly ILinkOpener? opener;
    private IReadOnlyList<SecurityCase> all = [];

    // Which read of a case's tasks and activity is the latest: an earlier one that comes back late is let go.
    private int reading;

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="opener">Opens an incident in the Defender portal, when there is a browser to.</param>
    public CasesPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy, ILinkOpener? opener = null)
        : base("cases", AppTexts.CasesName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Cases;
        this.clock = clock;
        this.copy = copy;
        this.opener = opener;
        Shows = Choice.Siblings(
            new Choice(All, AppTexts.CasesShowAll.Format()) { IsChosen = true },
            new Choice(Sla, AppTexts.CasesShowSla.Format()),
            new Choice(Unassigned, AppTexts.CasesShowUnassigned.Format()),
            new Choice(FromIncidents, AppTexts.CasesShowIncidents.Format()),
            new Choice(ByPeople, AppTexts.CasesShowGeneric.Format()));
        CountText = AppTexts.CasesNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteCases.Format(), Name, this, ReadCommand),
    ];

    /// <summary>Which cases are shown.</summary>
    public IReadOnlyList<Choice> Shows { get; }

    /// <summary>Words every case shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The cases shown.</summary>
    public ObservableCollection<CaseRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are cases to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The case chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    [NotifyCanExecuteChangedFor(nameof(OpenInPortalCommand))]
    public partial CaseRowViewModel? Selected { get; private set; }

    /// <summary>Whether a case is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>The chosen case's tasks.</summary>
    public ObservableCollection<CaseTaskRowViewModel> Tasks { get; } = [];

    /// <summary>How many of its tasks are done, or that it has none.</summary>
    [ObservableProperty]
    public partial string TasksText { get; private set; } = string.Empty;

    /// <summary>The chosen case's comments and audit log, the newest first.</summary>
    public ObservableCollection<CaseActivityRowViewModel> Activity { get; } = [];

    /// <summary>Whether its tasks and activity are being read.</summary>
    [ObservableProperty]
    public partial bool IsReadingCase { get; private set; }

    /// <summary>Why its tasks and activity could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCaseWarning))]
    public partial string CaseWarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is such a warning.</summary>
    public bool HasCaseWarning => CaseWarningText.Length > 0;

    /// <summary>Whether an incident can be opened in the portal at all.</summary>
    public bool CanOpenPortal => opener is not null;

    /// <summary>How many cases were read, by kind and service level, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether cases are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the cases could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Reads every case the sign-in can see.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr cases list");
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            all = await reader.ListAsync(cancellationToken);
            Show();
        }
        catch (LdoException error)
        {
            WarningText = Said(error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChooseShow(Choice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            choice?.IsChosen = true;
            return;
        }

        foreach (Choice show in Shows)
        {
            show.IsChosen = ReferenceEquals(show, choice);
        }

        Show();
    }

    /// <summary>Chooses a case, reading its tasks and activity, or closes it when it is chosen again.</summary>
    /// <param name="row">The case.</param>
    /// <returns>When its tasks and activity are read.</returns>
    [RelayCommand]
    private Task ChooseAsync(CaseRowViewModel? row)
    {
        Selected = ReferenceEquals(row, Selected) ? null : row;
        return Selected is { } chosen ? ReadCaseAsync(chosen) : Task.CompletedTask;
    }

    /// <summary>Puts the chosen case's ID on the clipboard.</summary>
    [RelayCommand]
    private void CopyId()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Id)
                ? new ToastEventArgs(AppTexts.CasesIdCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    /// <summary>Opens the chosen case's incident in the Defender portal.</summary>
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void OpenInPortal()
    {
        if (Selected?.Case.IncidentUrl is { } address && opener?.Open(address) is false)
        {
            Toast(new ToastEventArgs(AppTexts.CasesNotOpened.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    private bool CanOpen() => opener is not null && Selected?.Case.IncidentUrl is not null;

    // The case's tasks and activity, read side by side; what comes back after another case was chosen is let go.
    private async Task ReadCaseAsync(CaseRowViewModel row)
    {
        int mine = ++reading;
        Tasks.Clear();
        Activity.Clear();
        TasksText = string.Empty;
        CaseWarningText = string.Empty;
        IsReadingCase = true;
        try
        {
            Task<IReadOnlyList<CaseTask>> tasks = reader.TasksAsync(row.Id, CancellationToken.None);
            Task<IReadOnlyList<CaseActivity>> activity = reader.ActivityAsync(row.Id, CancellationToken.None);
            await Task.WhenAll(tasks, activity);
            if (mine == reading)
            {
                Fill(await tasks, await activity);
            }
        }
        catch (LdoException error)
        {
            if (mine == reading)
            {
                CaseWarningText = Said(error);
            }
        }
        finally
        {
            if (mine == reading)
            {
                IsReadingCase = false;
            }
        }
    }

    private void Fill(IReadOnlyList<CaseTask> tasks, IReadOnlyList<CaseActivity> activity)
    {
        DateTimeOffset now = clock.GetUtcNow();
        foreach (CaseTask task in tasks)
        {
            Tasks.Add(new CaseTaskRowViewModel(task, clock.LocalTimeZone));
        }

        foreach (CaseActivity each in activity)
        {
            Activity.Add(new CaseActivityRowViewModel(each, now));
        }

        TasksText = tasks.Count > 0
            ? AppTexts.CasesTasksDone.FormatCount(tasks.Count, new TextValue("done", tasks.Count(task => task.IsDone)))
            : AppTexts.CasesNoTasks.Format();
    }

    private static string Said(LdoException error)
    {
        Problem problem = Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }

    // Shows what was read through the choice and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        DateTimeOffset now = clock.GetUtcNow();
        int show = Shows.First(choice => choice.IsChosen).Value;
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? chosen = Selected?.Id;
        List<CaseRowViewModel> rows = [.. all.Select(item => new CaseRowViewModel(item, now, clock.LocalTimeZone))];
        Rows.Clear();
        foreach (CaseRowViewModel row in rows.Where(row => Passes(row, show) && words.All(row.Holds)))
        {
            Rows.Add(row);
        }

        Selected = Rows.FirstOrDefault(row => row.Id == chosen);
        HasRows = Rows.Count > 0;
        int breached = rows.Count(row => row.SlaKey == "BREACHED");
        CountText = AppTexts.CasesCount.FormatCount(
            rows.Count,
            new TextValue("incidents", rows.Count(row => row.Case.Kind == CaseKind.Incident)),
            new TextValue("generic", rows.Count(row => row.Case.Kind == CaseKind.Generic)),
            new TextValue("breached", breached),
            new TextValue("risk", rows.Count(row => row.SlaKey == "RISK")),
            new TextValue("shown", Rows.Count));
        Mark = breached > 0 ? PageMark.Attention : PageMark.None;
        MarkText = breached > 0 ? AppTexts.CasesMark.FormatCount(breached) : string.Empty;
    }

    private static bool Passes(CaseRowViewModel row, int show) => show switch
    {
        Sla => row.NeedsLook,
        Unassigned => row.IsUnassigned,
        FromIncidents => row.Case.Kind == CaseKind.Incident,
        ByPeople => row.Case.Kind == CaseKind.Generic,
        _ => true,
    };
}
