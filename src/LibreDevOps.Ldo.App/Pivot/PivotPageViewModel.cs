using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Pivot;

/// <summary>
/// The Pivot page: where addresses, files' hashes or users have been seen, as <c>ldo xdr pivot</c>
/// finds them, with one Advanced Hunting query over every Defender XDR table with a column for
/// them. It says which indicators were seen nowhere, and which tables and columns the tenant does
/// not have, so "not seen" is never said of somewhere not searched. For each sighting it gives a
/// hunt that shows its events. It only reads, and each search counts against the hunting quota.
/// </summary>
public sealed partial class PivotPageViewModel : PageViewModel, IPaletteActions
{
    /// <summary>The most indicators a note names before it counts the rest.</summary>
    public const int Listed = 10;

    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(PivotPageViewModel));
    private static readonly char[] Separators = [',', ' ', '\t', '\r', '\n', ';'];
    private readonly PivotReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly Action<string>? openHunt;

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    /// <param name="openHunt">Opens a query on the Hunting page, or null where there is none.</param>
    public PivotPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy, Action<string>? openHunt = null)
        : base("pivot", AppTexts.PivotName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Pivots;
        this.clock = clock;
        this.copy = copy;
        this.openHunt = openHunt;
        Kinds = Choice.Siblings(
            new Choice((int)PivotKind.Ip, AppTexts.PivotKindIp.Format()) { IsChosen = true },
            new Choice((int)PivotKind.Hash, AppTexts.PivotKindHash.Format()),
            new Choice((int)PivotKind.User, AppTexts.PivotKindUser.Format()));
        Windows = Choice.Siblings(
            new Choice(1, AppTexts.AlertsWindowDay.Format()),
            new Choice(7, AppTexts.AlertsWindowWeek.Format()) { IsChosen = true },
            new Choice(30, AppTexts.AlertsWindowMonth.Format()));
        CountText = AppTexts.PivotNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PalettePivot.Format(), Name, this, null),
    ];

    /// <summary>What the indicators are.</summary>
    public IReadOnlyList<Choice> Kinds { get; }

    /// <summary>How far back.</summary>
    public IReadOnlyList<Choice> Windows { get; }

    /// <summary>The indicators, one a line or separated by commas.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FindCommand))]
    public partial string IndicatorsText { get; set; } = string.Empty;

    /// <summary>Where they were seen.</summary>
    public ObservableCollection<PivotRowViewModel> Rows { get; } = [];

    /// <summary>Whether any were seen.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The sighting chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    [NotifyCanExecuteChangedFor(nameof(OpenHuntCommand))]
    public partial PivotRowViewModel? Selected { get; private set; }

    /// <summary>Whether a sighting is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>Whether a hunt can be opened on the Hunting page from here.</summary>
    public bool CanOpenHunt => openHunt is not null;

    /// <summary>How many were seen, and what was searched.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>The indicators seen nowhere, and what the tenant does not have to search.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    public partial string NoteText { get; private set; } = string.Empty;

    /// <summary>Whether there is a note.</summary>
    public bool HasNote => NoteText.Length > 0;

    /// <summary>Whether a search is running.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the search could not be run, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    private bool CanFind() => !string.IsNullOrWhiteSpace(IndicatorsText);

    /// <summary>Looks for the indicators over the window chosen.</summary>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>When it is done.</returns>
    [RelayCommand(CanExecute = nameof(CanFind))]
    private async Task FindAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr pivot");
        PivotKind kind = (PivotKind)Kinds.First(choice => choice.IsChosen).Value;
        Choice window = Windows.First(choice => choice.IsChosen);
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            string[] values = IndicatorsText.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            PivotFound found = await reader.FindAsync(kind, values, TimeSpan.FromDays(window.Value), cancellationToken);
            Show(found, window);
        }
        catch (LdoException error)
        {
            Problem problem = Problem.From(error);
            WarningText = string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChooseKind(Choice? choice) => Pick(Kinds, choice);

    [RelayCommand]
    private void ChooseWindow(Choice? choice) => Pick(Windows, choice);

    /// <summary>Chooses a sighting to see the rest of it and its hunt, or closes it when it is chosen again.</summary>
    /// <param name="row">The sighting.</param>
    [RelayCommand]
    private void Choose(PivotRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen sighting's hunt on the clipboard.</summary>
    [RelayCommand]
    private void CopyQuery()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Query)
                ? new ToastEventArgs(AppTexts.PivotQueryCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    private bool CanOpen() => openHunt is not null && Selected is not null;

    /// <summary>Opens the chosen sighting's hunt on the Hunting page, to run there.</summary>
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void OpenHunt()
    {
        if (Selected is { } row)
        {
            openHunt?.Invoke(row.Query);
        }
    }

    private static void Pick(IReadOnlyList<Choice> choices, Choice? chosen)
    {
        if (chosen is null)
        {
            return;
        }

        foreach (Choice choice in choices)
        {
            choice.IsChosen = ReferenceEquals(choice, chosen);
        }
    }

    private void Show(PivotFound found, Choice window)
    {
        DateTimeOffset now = clock.GetUtcNow();
        string ago = window.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "d";
        Dictionary<string, PivotIndicator> indicators = found.Plan.Indicators.ToDictionary(indicator => indicator.Given, StringComparer.Ordinal);
        Dictionary<string, PivotSearch> searches = found.Plan.Searches.ToDictionary(search => search.Table, StringComparer.Ordinal);
        Selected = null;
        Rows.Clear();
        foreach (PivotSighting sighting in found.Sightings)
        {
            Rows.Add(new PivotRowViewModel(sighting, indicators[sighting.Indicator], searches.GetValueOrDefault(sighting.Table), ago, now, clock.LocalTimeZone));
        }

        HasRows = Rows.Count > 0;
        int count = found.Plan.Indicators.Count;
        CountText = AppTexts.PivotCount.FormatCount(
            count,
            new TextValue("seen", count - found.NotSeen.Count),
            new TextValue("window", window.Text),
            new TextValue("columns", found.ColumnsSearched),
            new TextValue("tables", found.Searched.Count));
        NoteText = Note(found);
        if (found.Searched.Count == 0)
        {
            WarningText = AppTexts.PivotNothingSearched.Format(new TextValue("tables", string.Join(", ", found.Plan.Searches.Select(search => search.Table))));
        }
    }

    // The indicators seen nowhere, the tables the tenant does not have, and the columns its tables lack.
    private static string Note(PivotFound found)
    {
        List<string> notes = [];
        if (found.NotSeen.Count > 0)
        {
            string named = string.Join(", ", found.NotSeen.Take(Listed));
            int more = found.NotSeen.Count - Listed;
            notes.Add(AppTexts.PivotNotSeen.Format(new TextValue("indicators", more > 0 ? AppTexts.PivotAndMore.Format(new TextValue("named", named), new TextValue("more", more)) : named)));
        }

        if (found.MissingTables.Count > 0)
        {
            notes.Add(AppTexts.PivotMissingTables.Format(new TextValue("tables", string.Join(", ", found.MissingTables))));
        }

        if (found.MissingColumns.Count > 0)
        {
            notes.Add(AppTexts.PivotMissingColumns.Format(new TextValue("columns", string.Join(", ", found.MissingColumns))));
        }

        return string.Join(' ', notes);
    }
}
