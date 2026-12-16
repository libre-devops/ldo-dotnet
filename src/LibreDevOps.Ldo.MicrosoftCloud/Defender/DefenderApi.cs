using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>Defender for Endpoint's API: its name and the options a client for it takes.</summary>
public static class DefenderApi
{
    /// <summary>Its name, as errors give it.</summary>
    public const string Name = "Defender for Endpoint";

    /// <summary>Its address in the public cloud.</summary>
    public static readonly Uri PublicCloud = new("https://api.securitycenter.microsoft.com");

    private static readonly Dictionary<string, TextEntry> NoHints = [];

    /// <summary>The options for a client at an address.</summary>
    /// <param name="address">The API's address.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent) => new(Name, address, userAgent, NoHints, HttpLimits.Default);
}
