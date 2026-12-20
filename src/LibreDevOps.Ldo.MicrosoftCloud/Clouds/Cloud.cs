using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Clouds;

/// <summary>One of Microsoft's clouds, and the addresses the app signs in at and calls.</summary>
/// <param name="Name">Its short name, as a profile names it.</param>
/// <param name="Description">What it is, as a person reads it.</param>
/// <param name="Login">Where sign-in happens.</param>
/// <param name="Graph">Microsoft Graph's address.</param>
/// <param name="ResourceManager">Azure Resource Manager's address.</param>
/// <param name="Tried">Whether the app has been tried in it. Only the public cloud has.</param>
/// <param name="Defender">Defender for Endpoint's API, or null where the cloud has none.</param>
public sealed record Cloud(string Name, string Description, Uri Login, Uri Graph, Uri ResourceManager, bool Tried, Uri? Defender = null)
{
    /// <summary>The Azure public cloud.</summary>
    public static Cloud Public { get; } = new("public", "Azure public cloud", new("https://login.microsoftonline.com"), new("https://graph.microsoft.com"), new("https://management.azure.com"), true, new("https://api.securitycenter.microsoft.com"))
    {
        LogAnalytics = new("https://api.loganalytics.io"),
        KeyVaultSuffix = "vault.azure.net",
        DefenderPortal = new("https://security.microsoft.com"),
    };

    /// <summary>Azure US Government (GCC High).</summary>
    public static Cloud UsGov { get; } = new("usgov", "Azure US Government (GCC High)", new("https://login.microsoftonline.us"), new("https://graph.microsoft.us"), new("https://management.usgovcloudapi.net"), false, new("https://api-gov.securitycenter.microsoft.us"))
    {
        LogAnalytics = new("https://api.loganalytics.us"),
        KeyVaultSuffix = "vault.usgovcloudapi.net",
        DefenderPortal = new("https://security.microsoft.us"),
    };

    /// <summary>Azure operated by 21Vianet.</summary>
    public static Cloud China { get; } = new("china", "Azure operated by 21Vianet", new("https://login.chinacloudapi.cn"), new("https://microsoftgraph.chinacloudapi.cn"), new("https://management.chinacloudapi.cn"), false)
    {
        LogAnalytics = new("https://api.loganalytics.azure.cn"),
        KeyVaultSuffix = "vault.azure.cn",
    };

    /// <summary>Every cloud, public first.</summary>
    public static IReadOnlyList<Cloud> All { get; } = [Public, UsGov, China];

    /// <summary>The Log Analytics query API's address, which Microsoft Sentinel's workspaces answer at too.</summary>
    public required Uri LogAnalytics { get; init; }

    /// <summary>The domain every Key Vault in the cloud is under: a vault named kv-app is at https://kv-app. and this.</summary>
    public required string KeyVaultSuffix { get; init; }

    /// <summary>The Microsoft Defender portal, where an incident has its own page; null where the cloud has none.</summary>
    public Uri? DefenderPortal { get; init; }

    /// <summary>The scope a token for Key Vault's data plane is asked for: one token serves every vault in the cloud.</summary>
    public string KeyVaultScope => "https://" + KeyVaultSuffix + "/.default";

    /// <summary>The scope a token for the Log Analytics query API is asked for.</summary>
    public string LogAnalyticsScope => Scope(LogAnalytics);

    /// <summary>The scope a token for Graph is asked for.</summary>
    public string GraphScope => Scope(Graph);

    /// <summary>The scope a token for Resource Manager is asked for. One slash before .default, as the other ldo tools ask.</summary>
    public string ResourceManagerScope => Scope(ResourceManager);

    /// <summary>The scope a token for Defender for Endpoint asks for, or null where the cloud has none.</summary>
    public string? DefenderScope => Defender is null ? null : Scope(Defender);

    /// <summary>The scope a token for a service is asked for in this cloud.</summary>
    /// <param name="service">The service.</param>
    /// <returns>The scope, or null where the cloud has no such service: Defender for Endpoint in the China cloud.</returns>
    public string? ScopeOf(CloudService service) => service switch
    {
        CloudService.ResourceManager => ResourceManagerScope,
        CloudService.Graph => GraphScope,
        CloudService.DefenderForEndpoint => DefenderScope,
        CloudService.LogAnalytics => LogAnalyticsScope,
        CloudService.KeyVault => KeyVaultScope,
        _ => throw new ArgumentOutOfRangeException(nameof(service), service, "Not a service the app asks a token for."),
    };

    /// <summary>
    /// An address a service gave for a page in the Defender portal, once it is one: https, on the
    /// portal's own host and port, with no user name or password in it. Anything else, or anything
    /// in a cloud with no portal, is null, so it is never offered to be opened.
    /// </summary>
    /// <param name="address">The address as the service gave it, or null.</param>
    /// <returns>The address, or null.</returns>
    public Uri? InDefenderPortal(Uri? address) =>
        DefenderPortal is { } portal && address is { IsAbsoluteUri: true } && address.Scheme == Uri.UriSchemeHttps && address.UserInfo.Length == 0
            && string.Equals(address.Host, portal.Host, StringComparison.OrdinalIgnoreCase) && address.Port == portal.Port
            ? address
            : null;

    /// <summary>Finds a cloud by its name, ignoring case and white space around it.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The cloud.</returns>
    /// <exception cref="ConfigException">No cloud has that name.</exception>
    public static Cloud Parse(string name) =>
        All.FirstOrDefault(cloud => string.Equals(cloud.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ConfigException(CloudTexts.CloudUnknown.With(new TextValue("name", name)), CloudTexts.CloudUnknownHint.With());

    private static string Scope(Uri resource) => resource.AbsoluteUri.TrimEnd('/') + "/.default";
}
