using LibreDevOps.Ldo.Demo.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.Demo.Tests.Pim;

[TestClass]
public sealed class DemoPimTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void There_are_roles_in_every_area()
    {
        IReadOnlyList<PimRole> roles = DemoPim.Roles(Now);

        Assert.HasCount(8, roles);
        foreach (PimArea area in Enum.GetValues<PimArea>())
        {
            Assert.IsTrue(roles.Any(role => role.Area == area), area.ToString());
        }
    }

    [TestMethod]
    public void The_active_roles_end_after_the_moment_given()
    {
        List<PimRole> active = [.. DemoPim.Roles(Now).Where(role => role.ActiveUntil is not null)];

        Assert.HasCount(2, active);
        Assert.IsTrue(active.All(role => role.ActiveUntil > Now));
    }

    [TestMethod]
    public void The_profile_has_a_name() => Assert.AreEqual("contoso-demo", DemoTenant.ProfileName);
}
