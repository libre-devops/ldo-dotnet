using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>
/// The Device checks page: a list of devices checked against what is expected of them across
/// Entra ID, Defender for Endpoint and Intune, as <c>ldo devices check</c> does, once or, as
/// <c>ldo devices watch</c> does, again every few minutes until every device meets every check.
/// A watch rechecks only the devices not yet there. It only reads.
/// </summary>
public sealed partial class DeviceChecksPageViewModel : PageViewModel, IPaletteActions
{
    private static readonly SpanSite Spans = new(AppTelemetry.Source, typeof(DeviceChecksPageViewModel));
    private readonly DeviceChecker checker;
    private readonly TimeProvider clock;
    private readonly Func<string, bool> copy;
    private readonly Dictionary<string, DeviceCheckReport> latest = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<DeviceCheck> checks = [];
    // Stops the watch going, or null with none: the watch owns its own cancellation.
    private Action? stopWatching;

    /// <summary>Makes the page for a profile.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="clock">The time now, and the wait between a watch's passes.</param>
    /// <param name="copy">Puts text on the clipboard, saying whether it could.</param>
    public DeviceChecksPageViewModel(ProfileSession session, TimeProvider clock, Func<string, bool> copy)
        : base("device-checks", AppTexts.DeviceChecksName.Format())
    {
        ArgumentNullException.ThrowIfNull(session);
        checker = session.DeviceChecks;
        this.clock = clock;
        this.copy = copy;
        IntervalChoice[] intervals = [new IntervalChoice(2), new IntervalChoice(5) { IsChosen = true }, new IntervalChoice(15)];
        foreach (IntervalChoice interval in intervals)
        {
            interval.Siblings = intervals;
        }

        Intervals = intervals;
        CountText = AppTexts.DeviceChecksNotRun.Format();
    }

    /// <inheritdoc />
    public IEnumerable<PaletteItem> PaletteActions =>
    [
        new(AppTexts.PaletteDeviceChecks.Format(), Name, this, CheckCommand),
    ];

    /// <summary>How long a watch waits between passes.</summary>
    public IReadOnlyList<IntervalChoice> Intervals { get; }

    /// <summary>The devices' names, as typed or pasted.</summary>
    [ObservableProperty]
    public partial string NamesText { get; set; } = string.Empty;

    /// <summary>Whether each should be in Entra ID, and enabled there.</summary>
    [ObservableProperty]
    public partial bool InEntra { get; set; } = true;

    /// <summary>Whether each should be onboarded to Defender.</summary>
    [ObservableProperty]
    public partial bool Onboarded { get; set; } = true;

    /// <summary>Whether Defender's health should be Active.</summary>
    [ObservableProperty]
    public partial bool Active { get; set; }

    /// <summary>Whether each should be enrolled in Intune.</summary>
    [ObservableProperty]
    public partial bool InIntune { get; set; }

    /// <summary>Whether Intune should rate each compliant.</summary>
    [ObservableProperty]
    public partial bool Compliant { get; set; }

    /// <summary>Whether Defender should find each one's antivirus signatures current.</summary>
    [ObservableProperty]
    public partial bool AntivirusUpToDate { get; set; }

    /// <summary>The oldest antivirus signature version allowed, such as 1.419.0.0, or empty for none.</summary>
    [ObservableProperty]
    public partial string SignatureAtLeast { get; set; } = string.Empty;

    /// <summary>The Defender tags each should have, split by commas or lines.</summary>
    [ObservableProperty]
    public partial string TagsText { get; set; } = string.Empty;

    /// <summary>The Defender device groups, by name, split by commas or lines.</summary>
    [ObservableProperty]
    public partial string DeviceGroupsText { get; set; } = string.Empty;

    /// <summary>The Entra groups each should be in, by object id or name, split by commas or lines.</summary>
    [ObservableProperty]
    public partial string GroupsText { get; set; } = string.Empty;

    /// <summary>Why what was given cannot be checked, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string Problem { get; private set; } = string.Empty;

    /// <summary>Whether what was given cannot be checked.</summary>
    public bool HasProblem => Problem.Length > 0;

    /// <summary>Why a pass failed, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string WarningText { get; private set; } = string.Empty;

    /// <summary>Whether a pass failed.</summary>
    public bool HasWarning => WarningText.Length > 0;

    /// <summary>The checks, each with how many devices meet it.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CheckColumnViewModel> Columns { get; private set; } = [];

    /// <summary>Each device, in the order given, with each check.</summary>
    public ObservableCollection<DeviceCheckRowViewModel> Rows { get; } = [];

    /// <summary>Whether there are rows to show.</summary>
    [ObservableProperty]
    public partial bool HasRows { get; private set; }

    /// <summary>How many devices meet every check.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Whether a pass is being made.</summary>
    [ObservableProperty]
    public partial bool IsChecking { get; private set; }

    /// <summary>Whether a watch is going: checking again every few minutes.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand))]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsWatching { get; private set; }

    /// <summary>Whether no watch is going, so one can start.</summary>
    public bool IsIdle => !IsWatching;

    /// <summary>Which pass a watch is on, and when the next is.</summary>
    [ObservableProperty]
    public partial string WatchText { get; private set; } = string.Empty;

    /// <summary>Checks every device once.</summary>
    /// <param name="cancellationToken">Stops the pass.</param>
    /// <returns>When it is done.</returns>
    [RelayCommand(CanExecute = nameof(CanCheck))]
    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        if (Prepared() is not { } asked)
        {
            return;
        }

        using RootSpan command = Spans.StartRoot("devices check");
        latest.Clear();
        await PassAsync(asked, asked.Names, cancellationToken);
    }

    private bool CanCheck() => !IsWatching;

    /// <summary>Checks the devices, then again every few minutes, only those not yet there, until every one is.</summary>
    /// <returns>When the watch ends.</returns>
    [RelayCommand]
    private async Task WatchAsync()
    {
        if (IsWatching || Prepared() is not { } asked)
        {
            return;
        }

        using CancellationTokenSource stop = new();
        stopWatching = stop.Cancel;
        IsWatching = true;
        latest.Clear();
        try
        {
            await WatchUntilDoneAsync(asked, stop.Token);
        }
        catch (OperationCanceledException)
        {
            WatchText = AppTexts.DeviceChecksWatchStopped.Format();
        }
        finally
        {
            stopWatching = null;
            IsWatching = false;
        }
    }

    /// <summary>Stops a watch.</summary>
    [RelayCommand]
    private void Stop() => stopWatching?.Invoke();

    /// <summary>Puts the results on the clipboard as CSV: a device a line, each check's status and detail.</summary>
    [RelayCommand]
    private void CopyResults()
    {
        if (Rows.Count == 0)
        {
            return;
        }

        StringBuilder text = new();
        text.AppendLine(string.Join(',', new[] { AppTexts.DeviceChecksDevice.Format() }.Concat(Columns.Select(column => column.Label)).Select(Csv)));
        foreach (DeviceCheckRowViewModel row in Rows)
        {
            text.AppendLine(string.Join(',', new[] { row.Name }.Concat(row.Cells.Select(cell => $"{cell.StatusKey}: {cell.Detail}")).Select(Csv)));
        }

        Toast(copy(text.ToString())
            ? new ToastEventArgs(AppTexts.DeviceChecksCopied.FormatCount(Rows.Count), false)
            : new ToastEventArgs(AppTexts.DevicesIdNotCopied.Format(), true));
    }

    [RelayCommand]
    private static void ChooseInterval(IntervalChoice? choice)
    {
        if (choice?.Siblings is { } all)
        {
            foreach (IntervalChoice other in all)
            {
                other.IsChosen = ReferenceEquals(other, choice);
            }
        }
    }

    private async Task WatchUntilDoneAsync(Asked asked, CancellationToken cancellationToken)
    {
        using RootSpan command = Spans.StartRoot("devices watch");
        for (int pass = 1; ; pass++)
        {
            List<string> pending = [.. asked.Names.Where(name => !latest.TryGetValue(name, out DeviceCheckReport? report) || !report.Complete)];
            bool passed = await PassAsync(asked, pending, cancellationToken);
            if (passed && Rows.All(row => row.Complete))
            {
                WatchText = AppTexts.DeviceChecksWatchDone.FormatCount(pass);
                Toast(new ToastEventArgs(AppTexts.DeviceChecksAllMet.Format(), false));
                return;
            }

            if (!passed && !HasWarning)
            {
                // What was given was refused, or the sign-in: another pass would fail the same way.
                return;
            }

            TimeSpan wait = TimeSpan.FromMinutes(Intervals.First(choice => choice.IsChosen).Minutes);
            DateTimeOffset next = TimeZoneInfo.ConvertTime(clock.GetUtcNow() + wait, clock.LocalTimeZone);
            WatchText = AppTexts.DeviceChecksWatchNext.Format(new TextValue("pass", pass), new TextValue("next", next.ToString("HH:mm", CultureInfo.InvariantCulture)));
            await Task.Delay(wait, clock, cancellationToken);
        }
    }

    // One pass over some of the devices, the rest kept as they were. False when it failed: a
    // refusal or a problem with what was given ends a watch, anything else is tried again.
    private async Task<bool> PassAsync(Asked asked, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        IsChecking = true;
        WarningText = string.Empty;
        try
        {
            IReadOnlyList<DeviceCheckReport> reports = await checker.CheckAsync(names, asked.Expectations, cancellationToken);
            foreach (DeviceCheckReport report in reports)
            {
                latest[report.Name] = report;
            }

            Show(asked);
            return true;
        }
        catch (InputException error)
        {
            Problem = Said(error);
            return false;
        }
        catch (ApiException error) when (error.Status is not (401 or 403) && IsWatching)
        {
            WarningText = AppTexts.DeviceChecksPassFailed.Format(new TextValue("problem", Said(error)));
            return false;
        }
        catch (LdoException error)
        {
            Problem = Said(error);
            return false;
        }
        finally
        {
            IsChecking = false;
        }
    }

    // What was typed, as names and expectations, or null with the problem said.
    private Asked? Prepared()
    {
        Problem = string.Empty;
        IReadOnlyList<string> names = MachineNames.Split(NamesText);
        if (names.Count == 0)
        {
            Problem = AppTexts.DevicesNamesMissing.Format();
            return null;
        }

        DeviceExpectations expectations = new()
        {
            InEntra = InEntra,
            Onboarded = Onboarded,
            Active = Active,
            InIntune = InIntune,
            Compliant = Compliant,
            AntivirusUpToDate = AntivirusUpToDate,
            SignatureAtLeast = SignatureAtLeast.Trim(),
            Tags = Listed(TagsText),
            DeviceGroups = Listed(DeviceGroupsText),
            Groups = Listed(GroupsText),
        };
        try
        {
            expectations.RequireSome();
        }
        catch (InputException error)
        {
            Problem = Said(error);
            return null;
        }

        checks = expectations.Checks;
        return new Asked(names, expectations);
    }

    private void Show(Asked asked)
    {
        Rows.Clear();
        foreach (DeviceCheckReport report in asked.Names.Select(name => latest.GetValueOrDefault(name)).OfType<DeviceCheckReport>())
        {
            Rows.Add(new DeviceCheckRowViewModel(report, checks));
        }

        HasRows = Rows.Count > 0;
        int complete = Rows.Count(row => row.Complete);
        Columns = [.. checks.Select(check => new CheckColumnViewModel(check, Rows.Count(row => row.Met(check.Key)), Rows.Count))];
        CountText = AppTexts.DeviceChecksCount.Format(new TextValue("met", complete), new TextValue("count", Rows.Count));
        int missing = Rows.Count - complete;
        Mark = missing > 0 ? PageMark.Attention : PageMark.None;
        MarkText = missing > 0 ? AppTexts.DeviceChecksMark.FormatCount(missing) : string.Empty;
    }

    // Tags and groups split by commas, semicolons or lines; a name can hold spaces.
    private static List<string> Listed(string typed)
    {
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        return [.. typed.Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(seen.Add)];
    }

    private static string Csv(string value) =>
        value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : value;

    private static string Said(LdoException error)
    {
        Problem problem = Core.Errors.Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }

    private sealed record Asked(IReadOnlyList<string> Names, DeviceExpectations Expectations);
}

/// <summary>One check, as a column, with how many devices meet it.</summary>
/// <param name="check">The check.</param>
/// <param name="met">How many meet it.</param>
/// <param name="count">How many devices there are.</param>
public sealed class CheckColumnViewModel(DeviceCheck check, int met, int count)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Label;

    /// <summary>The check's key.</summary>
    public string Key => check.Key;

    /// <summary>What it is, in words.</summary>
    public string Label { get; } = check.Label.ToString();

    /// <summary>How many meet it.</summary>
    public string CountText { get; } = AppTexts.DeviceChecksColumnCount.Format(new TextValue("met", met), new TextValue("count", count));

    /// <summary>Whether every device meets it.</summary>
    public bool AllMet { get; } = met == count;
}

/// <summary>One device's checks.</summary>
public sealed class DeviceCheckRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Makes the row.</summary>
    /// <param name="report">The device's checks.</param>
    /// <param name="checks">The checks, in the columns' order.</param>
    public DeviceCheckRowViewModel(DeviceCheckReport report, IReadOnlyList<DeviceCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(checks);
        Name = report.Name;
        Complete = report.Complete;
        Cells = [.. checks.Select(check => report.Outcome(check.Key) is { } outcome
            ? new CheckCellViewModel(check.Key, outcome.Status, outcome.Detail)
            : new CheckCellViewModel(check.Key, CheckStatus.Error, "-"))];
    }

    /// <summary>The device's name, as given.</summary>
    public string Name { get; }

    /// <summary>Whether it meets every check.</summary>
    public bool Complete { get; }

    /// <summary>Each check, in the columns' order.</summary>
    public IReadOnlyList<CheckCellViewModel> Cells { get; }

    /// <summary>Whether it meets a check.</summary>
    /// <param name="check">The check's key.</param>
    /// <returns>Whether it does.</returns>
    public bool Met(string check) => Cells.Any(cell => cell.Check == check && cell.Status == CheckStatus.Met);
}

/// <summary>One check on one device.</summary>
/// <param name="Check">The check's key.</param>
/// <param name="Status">How it went.</param>
/// <param name="Detail">What was found.</param>
public sealed record CheckCellViewModel(string Check, CheckStatus Status, string Detail)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFact.Format(new TextValue("label", Check), new TextValue("value", Detail));

    /// <summary>How it went, as the view's triggers and the copied text have it: MET, UNMET or ERROR.</summary>
    public string StatusKey { get; } = Status.ToString().ToUpperInvariant();
}

/// <summary>How long a watch waits between passes, on a chip.</summary>
public sealed partial class IntervalChoice : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Text;

    /// <summary>Makes the choice.</summary>
    /// <param name="minutes">How many minutes.</param>
    public IntervalChoice(int minutes)
    {
        Minutes = minutes;
        Text = AppTexts.DeviceChecksMinutes.Format(new TextValue("minutes", minutes));
    }

    /// <summary>How many minutes.</summary>
    public int Minutes { get; }

    /// <summary>What the chip says.</summary>
    public string Text { get; }

    /// <summary>The choices it is one of.</summary>
    public IReadOnlyList<IntervalChoice>? Siblings { get; set; }

    /// <summary>Whether it is chosen.</summary>
    [ObservableProperty]
    public partial bool IsChosen { get; set; }
}
