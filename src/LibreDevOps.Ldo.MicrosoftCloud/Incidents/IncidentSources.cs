namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// The services that raise the alerts in Defender XDR's one incident queue, Sentinel's
/// among them, the short name the portal gives each, and the word a runbook file names it by.
/// An alert names its service, which is how an incident is known to come from Sentinel.
/// </summary>
public static class IncidentSources
{
    // Graph's serviceSource value, the portal's name, and the runbook file's word, which is ldo's own.
    private static readonly (string Source, string Name, string Word)[] Known =
    [
        ("microsoftDefenderForEndpoint", "Endpoint", "endpoint"),
        ("microsoftDefenderForIdentity", "Identity", "identity"),
        ("microsoftDefenderForCloudApps", "Cloud Apps", "cloud-apps"),
        ("microsoftDefenderForOffice365", "Office 365", "office"),
        ("microsoft365Defender", "XDR", "xdr"),
        ("azureAdIdentityProtection", "Entra ID Protection", "entra"),
        ("microsoftAppGovernance", "App Governance", "app-governance"),
        ("dataLossPrevention", "DLP", "dlp"),
        ("microsoftDefenderForCloud", "Defender for Cloud", "cloud"),
        ("microsoftSentinel", "Sentinel", "sentinel"),
        ("microsoftInsiderRiskManagement", "Insider Risk", "insider-risk"),
    ];

    private static readonly Dictionary<string, string> Names = Known.ToDictionary(known => known.Source, known => known.Name, StringComparer.Ordinal);

    /// <summary>The words a runbook file names the services by, in the order the app offers them.</summary>
    public static IReadOnlyList<string> FileWords { get; } = [.. Known.Select(known => known.Word)];

    /// <summary>A service's short name: Graph's own value for one it does not know, or "unknown" for none.</summary>
    /// <param name="source">Graph's serviceSource value.</param>
    /// <returns>The name.</returns>
    public static string Name(string source) =>
        Names.TryGetValue(source, out string? name) ? name : source is { Length: > 0 } ? source : "unknown";

    /// <summary>Graph's serviceSource value for the word a runbook file names a service by.</summary>
    /// <param name="word">The word, such as sentinel.</param>
    /// <returns>Graph's value, or null for a word that names no service.</returns>
    public static string? FromWord(string word) =>
        Known.Where(known => string.Equals(known.Word, word, StringComparison.Ordinal)).Select(known => known.Source).FirstOrDefault();
}
