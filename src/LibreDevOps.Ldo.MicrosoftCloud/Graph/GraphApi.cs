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
    /// How long one hunting query may take to answer. Microsoft's advanced hunting limits say a
    /// request that runs for more than three minutes is ended with an error, so a little over
    /// that, as a query in a Log Analytics workspace is given: a query still running is waited
    /// for, not given up at the 30 seconds other requests have.
    /// </summary>
    public static readonly TimeSpan HuntTime = TimeSpan.FromMinutes(4);

    /// <summary>
    /// The limits Microsoft publishes for the parts of Graph the app uses, hunting apart (Graph's
    /// throttling limits page). Incidents have no limit of their own there, so they share the
    /// alerts' one.
    /// </summary>
    public static Pace Pace { get; } = new(4, [
        new PaceRule("security alerts and incidents", 150, TimeSpan.FromMinutes(1), ["/security/alerts", "/security/incidents"]),
        new PaceRule("Identity Protection and Conditional Access", 1, TimeSpan.FromSeconds(1), ["/identityProtection/", "/identity/conditionalAccess", "/riskyUsers", "/riskDetections", "/riskyServicePrincipals"]),
    ]);

    /// <summary>
    /// The limits Microsoft publishes for advanced hunting (the security API's overview): at
    /// least 45 a minute, more in a large tenant, so 45 is safe in all, and 1,500 an hour.
    /// </summary>
    public static Pace HuntingPace { get; } = new(4, [
        new PaceRule("advanced hunting", 45, TimeSpan.FromMinutes(1), ["/security/runHuntingQuery"]),
        new PaceRule("advanced hunting", 1500, TimeSpan.FromHours(1), ["/security/runHuntingQuery"]),
    ]);

    /// <summary>Makes the options for a Graph client.</summary>
    /// <param name="address">Graph's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent) => new(Name, address, userAgent, Hints, HttpLimits.Default) { Pace = Pace };

    /// <summary>
    /// Makes the options for a client that sends hunting queries alone. Hunting has a client of
    /// its own, as Log Analytics has, because a query is unlike Graph's other requests: it may
    /// take minutes, so it is given <see cref="HuntTime" />, and one that still has no answer by
    /// then is not sent again, since it may be running yet. Its own pace keeps slow queries from
    /// holding back the profile's other reads from Graph, and a busy hunting service from
    /// holding them all.
    /// </summary>
    /// <param name="address">Graph's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <param name="limits">The time and size limits, which are given a query's longer time.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions HuntingOptions(Uri address, string userAgent, HttpLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return new(Name, address, userAgent, Hints, limits with { AttemptTime = HuntTime, SendAgainAfterTimeout = false }) { Pace = HuntingPace };
    }
}
