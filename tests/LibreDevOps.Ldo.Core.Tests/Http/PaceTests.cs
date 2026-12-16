using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class PaceTests
{
    [TestMethod]
    public void A_rule_covers_the_paths_holding_any_of_its_parts_in_any_case_or_every_path_with_none()
    {
        PaceRule some = new("alerts", 150, TimeSpan.FromMinutes(1), ["/security/alerts", "/security/incidents"]);
        PaceRule every = new("all", 100, TimeSpan.FromMinutes(1));

        Assert.IsTrue(some.Covers("/v1.0/Security/Alerts_v2"));
        Assert.IsTrue(some.Covers("/v1.0/security/incidents/7"));
        Assert.IsFalse(some.Covers("/v1.0/security/runHuntingQuery"));
        Assert.IsTrue(every.Covers("/anything"));
        Assert.AreEqual(("alerts", 150, TimeSpan.FromMinutes(1), false), (some.Name, some.Count, some.Per, some.EachOperation));
    }

    [TestMethod]
    public void A_rule_needs_a_count_and_a_time_above_zero_and_a_pace_one_request_at_least()
    {
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PaceRule("x", 0, TimeSpan.FromMinutes(1)));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PaceRule("x", 1, TimeSpan.Zero));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Pace(0, []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new Pace(1, null!));
    }

    [TestMethod]
    public void A_service_with_no_limits_of_its_own_has_four_out_at_once() => Assert.AreEqual((4, 0), (Pace.Default.AtOnce, Pace.Default.Rules.Count));
}
