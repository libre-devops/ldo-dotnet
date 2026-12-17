using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Devices;

/// <summary>
/// What Defender for Endpoint has found on the device chosen: its open alerts, newest first, and
/// its vulnerabilities, the most severe first. Each is read on its own, so one refused leaves the
/// other shown.
/// </summary>
public sealed partial class DeviceFindingsViewModel : ObservableObject
{
    /// <summary>How many vulnerabilities are listed: the rest are counted.</summary>
    public const int VulnerabilitiesShown = 25;

    private readonly DeviceFindingsReader reader;
    private readonly string machineId;
    private readonly TimeProvider clock;

    /// <summary>Makes the findings of one device, not yet read.</summary>
    /// <param name="reader">Reads them.</param>
    /// <param name="machineId">The device's Defender id.</param>
    /// <param name="clock">The time now, for how long ago an alert was raised.</param>
    public DeviceFindingsViewModel(DeviceFindingsReader reader, string machineId, TimeProvider clock)
    {
        this.reader = reader;
        this.machineId = machineId;
        this.clock = clock;
    }

    /// <summary>Whether they have been read, or are being read.</summary>
    public bool IsRead { get; private set; }

    /// <summary>Whether they are being read.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>The open alerts, newest first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<AlertLineViewModel> Alerts { get; private set; } = [];

    /// <summary>How many alerts are open, and how many resolved.</summary>
    [ObservableProperty]
    public partial string AlertsText { get; private set; } = string.Empty;

    /// <summary>The most severe vulnerabilities.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<VulnerabilityLineViewModel> Vulnerabilities { get; private set; } = [];

    /// <summary>How many vulnerabilities there are of each severity.</summary>
    [ObservableProperty]
    public partial string VulnerabilitiesText { get; private set; } = string.Empty;

    /// <summary>How many more there are than are listed, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMoreVulnerabilities))]
    public partial string MoreVulnerabilitiesText { get; private set; } = string.Empty;

    /// <summary>Whether there are more vulnerabilities than are listed.</summary>
    public bool HasMoreVulnerabilities => MoreVulnerabilitiesText.Length > 0;

    /// <summary>Why the alerts could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAlertsProblem))]
    public partial string AlertsProblem { get; private set; } = string.Empty;

    /// <summary>Whether the alerts could not be read.</summary>
    public bool HasAlertsProblem => AlertsProblem.Length > 0;

    /// <summary>Why the vulnerabilities could not be read, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVulnerabilitiesProblem))]
    public partial string VulnerabilitiesProblem { get; private set; } = string.Empty;

    /// <summary>Whether the vulnerabilities could not be read.</summary>
    public bool HasVulnerabilitiesProblem => VulnerabilitiesProblem.Length > 0;

    /// <summary>Reads the alerts and the vulnerabilities, side by side.</summary>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>When both are done.</returns>
    public async Task ReadAsync(CancellationToken cancellationToken)
    {
        IsRead = true;
        IsLoading = true;
        try
        {
            await Task.WhenAll(ReadAlertsAsync(cancellationToken), ReadVulnerabilitiesAsync(cancellationToken));
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ReadAlertsAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<MachineAlert> all = await reader.AlertsAsync(machineId, cancellationToken);
            DateTimeOffset now = clock.GetUtcNow();
            Alerts = [.. all.Where(alert => !alert.IsResolved).Select(alert => new AlertLineViewModel(alert, now))];
            int resolved = all.Count - Alerts.Count;
            AlertsText = (Alerts.Count, resolved) switch
            {
                (0, 0) => AppTexts.DevicesAlertsNone.Format(),
                (0, _) => AppTexts.DevicesAlertsOnlyResolved.FormatCount(resolved),
                (_, 0) => AppTexts.DevicesAlertsOpen.FormatCount(Alerts.Count),
                _ => AppTexts.DevicesAlertsOpenAndResolved.Format(new TextValue("open", Alerts.Count), new TextValue("resolved", resolved)),
            };
        }
        catch (LdoException error)
        {
            AlertsProblem = Said(error);
        }
    }

    private async Task ReadVulnerabilitiesAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<Vulnerability> all = await reader.VulnerabilitiesAsync(machineId, cancellationToken);
            Vulnerabilities = [.. all.Take(VulnerabilitiesShown).Select(found => new VulnerabilityLineViewModel(found))];
            VulnerabilitiesText = all.Count == 0 ? AppTexts.DevicesVulnerabilitiesNone.Format() : Counted(all);
            MoreVulnerabilitiesText = all.Count > VulnerabilitiesShown
                ? AppTexts.DevicesVulnerabilitiesMore.Format(new TextValue("count", all.Count - VulnerabilitiesShown))
                : string.Empty;
        }
        catch (LdoException error)
        {
            VulnerabilitiesProblem = Said(error);
        }
    }

    // Critical 1 · High 2 · Medium 1: the severities there are, the most severe first.
    private static string Counted(IReadOnlyList<Vulnerability> all)
    {
        IEnumerable<string> counts = all
            .GroupBy(found => DefenderSeverity.Rank(found.Severity))
            .OrderByDescending(group => group.Key)
            .Select(group => $"{IncidentWords.Severity(group.First().Severity)} {group.Count()}");
        return string.Join(" · ", counts);
    }

    private static string Said(LdoException error)
    {
        Problem problem = Problem.From(error);
        return string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
    }
}

/// <summary>An open alert on the device chosen.</summary>
public sealed class AlertLineViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>Makes the line.</summary>
    /// <param name="alert">The alert.</param>
    /// <param name="now">The time now.</param>
    public AlertLineViewModel(MachineAlert alert, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Alert = alert;
        Severity = alert.Severity.ToUpperInvariant();
        SeverityText = IncidentWords.Severity(alert.Severity);
        string ago = ApprovalRowViewModel.Ago(alert.Created, now);
        string status = IncidentWords.Words(alert.Status);
        Caption = alert.IncidentId.Length > 0
            ? AppTexts.DevicesAlertCaptionIncident.Format(new TextValue("ago", ago), new TextValue("status", status), new TextValue("incident", alert.IncidentId))
            : AppTexts.DevicesAlertCaption.Format(new TextValue("ago", ago), new TextValue("status", status));
    }

    /// <summary>The alert.</summary>
    public MachineAlert Alert { get; }

    /// <summary>Its title.</summary>
    public string Title => Alert.Title;

    /// <summary>Its severity in upper case, for its badge's colour.</summary>
    public string Severity { get; }

    /// <summary>Its severity, in words.</summary>
    public string SeverityText { get; }

    /// <summary>When it was raised, its status, and its incident.</summary>
    public string Caption { get; }
}

/// <summary>A vulnerability on the device chosen.</summary>
public sealed class VulnerabilityLineViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenFinding.Format(new TextValue("severity", SeverityText), new TextValue("check", Id));

    /// <summary>Makes the line.</summary>
    /// <param name="found">The vulnerability.</param>
    public VulnerabilityLineViewModel(Vulnerability found)
    {
        ArgumentNullException.ThrowIfNull(found);
        Vulnerability = found;
        Severity = found.Severity.ToUpperInvariant();
        SeverityText = IncidentWords.Severity(found.Severity);
        Score = found.Cvss is { } cvss ? cvss.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
        ExploitText = found.ExploitVerified ? AppTexts.DevicesExploitVerified.Format()
            : found.PublicExploit ? AppTexts.DevicesExploitPublic.Format()
            : string.Empty;
    }

    /// <summary>The vulnerability.</summary>
    public Vulnerability Vulnerability { get; }

    /// <summary>Its CVE id.</summary>
    public string Id => Vulnerability.Id;

    /// <summary>What it is, in Defender's words.</summary>
    public string Description => Vulnerability.Description.Length > 0 ? Vulnerability.Description : Vulnerability.Name;

    /// <summary>Its severity in upper case, for its badge's colour.</summary>
    public string Severity { get; }

    /// <summary>Its severity, in words.</summary>
    public string SeverityText { get; }

    /// <summary>Its CVSS v3 score, or empty.</summary>
    public string Score { get; }

    /// <summary>Whether an exploit is known to work, or is public, or empty.</summary>
    public string ExploitText { get; }

    /// <summary>Whether there is an exploit to speak of.</summary>
    public bool HasExploit => ExploitText.Length > 0;
}
