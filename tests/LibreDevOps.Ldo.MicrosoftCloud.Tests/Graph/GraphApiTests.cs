using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Graph;

[TestClass]
public sealed class GraphApiTests
{
    [TestMethod]
    [DataRow("/v1.0/security/runHuntingQuery", "")]
    [DataRow("/v1.0/security/incidents/42", "security alerts and incidents")]
    [DataRow("/v1.0/security/alerts_v2", "security alerts and incidents")]
    [DataRow("/v1.0/identity/conditionalAccess/policies", "Identity Protection and Conditional Access")]
    [DataRow("/v1.0/identityProtection/riskyUsers", "Identity Protection and Conditional Access")]
    [DataRow("/v1.0/roleManagement/directory/roleEligibilitySchedules", "")]
    public void Graphs_published_limits_cover_the_parts_of_it_the_app_uses(string path, string limits)
    {
        Pace pace = GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0").Pace;

        Assert.AreEqual(limits, string.Join(',', pace.Rules.Where(rule => rule.Covers(path)).Select(rule => rule.Name)));
        Assert.AreEqual(4, pace.AtOnce);
    }

    // Hunting has a client of its own: a query may take minutes, is not asked twice when its time
    // runs out, and is paced apart from Graph's other requests.
    [TestMethod]
    public void Hunting_has_options_of_its_own_with_four_minutes_a_query_no_second_send_after_a_timeout_and_its_own_pace()
    {
        ApiClientOptions options = GraphApi.HuntingOptions(GraphApi.PublicCloud, "ldo-dotnet/0.1.0", HttpLimits.Default with { MaxSends = 2 });
        PaceRule[] hunting = [.. options.Pace.Rules.Where(rule => rule.Covers("/v1.0/security/runHuntingQuery"))];

        Assert.AreEqual(("Microsoft Graph", "https://graph.microsoft.com/", "ldo-dotnet/0.1.0"), (options.Name, options.BaseAddress.AbsoluteUri, options.UserAgent));
        Assert.AreEqual((TimeSpan.FromMinutes(4), false, 2), (options.Limits.AttemptTime, options.Limits.SendAgainAfterTimeout, options.Limits.MaxSends));
        Assert.AreEqual((4, 2, "45 00:01:00, 1500 01:00:00"), (options.Pace.AtOnce, options.Pace.Rules.Count, string.Join(", ", hunting.Select(rule => $"{rule.Count} {rule.Per}"))));
        Assert.AreSame(GraphApi.Hints, options.HintsByCode);
        Assert.AreEqual((TimeSpan.FromSeconds(30), true), (GraphApi.Options(GraphApi.PublicCloud, "x").Limits.AttemptTime, GraphApi.Options(GraphApi.PublicCloud, "x").Limits.SendAgainAfterTimeout));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => GraphApi.HuntingOptions(GraphApi.PublicCloud, "x", null!));
    }
}
