namespace LibreDevOps.Ldo.MicrosoftCloud.Clouds;

/// <summary>
/// A Microsoft service the app asks for a token for. Entra ID gives a token for one service at a
/// time, so a sign-in can reach one and not another: the Azure CLI's may need the person to sign
/// in again for one service alone, as <c>az login --scope</c> does.
/// </summary>
public enum CloudService
{
    /// <summary>Azure Resource Manager: PIM for Azure roles, Defender for Cloud, finding a workspace.</summary>
    ResourceManager,

    /// <summary>Microsoft Graph: Entra ID, Defender XDR's incidents and hunting, PIM for Entra roles and for groups.</summary>
    Graph,

    /// <summary>Defender for Endpoint's API: devices and alerts.</summary>
    DefenderForEndpoint,

    /// <summary>The Log Analytics query API: hunting in a workspace, and its tables' ingestion.</summary>
    LogAnalytics,

    /// <summary>Key Vault's data plane: the dates of what the profile's vaults hold.</summary>
    KeyVault,
}
