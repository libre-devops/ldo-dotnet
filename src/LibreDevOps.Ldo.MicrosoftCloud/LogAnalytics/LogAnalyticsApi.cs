using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

/// <summary>The Log Analytics query API, which Microsoft Sentinel's workspaces answer at too: its name, its pace and its options.</summary>
public static class LogAnalyticsApi
{
    /// <summary>Its name, as errors give it.</summary>
    public const string Name = "Log Analytics";

    /// <summary>
    /// How long one query may take to answer: the service gives up on a query at 3 minutes unless
    /// asked to wait longer, so a little over that. A query with no answer by then is not sent
    /// again, since it may be running yet.
    /// </summary>
    public static readonly TimeSpan QueryTime = TimeSpan.FromMinutes(4);

    private static readonly Dictionary<string, TextEntry> NoHints = [];

    /// <summary>
    /// The limits Microsoft publishes for queries (Azure Monitor's service limits): 200 a person
    /// every 30 seconds, and 5 running at once, beyond which they queue.
    /// </summary>
    public static Pace Pace { get; } = new(5, [new PaceRule("queries", 200, TimeSpan.FromSeconds(30))]);

    /// <summary>The options for a client at an address.</summary>
    /// <param name="address">The API's address in the profile's cloud.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <param name="limits">The time and size limits, which are given a query's longer time.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri address, string userAgent, HttpLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return new(Name, address, userAgent, NoHints, limits with { AttemptTime = QueryTime, SendAgainAfterTimeout = false }) { Pace = Pace };
    }
}
