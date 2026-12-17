using System.Text.Json;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.DefenderForCloud;

[TestClass]
public sealed class SecureScoreControlTests
{
    [TestMethod]
    public void A_control_without_a_display_name_or_counts_reads_by_its_name_and_none()
    {
        using JsonDocument json = JsonDocument.Parse("""{"name": "c1", "properties": {"score": {"current": 2}, "healthyResourceCount": -1, "unhealthyResourceCount": "x"}}""");

        SecureScoreControl control = SecureScoreControl.Read(json.RootElement);

        Assert.AreEqual(("c1", 0, 0, 0.0), (control.Name, control.Healthy, control.Unhealthy, control.PointsLost));
    }

    [TestMethod]
    public void A_plan_reads_whether_it_is_on_and_retired()
    {
        using JsonDocument json = JsonDocument.Parse("""{"name": "Containers", "properties": {"pricingTier": "standard", "deprecated": true}}""");

        DefenderPlan plan = DefenderPlan.Read(json.RootElement);

        Assert.AreEqual((true, true, string.Empty), (plan.On, plan.Deprecated, plan.SubPlan));
    }
}
