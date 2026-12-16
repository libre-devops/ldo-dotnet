using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Timeline;

/// <summary>
/// The Timeline page: one device's events, newest first, from Advanced Hunting's device tables, as
/// <c>ldo xdr timeline</c> reads them. The kinds chosen go into the query, so a busy device's image
/// loads need not crowd out its alerts; after a read they narrow what is shown, with words typed.
/// It only reads, and each read counts against the tenant's hunting quota.
/// </summary>
public sealed partial class TimelinePageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(TimelinePageViewModel));
    private readonly TimelineReader reader;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private DeviceTimeline? read;
    private string readWindow = string.Empty;
    private HashSet<string> readKinds = [];

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public TimelinePageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("timeline", AppTexts.TimelineName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Timelines;
        this.clock = clock;
        this.copy = copy;
        Windows = Choice.Siblings(
            new Choice(60, AppTexts.TimelineWindowHour.Format()),
            new Choice(1440, AppTexts.AlertsWindowDay.Format()) { IsChosen = true },
            new Choice(10080, AppTexts.AlertsWindowWeek.Format()),
            new Choice(43200, AppTexts.AlertsWindowMonth.Format()));
        Kinds = [.. TimelineKind.All.Select(kind => new KindChoice(kind, TimelineWords.Chip(kind)))];
        CountText = AppTexts.TimelineNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteTimeline.Format(), Name, this, null),
    ];

    /// <summary>The device: its FQDN, or its host name.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReadCommand))]
    public partial string DeviceText { get; set; } = string.Empty;

    /// <summary>How far back.</summary>
    public IReadOnlyList<Choice> Windows { get; }

    /// <summary>The kinds of event: asked for, then shown.</summary>
    public IReadOnlyList<KindChoice> Kinds { get; }

    /// <summary>Words every event shown must hold.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    /// <summary>The events shown.</summary>
    public ObservableCollection<TimelineRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are events to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>The event chosen, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial TimelineRowViewModel? Selected { get; private set; }

    /// <summary>Whether an event is chosen.</summary>
    public bool HasSelected => Selected is not null;

    /// <summary>How many were read, and how many are shown.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>What to know about what was read: the limit reached, a name devices share, kinds turned on since.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    public partial string NoteText { get; private set; } = string.Empty;

    /// <summary>Whether there is a note.</summary>
    public bool HasNote => NoteText.Length > 0;

    /// <summary>Whether events are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Why the events could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>Opens a device's timeline, as the Devices page asks.</summary>
    /// <param name="device">The device's name.</param>
    /// <returns>When it is read.</returns>
    public Task OpenAsync(string device)
    {
        DeviceText = device ?? string.Empty;
        return ReadCommand.ExecuteAsync(null);
    }

    private bool CanRead() => !string.IsNullOrWhiteSpace(DeviceText);

    /// <summary>Reads the device's events of the kinds on, over the window chosen.</summary>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>When they are read.</returns>
    [RelayCommand(CanExecute = nameof(CanRead))]
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("xdr timeline");
        Choice window = Windows.First(choice => choice.IsChosen);
        List<TimelineKind> kinds = [.. Kinds.Where(choice => choice.IsOn).Select(choice => choice.Kind)];
        IsLoading = true;
        WarningText = string.Empty;
        try
        {
            read = await reader.ReadAsync(DeviceText.Trim(), TimeSpan.FromMinutes(window.Value), kinds, cancellationToken);
            readWindow = window.Text;
            readKinds = [.. kinds.Select(kind => kind.Key)];
            Selected = null;
            Show();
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
    private void ChooseWindow(Choice? choice)
    {
        if (choice is null)
        {
            return;
        }

        foreach (Choice window in Windows)
        {
            window.IsChosen = ReferenceEquals(window, choice);
        }
    }

    [RelayCommand]
    private void ToggleKind(KindChoice? choice)
    {
        if (choice is null)
        {
            return;
        }

        choice.IsOn = !choice.IsOn;
        Show();
    }

    /// <summary>Chooses an event to see the rest of it, or closes it when it is chosen again.</summary>
    /// <param name="row">The event.</param>
    [RelayCommand]
    private void Choose(TimelineRowViewModel? row) => Selected = ReferenceEquals(row, Selected) ? null : row;

    /// <summary>Puts the chosen event's detail on the clipboard.</summary>
    [RelayCommand]
    private void CopyDetail()
    {
        if (Selected is { } row)
        {
            Toast(copy(row.Event.Detail)
                ? new ToastEventArgs(AppTexts.TimelineDetailCopied.Format(), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    partial void OnFilterTextChanged(string value) => Show();

    // Shows what was read through the kinds on and the words typed; the chosen one stays chosen if shown.
    private void Show()
    {
        if (read is not { } timeline)
        {
            return;
        }

        HashSet<string> on = [.. Kinds.Where(choice => choice.IsOn).Select(choice => choice.Kind.Key)];
        string[] words = FilterText.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        TimelineEvent? chosen = Selected?.Event;
        Rows.Clear();
        IEnumerable<TimelineRowViewModel> shown = timeline.Events
            .Where(found => on.Contains(found.Kind))
            .Select(found => new TimelineRowViewModel(found, clock.LocalTimeZone))
            .Where(row => words.All(row.Holds));
        foreach (TimelineRowViewModel row in shown)
        {
            Rows.Add(row);
        }

        foreach (KindChoice choice in Kinds)
        {
            choice.CountText = readKinds.Contains(choice.Kind.Key)
                ? timeline.Events.Count(found => found.Kind == choice.Kind.Key).ToString(CultureInfo.InvariantCulture)
                : string.Empty;
        }

        Selected = Rows.FirstOrDefault(row => ReferenceEquals(row.Event, chosen));
        HasRows = Rows.Count > 0;
        CountText = AppTexts.TimelineCount.FormatCount(
            timeline.Events.Count,
            new TextValue("device", timeline.Device),
            new TextValue("window", readWindow),
            new TextValue("shown", Rows.Count));
        NoteText = Note(timeline, on);
    }

    // The limit reached, a name devices share, and kinds turned on that the read did not ask for.
    private string Note(DeviceTimeline timeline, HashSet<string> on)
    {
        List<string> notes = [];
        if (timeline.Truncated)
        {
            notes.Add(AppTexts.TimelineTruncated.Format(new TextValue("limit", timeline.Limit.ToString("N0", CultureInfo.InvariantCulture))));
        }

        if (timeline.Devices.Count > 1)
        {
            notes.Add(AppTexts.TimelineShared.FormatCount(timeline.Devices.Count, new TextValue("devices", string.Join(", ", timeline.Devices))));
        }

        string[] unread = [.. Kinds.Where(choice => on.Contains(choice.Kind.Key) && !readKinds.Contains(choice.Kind.Key)).Select(choice => choice.Text)];
        if (unread.Length > 0)
        {
            notes.Add(AppTexts.TimelineReadAgain.Format(new TextValue("kinds", string.Join(", ", unread))));
        }

        return string.Join(' ', notes);
    }
}
