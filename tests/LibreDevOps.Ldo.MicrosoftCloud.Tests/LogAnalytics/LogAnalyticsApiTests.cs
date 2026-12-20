using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class LogAnalyticsApiTests
{
    [TestMethod]
    public void A_query_may_take_four_minutes_is_not_sent_again_when_they_run_out_and_is_paced_to_the_published_limits()
    {
        ApiClientOptions options = LogAnalyticsApi.Options(Cloud.Public.LogAnalytics, "ldo-dotnet/0.1.0", HttpLimits.Default with { MaxSends = 2 });

        Assert.AreEqual(("Log Analytics", "https://api.loganalytics.io/", TimeSpan.FromMinutes(4), 2), (options.Name, options.BaseAddress.AbsoluteUri, options.Limits.AttemptTime, options.Limits.MaxSends));
        Assert.IsFalse(options.Limits.SendAgainAfterTimeout);
        Assert.AreEqual((5, "200 00:00:30"), (options.Pace.AtOnce, string.Join(", ", options.Pace.Rules.Select(rule => $"{rule.Count} {rule.Per}"))));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => LogAnalyticsApi.Options(Cloud.Public.LogAnalytics, "x", null!));
    }
}
