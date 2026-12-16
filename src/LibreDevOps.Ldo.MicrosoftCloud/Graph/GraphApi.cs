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

    /// <summary>
    /// The limits Microsoft publishes for the parts of Graph the app uses (Graph's throttling limits
    /// page, and the security API's overview for advanced hunting). Hunting allows at least 45 a
    /// minute, more in a large tenant, so 45 is safe in all. Incidents have no limit of their own
    /// there, so they share the alerts' one.
    /// </summary>
    public static Pace Pace { get; } = new(4, [
        new PaceRule("advanced hunting", 45, TimeSpan.FromMinutes(1), ["/security/runHuntingQuery"]),
        new PaceRule("advanced hunting", 1500, TimeSpan.FromHours(1), ["/security/runHuntingQuery"]),
        new PaceRule("security alerts and incidents", 150, TimeSpan.FromMinutes(1), ["/security/alerts", "/security/incidents"]),
        new PaceRule("Identity Protection and Conditional Access", 1, TimeSpan.FromSeconds(1), ["/identityProtection/", "/identity/conditionalAccess", "/riskyUsers", "/riskDetections", "/riskyServicePrincipals"]),
    ]);

    /// <summary>Makes the options for a Graph client.</summary>
    /// <param name="address">Graph's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent) => new(Name, address, userAgent, Hints, HttpLimits.Default) { Pace = Pace };
}
