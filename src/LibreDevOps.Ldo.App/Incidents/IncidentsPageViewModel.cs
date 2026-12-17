using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>
/// The incidents page: Defender XDR's queue, Sentinel's included, raised over a window, most
/// severe first. It only reads. The chips and the filter narrow what was read without reading
/// again; the window and the open chip read again. The rail says how many open high ones wait.
/// </summary>
public sealed partial class IncidentsPageViewModel : PageViewModel, IPaletteActions, IFollowsStep
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(IncidentsPageViewModel));
    private readonly ProfileSession session;
    private readonly IncidentReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private List<IncidentRowViewModel> read = [];
    private int reading;

    /// <summary>Makes the page over a profile's incidents. Nothing is read until <see cref="RefreshCommand" /> runs.</summary>
    /// <param name="session">The profile's session: it reads the queue, and plans and sends changes to it.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public IncidentsPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("incidents", AppTexts.IncidentsName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
        reader = session.Incidents;
        this.clock = clock;
        this.copy = copy;
        Windows = [.. HuntWindows.All.Where(window => window != HuntWindow.LastHour).Select(window => new HuntWindowChoice(window, AppTexts.IncidentsWindowTip) { IsChosen = window == HuntWindow.LastWeek })];
        Severities = [.. IncidentSeverities.Order.Select(severity => new SeverityChip(severity))];
        foreach (SeverityChip chip in Severities)
        {
            chip.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SeverityChip.IsOn))
                {
                    Show();
                }
            };
        }

        CountText = AppTexts.IncidentsNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions => [new(AppTexts.PaletteIncidents.Format(), Name, this, RefreshCommand)];

    /// <summary>The windows to choose from: the last day, week or month.</summary>
    public IReadOnlyList<HuntWindowChoice> Windows { get; }

    /// <summary>The window chosen.</summary>
    public HuntWindow Window => Windows.First(choice => choice.IsChosen).Window;

    /// <summary>The chips that show and hide each severity.</summary>
    public IReadOnlyList<SeverityChip> Severities { get; }

    /// <summary>The incidents shown: those read that the chips and the filter leave, most severe first.</summary>
    public ObservableCollection<IncidentRowViewModel> Rows { get; } = [];

    /// <summary>Whether only open incidents are read.</summary>
    [ObservableProperty]
    public partial bool OpenOnly { get; set; } = true;

    /// <summary>The words that narrow the rows.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>Whether the queue is being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>How many were read, in words.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>How many each service raised alerts in, in words.</summary>
    [ObservableProperty]
    public partial string SourcesText { get; private set; } = string.Empty;

    /// <summary>How many the chips and filter leave, in words.</summary>
    [ObservableProperty]
    public partial string ShownText { get; private set; } = string.Empty;

    /// <summary>Whether a chip or the filter hides some.</summary>
    [ObservableProperty]
    public partial bool IsFiltered { get; private set; }

    /// <summary>Whether any are shown.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>Why the queue could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether the queue could not be read.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>The incident chosen, whose details are shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial IncidentRowViewModel? Selected { get; set; }

    /// <summary>Whether an incident is chosen.</summary>
    public bool HasSelected => Selected is not null;

    partial void OnOpenOnlyChanged(bool value) => RefreshCommand.Execute(null);

    /// <inheritdoc />
    public void Follow(RunbookStep origin)
    {
        if (origin is not IncidentsStep incidents)
        {
            return;
        }

        // The page has no last hour: the last day holds it.
        HuntWindow window = incidents.Window == HuntWindow.LastHour ? HuntWindow.LastDay : incidents.Window;
        foreach (HuntWindowChoice each in Windows)
        {
            each.IsChosen = each.Window == window;
        }

        OnPropertyChanged(nameof(Window));
        IReadOnlyList<string> shown = incidents.Severity is null ? IncidentSeverities.Order : IncidentSeverities.From(incidents.Severity);
        foreach (SeverityChip chip in Severities)
        {
            chip.IsOn = shown.Contains(chip.Severity, StringComparer.Ordinal);
        }

        FilterText = string.Empty;
        if (OpenOnly == incidents.OpenOnly)
        {
            RefreshCommand.Execute(null);
        }
        else
        {
            // A change of it reads again by itself.
            OpenOnly = incidents.OpenOnly;
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    [RelayCommand]
    private void ChooseWindow(HuntWindowChoice? choice)
    {
        if (choice is null || choice.IsChosen)
        {
            return;
        }

        foreach (HuntWindowChoice each in Windows)
        {
            each.IsChosen = each == choice;
        }

        OnPropertyChanged(nameof(Window));
        RefreshCommand.Execute(null);
    }

    [RelayCommand]
    private void ClearFilters()
    {
        FilterText = string.Empty;
        foreach (SeverityChip chip in Severities)
        {
            chip.IsOn = true;
        }
    }

    // A click on the row chosen closes its details.
    /// <summary>How many incidents are ticked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTicked), nameof(ChangeTickedText))]
    [NotifyCanExecuteChangedFor(nameof(ChangeTickedCommand), nameof(UntickAllCommand))]
    public partial int TickedCount { get; private set; }

    /// <summary>Whether any are ticked.</summary>
    public bool HasTicked => TickedCount > 0;

    /// <summary>What the button for the ticked incidents says.</summary>
    public string ChangeTickedText => AppTexts.TriageChangeTicked.FormatCount(TickedCount);

    /// <summary>The change being made to incidents, while its overlay is open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTriage))]
    [NotifyCanExecuteChangedFor(nameof(ChangeCommand), nameof(ChangeTickedCommand))]
    public partial TriageViewModel? Triage { get; private set; }

    /// <summary>Whether the change overlay is open.</summary>
    public bool HasTriage => Triage is not null;

    [RelayCommand]
    private void Choose(IncidentRowViewModel? row) => Selected = row == Selected ? null : row;

    private bool CanChange(IncidentRowViewModel? row) => row is not null && Triage is null;

    private bool CanChangeTicked() => HasTicked && Triage is null;

    [RelayCommand(CanExecute = nameof(CanChange))]
    private void Change(IncidentRowViewModel? row)
    {
        if (row is not null)
        {
            Open([row]);
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangeTicked))]
    private void ChangeTicked() => Open([.. read.Where(row => row.IsTicked)]);

    [RelayCommand(CanExecute = nameof(HasTicked))]
    private void UntickAll()
    {
        foreach (IncidentRowViewModel row in read)
        {
            row.IsTicked = false;
        }
    }

    [RelayCommand]
    private void CloseTriage()
    {
        if (Triage is { IsBusy: false })
        {
            Triage = null;
        }
    }

    private void Open(IReadOnlyList<IncidentRowViewModel> rows)
    {
        if (Triage is null && rows.Count > 0)
        {
            Triage = new TriageViewModel(rows, session, clock, () => RefreshAsync(CancellationToken.None));
        }
    }

    [RelayCommand]
    private void CopyLink(IncidentRowViewModel? row)
    {
        if ((row ?? Selected) is { Incident.WebUrl: { } page } chosen)
        {
            Toast(copy(page.AbsoluteUri)
                ? new ToastEventArgs(AppTexts.IncidentsLinkCopied.Format(new TextValue("id", chosen.Id)), false)
                : new ToastEventArgs(AppTexts.IncidentsLinkNotCopied.Format(), true));
        }
    }

    // A read started while another is under way wins: the older one's answer is let go.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("incidents refresh");
        int mine = Interlocked.Increment(ref reading);
        HuntWindow window = Window;
        IncidentQuery query = new(clock.GetUtcNow() - HuntWindows.Length(window), OpenOnly, []);
        IsLoading = true;
        try
        {
            IReadOnlyList<Incident> incidents = await reader.ListAsync(query, cancellationToken);
            if (mine == reading)
            {
                Read(incidents, window, query.OpenOnly);
            }
        }
        catch (LdoException error) when (mine == reading)
        {
            Problem problem = Problem.From(error);
            WarningText = AppTexts.IncidentsWarning.Format(new TextValue("problem", string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>())));
        }
        catch (OperationCanceledException)
        {
            // A read stopped is left as it was.
        }
        finally
        {
            if (mine == reading)
            {
                IsLoading = false;
            }
        }
    }

    private void Read(IReadOnlyList<Incident> incidents, HuntWindow window, bool openOnly)
    {
        DateTimeOffset now = clock.GetUtcNow();

        // What was ticked stays ticked when the queue is read again.
        HashSet<string> ticked = [.. read.Where(row => row.IsTicked).Select(row => row.Id)];
        foreach (IncidentRowViewModel old in read)
        {
            old.PropertyChanged -= OnRowChanged;
        }

        read = [.. incidents.Select(incident => new IncidentRowViewModel(incident, now, clock.LocalTimeZone) { IsTicked = ticked.Contains(incident.Id) })];
        foreach (IncidentRowViewModel row in read)
        {
            row.PropertyChanged += OnRowChanged;
        }

        CountTicked();
        WarningText = string.Empty;
        TextValue span = new("span", HuntWindows.Span(window).ToString());
        CountText = read.Count switch
        {
            0 => (openOnly ? AppTexts.IncidentsNoneOpen : AppTexts.IncidentsNoneAll).Format(span),
            _ => (openOnly ? AppTexts.IncidentsCountOpen : AppTexts.IncidentsCountAll).FormatCount(read.Count, span),
        };
        IncidentSummary summary = IncidentSummary.Of([.. incidents]);
        foreach (SeverityChip chip in Severities)
        {
            chip.Counted(summary.BySeverity.FirstOrDefault(pair => pair.Key == chip.Severity).Value);
        }

        SourcesText = string.Join("  ·  ", summary.BySource.Select(pair => $"{pair.Key} {pair.Value}"));
        int high = incidents.Count(incident => incident.IsOpen && IncidentSeverities.Name(incident.Severity) == "high");
        Mark = high > 0 ? PageMark.Attention : PageMark.None;
        MarkText = high > 0 ? AppTexts.IncidentsMark.FormatCount(high) : string.Empty;
        Show();
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IncidentRowViewModel.IsTicked))
        {
            CountTicked();
        }
    }

    private void CountTicked() => TickedCount = read.Count(row => row.IsTicked);

    private void Show()
    {
        string? chosen = Selected?.Id;
        string word = FilterText.Trim();
        HashSet<string> hidden = [.. Severities.Where(chip => !chip.IsOn).Select(chip => chip.Severity)];
        Rows.Clear();
        foreach (IncidentRowViewModel row in read.Where(row => !hidden.Contains(row.Severity) && (word.Length == 0 || row.Holds(word))))
        {
            Rows.Add(row);
        }

        HasRows = Rows.Count > 0;
        IsFiltered = Rows.Count < read.Count;
        ShownText = AppTexts.IncidentsShown.Format(new TextValue("shown", Rows.Count), new TextValue("count", read.Count));

        // The incident chosen stays chosen while it is still shown.
        Selected = chosen is null ? null : Rows.FirstOrDefault(row => row.Id == chosen);
    }
}
