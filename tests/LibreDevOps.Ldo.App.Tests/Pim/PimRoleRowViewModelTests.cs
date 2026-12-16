using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimRoleRowViewModelTests
{
    private static readonly PimAssignment Eligible = PimPages.Held("Assigned", null) with { State = PimState.Eligible };

    [TestMethod]
    public void An_eligible_role_offers_to_activate()
    {
        PimRoleRowViewModel row = new(PimPages.Role(PimArea.Entra, "Global Reader", Eligible), PimPages.Morning);

        Assert.AreEqual("Global Reader | Entra | Eligible | not active | Activate | True | Activate", Shown(row));
    }

    [TestMethod]
    public void An_activated_role_says_when_it_ends_and_offers_to_deactivate()
    {
        PimRoleRowViewModel row = new(PimPages.Role(PimArea.Azure, "Owner", Eligible, PimPages.Held("Activated", PimPages.Morning.AddMinutes(150.5))), PimPages.Morning);

        Assert.AreEqual("Owner | Azure | Active | in 2 h 31 min | Deactivate | True | Deactivate", Shown(row));
        Assert.IsTrue(row.IsActive);
    }

    [TestMethod]
    public void A_role_held_outright_offers_nothing_and_may_have_no_end()
    {
        PimRoleRowViewModel row = new(PimPages.Role(PimArea.Entra, "Directory Readers", null, PimPages.Held("Assigned", null)), PimPages.Morning);

        Assert.AreEqual("Directory Readers | Entra | Assigned | no end |  | False | Activate", Shown(row));
        Assert.IsTrue(row.IsActive);
    }

    [TestMethod]
    public void A_role_waiting_for_approval_offers_nothing()
    {
        PimRoleRowViewModel row = new(PimPages.Role(PimArea.Entra, "Exchange Administrator", Eligible, waiting: PimPages.Waits()), PimPages.Morning);

        Assert.AreEqual("Exchange Administrator | Entra | Waiting for approval | not active |  | False | Activate", Shown(row));
    }

    [TestMethod]
    [DataRow("member", "Member")]
    [DataRow("owner", "Owner")]
    [DataRow("other", "other")]
    public void A_groups_role_is_its_access(string access, string shown) =>
        Assert.AreEqual(shown, new PimRoleRowViewModel(PimPages.Role(PimArea.Groups, access, Eligible), PimPages.Morning).Role);

    [TestMethod]
    [DataRow(-1.0, "not active")]
    [DataRow(0.2, "in 1 min")]
    [DataRow(59.0, "in 59 min")]
    [DataRow(60.0, "in 1 h 0 min")]
    public void Time_left_is_counted_in_whole_minutes_rounded_up(double minutes, string ends)
    {
        PimRoleRowViewModel row = new(PimPages.Role(PimArea.Entra, "r", Eligible, PimPages.Held("Activated", PimPages.Morning.AddMinutes(minutes))), PimPages.Morning);

        Assert.AreEqual(ends, row.EndsText);
    }

    [TestMethod]
    public void An_area_has_its_name() =>
        Assert.AreEqual("Entra Azure Groups 9", string.Join(' ', new[] { PimArea.Entra, PimArea.Azure, PimArea.Groups, (PimArea)9 }.Select(PimRoleRowViewModel.AreaName)));

    private static string Shown(PimRoleRowViewModel row) =>
        $"{row.Role} | {row.AreaText} | {row.StateText} | {row.EndsText} | {row.ActionText} | {row.CanAct} | {row.Action}";
}
