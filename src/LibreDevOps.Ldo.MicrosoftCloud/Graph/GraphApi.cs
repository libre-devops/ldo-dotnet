using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Graph;

/// <summary>What makes a client for Microsoft Graph.</summary>
public static class GraphApi
{
    /// <summary>The service's name, as a person reads it.</summary>
    public const string Name = "Microsoft Graph";

    /// <summary>Graph's address in Microsoft's public cloud.</summary>
    public static readonly Uri PublicCloud = new("https://graph.microsoft.com");

    /// <summary>Graph's own error codes, each with what to do about it.</summary>
    public static readonly IReadOnlyDictionary<string, TextEntry> Hints = new Dictionary<string, TextEntry>(StringComparer.Ordinal)
    {
        ["Authentication_RequestFromNonPremiumTenantOrB2CTenant"] = CloudTexts.GraphHintPremium,
        ["Authentication_RequestFromUnsupportedUserRole"] = CloudTexts.GraphHintRole,
        ["TenantDisabled"] = CloudTexts.GraphHintTenantDisabled,
    };

    /// <summary>Makes the options for a Graph client.</summary>
    /// <param name="address">Graph's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent) => new(Name, address, userAgent, Hints, HttpLimits.Default);
}
