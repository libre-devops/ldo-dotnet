using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Graph;

[TestClass]
public sealed class GraphApiTests
{
    [TestMethod]
    [DataRow("/v1.0/security/runHuntingQuery", "advanced hunting,advanced hunting")]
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

    [TestMethod]
    public void Hunting_is_held_to_45_a_minute_and_1500_an_hour()
    {
        PaceRule[] hunting = [.. GraphApi.Pace.Rules.Where(rule => rule.Covers("/v1.0/security/runHuntingQuery"))];

        Assert.AreEqual("45 00:01:00, 1500 01:00:00", string.Join(", ", hunting.Select(rule => $"{rule.Count} {rule.Per}")));
    }
}
