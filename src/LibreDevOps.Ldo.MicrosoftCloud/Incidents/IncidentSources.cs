namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>
/// The services that raise the alerts in Defender XDR's one incident queue, Sentinel's
/// among them, and the short name the portal gives each. An alert names its service, which is
/// how an incident is known to come from Sentinel.
/// </summary>
public static class IncidentSources
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["microsoftDefenderForEndpoint"] = "Endpoint",
        ["microsoftDefenderForIdentity"] = "Identity",
        ["microsoftDefenderForCloudApps"] = "Cloud Apps",
        ["microsoftDefenderForOffice365"] = "Office 365",
        ["microsoft365Defender"] = "XDR",
        ["azureAdIdentityProtection"] = "Entra ID Protection",
        ["microsoftAppGovernance"] = "App Governance",
        ["dataLossPrevention"] = "DLP",
        ["microsoftDefenderForCloud"] = "Defender for Cloud",
        ["microsoftSentinel"] = "Sentinel",
        ["microsoftInsiderRiskManagement"] = "Insider Risk",
    };

    /// <summary>A service's short name: Graph's own value for one it does not know, or "unknown" for none.</summary>
    /// <param name="source">Graph's serviceSource value.</param>
    /// <returns>The name.</returns>
    public static string Name(string source) =>
        Names.TryGetValue(source, out string? name) ? name : source is { Length: > 0 } ? source : "unknown";
}
