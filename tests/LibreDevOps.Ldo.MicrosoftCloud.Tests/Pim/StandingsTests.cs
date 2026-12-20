using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class StandingsTests
{
    private static readonly PimAssignment Eligible = PimRoles.Held(PimState.Eligible, "Assigned");
    private static readonly PimRequest Granted = PimRoles.Waits() with { Status = "Granted", Starts = PimRoles.Noon, Duration = "PT1H" };

    // A role whose newest activation PIM granted and hasn't provisioned is in progress: not active,
    // and not waiting on an approver.
    [TestMethod]
    public void A_role_whose_newest_activation_is_granted_and_not_active_is_in_progress()
    {
        Standing role = Join([Eligible], [], [Granted]).Single();

        Assert.AreEqual((Granted, null, null), (role.InProgress, role.Waiting, role.Active));
    }

    [TestMethod]
    public void An_activation_overtaken_by_a_newer_one_or_by_the_role_becoming_active_is_not_in_progress()
    {
        PimRequest denied = Granted with { Id = "q2", Status = "Denied", Created = PimRoles.Noon.AddMinutes(1) };

        Assert.IsNull(Join([Eligible], [], Standings.Newest([Granted, denied])).Single().InProgress);
        Assert.IsNull(Join([Eligible], [PimRoles.Held(PimState.Active)], [Granted]).Single().InProgress);
        Assert.IsNull(Join([Eligible], [], [Granted], PimRoles.Noon.AddHours(2)).Single().InProgress, "Its hour is over.");
    }

    private static IReadOnlyList<Standing> Join(PimAssignment[] eligible, PimAssignment[] active, IReadOnlyList<PimRequest> requests, DateTimeOffset? now = null) =>
        Standings.Join(new RoleLists(eligible, active, requests), now ?? PimRoles.Noon.AddMinutes(5));
}
