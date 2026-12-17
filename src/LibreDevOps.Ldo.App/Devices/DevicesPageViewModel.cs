using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>
/// The Devices page: devices in Defender for Endpoint, looked up by name (one or a pasted list),
/// or those not seen for a week, a month or three. Choose one to see it across Defender, Entra ID
/// and Intune, with what looks wrong, its open alerts and its vulnerabilities. It only reads.
/// </summary>
public sealed partial class DevicesPageViewModel : PageViewModel, IPaletteActions, IFollowsStep
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(DevicesPageViewModel));
    private readonly MachineReader reader;
    private readonly DeviceFindingsReader findings;
    private readonly EntraDeviceReader entra;
    private readonly ManagedDeviceReader intune;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private int reading;
    private readonly Func<string, Task>? openTimeline;

    /// <summary>Makes the page.</summary>
    /// <param name="session">The profile's session: it reads its devices.</param>
    /// <param name="clock">The clock "how long ago" counts from.</param>
    /// <param name="copy">Puts text on the clipboard, and says whether it could.</param>
    /// <param name="openTimeline">Opens a device's timeline on its own page, or null where there is none.</param>
    public DevicesPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy, Func<string, Task>? openTimeline = null)
        : base("devices", AppTexts.DevicesName.Format())
    {
        this.openTimeline = openTimeline;
        ArgumentNullException.ThrowIfNull(session);
        reader = session.Machines;
        findings = session.DeviceFindings;
        entra = session.EntraDevices;
        intune = session.ManagedDevices;
        this.clock = clock;
        this.copy = copy;
        StaleChoices = [new StaleChoice(7), new StaleChoice(30) { IsChosen = true }, new StaleChoice(90)];
        CountText = AppTexts.DevicesNotRead.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteDevicesStale.Format(), Name, this, ReadStaleCommand),
    ];

    /// <summary>The "not seen for" chips.</summary>
    public IReadOnlyList<StaleChoice> StaleChoices { get; }

    /// <summary>The devices shown.</summary>
    public ObservableCollection<DeviceRowViewModel> Rows { get; } = [];

    /// <summary>The names to look up, as typed or pasted.</summary>
    [ObservableProperty]
    public partial string NamesText { get; set; } = string.Empty;

    /// <summary>What is wrong with the names, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNamesProblem))]
    public partial string NamesProblem { get; private set; } = string.Empty;

    /// <summary>Whether the names have a problem to show.</summary>
    public bool HasNamesProblem => NamesProblem.Length > 0;

    /// <summary>Whether it is reading.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>What was read: how many, and of what.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether any rows are shown.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>Why the devices could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether there is a warning to show.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>The device chosen, for the details panel.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial DeviceRowViewModel? Selected { get; set; }

    /// <summary>Whether a device is chosen.</summary>
    public bool HasSelected => Selected is not null;

    [RelayCommand]
    private void Choose(DeviceRowViewModel? row) => Selected = row == Selected ? null : row;

    /// <summary>The reads for a device chosen, started last: done when there are none.</summary>
    public Task FindingsRead { get; private set; } = Task.CompletedTask;

    // A device chosen has what Defender found on it, and its records in Entra and Intune, read once.
    partial void OnSelectedChanged(DeviceRowViewModel? value)
    {
        DeviceFindingsViewModel? found = value?.Findings is { IsRead: false } unread ? unread : null;
        DeviceRecordsViewModel? records = value?.Records is { IsRead: false } unreadRecords ? unreadRecords : null;
        if (found is not null || records is not null)
        {
            FindingsRead = ReadChosenAsync(found, records);
        }
    }

    private static async Task ReadChosenAsync(DeviceFindingsViewModel? found, DeviceRecordsViewModel? records)
    {
        using RootSpan command = Spans.StartRoot("devices show");
        await Task.WhenAll(found?.ReadAsync(CancellationToken.None) ?? Task.CompletedTask, records?.ReadAsync(CancellationToken.None) ?? Task.CompletedTask);
    }

    /// <summary>Whether a device's timeline can be opened from here.</summary>
    public bool CanOpenTimeline => openTimeline is not null;

    // Opens the chosen device's timeline on the Timeline page, by the name Defender knows it by.
    [RelayCommand]
    private Task OpenTimelineAsync(DeviceRowViewModel? row) =>
        openTimeline is { } open && (row ?? Selected) is { Machine: { } machine }
            ? open(machine.Name)
            : Task.CompletedTask;

    [RelayCommand]
    private void CopyId(DeviceRowViewModel? row)
    {
        if ((row ?? Selected) is { Machine: { } machine })
        {
            Toast(copy(machine.Id)
                ? new ToastEventArgs(AppTexts.DevicesIdCopied.Format(new TextValue("name", machine.Name)), false)
                : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LookUpAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> names = MachineNames.Split(NamesText);
        if (names.Count == 0)
        {
            NamesProblem = AppTexts.DevicesNamesMissing.Format();
            return;
        }

        NamesProblem = string.Empty;
        using RootSpan command = Spans.StartRoot("devices look up");
        await ReadAsync(
            async token =>
            {
                IReadOnlyList<MachineLookup> found = await reader.FindManyAsync(names, token);
                int missing = found.Count(lookup => !lookup.Found);
                Show([.. found.Select(lookup => new DeviceRowViewModel(lookup, clock.GetUtcNow(), clock.LocalTimeZone) { Findings = FindingsOf(lookup.Newest), Records = RecordsOf(lookup.Asked, lookup) })]);
                CountText = AppTexts.DevicesFound.Format(new TextValue("found", found.Count - missing), new TextValue("count", found.Count));
                Marked(missing, AppTexts.DevicesMarkMissing);
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public void Follow(RunbookStep origin)
    {
        if (origin is not DevicesStep devices)
        {
            return;
        }

        // The longest "not seen for" within the check's days, which holds every device it found;
        // the shortest when the check's is shorter still.
        StaleChoice within = StaleChoices.LastOrDefault(choice => choice.Days <= devices.Days) ?? StaleChoices[0];
        _ = ChooseStaleCommand.ExecuteAsync(within);
    }

    [RelayCommand]
    private Task ChooseStaleAsync(StaleChoice? choice)
    {
        if (choice is null)
        {
            return Task.CompletedTask;
        }

        foreach (StaleChoice other in StaleChoices)
        {
            other.IsChosen = ReferenceEquals(other, choice);
        }

        return ReadStaleCommand.ExecuteAsync(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReadStaleAsync(CancellationToken cancellationToken)
    {
        int days = StaleChoices.First(choice => choice.IsChosen).Days;
        using RootSpan command = Spans.StartRoot("devices stale");
        await ReadAsync(
            async token =>
            {
                IReadOnlyList<Machine> stale = await reader.StaleAsync(TimeSpan.FromDays(days), token);
                Show([.. stale.Select(machine => new DeviceRowViewModel(machine, clock.GetUtcNow(), clock.LocalTimeZone) { Findings = FindingsOf(machine), Records = RecordsOf(machine.Name, new MachineLookup(machine.Name, machine.Name, [machine])) })]);
                CountText = (stale.Count == 0 ? AppTexts.DevicesStaleNone : AppTexts.DevicesStaleCount).FormatCount(stale.Count, new TextValue("days", days));
                Marked(stale.Count, AppTexts.DevicesMarkStale);
            },
            cancellationToken);
    }

    // The newest read wins: an older one finishing later is dropped.
    private async Task ReadAsync(Func<CancellationToken, Task> read, CancellationToken cancellationToken)
    {
        int mine = Interlocked.Increment(ref reading);
        IsLoading = true;
        try
        {
            WarningText = string.Empty;
            await read(cancellationToken);
        }
        catch (InputException error) when (mine == reading)
        {
            NamesProblem = Problem.From(error) is { } problem ? string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()) : string.Empty;
        }
        catch (LdoException error) when (mine == reading)
        {
            Problem problem = Problem.From(error);
            WarningText = AppTexts.DevicesWarning.Format(new TextValue("problem", string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>())));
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

    private void Show(IReadOnlyList<DeviceRowViewModel> rows)
    {
        // The same record stays chosen: a name can have more than one, so it goes by Defender's id.
        string? chosen = Selected?.Key;
        Rows.Clear();
        foreach (DeviceRowViewModel row in rows)
        {
            Rows.Add(row);
        }

        HasRows = Rows.Count > 0;
        Selected = chosen is null ? null : Rows.FirstOrDefault(row => row.Key == chosen);
    }

    private DeviceFindingsViewModel? FindingsOf(Machine? machine) =>
        machine is null ? null : new DeviceFindingsViewModel(findings, machine.Id, clock);

    private DeviceRecordsViewModel RecordsOf(string name, MachineLookup defender) =>
        new(entra, intune, name, defender, clock);

    private void Marked(int count, TextEntry words)
    {
        Mark = count > 0 ? PageMark.Attention : PageMark.None;
        MarkText = count > 0 ? words.FormatCount(count) : string.Empty;
    }
}
