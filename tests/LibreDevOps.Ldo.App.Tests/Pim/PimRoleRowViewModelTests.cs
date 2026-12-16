using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimRoleRowViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void An_eligible_role_offers_to_be_activated()
    {
        PimRoleRowViewModel row = new(new PimRole(PimArea.Entra, "Security Reader", "Directory", null), Now);

        Assert.IsFalse(row.IsActive);
        Assert.AreEqual("Security Reader", row.Role);
        Assert.AreEqual("Directory", row.Scope);
        Assert.AreEqual(AppTexts.PimEligible.Format(), row.StateText);
        Assert.AreEqual(AppTexts.PimActivate.Format(), row.ActionText);
        Assert.AreEqual(AppTexts.PimEndsNever.Format(), row.EndsText);
    }

    [TestMethod]
    public void An_active_role_offers_to_be_deactivated()
    {
        PimRoleRowViewModel row = Active(TimeSpan.FromMinutes(5));

        Assert.IsTrue(row.IsActive);
        Assert.AreEqual(AppTexts.PimActive.Format(), row.StateText);
        Assert.AreEqual(AppTexts.PimDeactivate.Format(), row.ActionText);
    }

    [TestMethod]
    [DataRow(102, 1, 42)]
    [DataRow(60, 1, 0)]
    [DataRow(365, 6, 5)]
    public void An_hour_or_more_left_is_given_in_hours_and_minutes(int minutesLeft, int hours, int minutes) =>
        Assert.AreEqual(
            AppTexts.PimEndsInHours.Format(new TextValue("hours", hours), new TextValue("minutes", minutes)),
            Active(TimeSpan.FromMinutes(minutesLeft)).EndsText);

    [TestMethod]
    [DataRow(59 * 60, 59)]
    [DataRow(90, 2)]
    [DataRow(1, 1)]
    public void Under_an_hour_left_is_given_in_minutes_and_a_part_minute_counts_as_one(int secondsLeft, int minutes) =>
        Assert.AreEqual(
            AppTexts.PimEndsInMinutes.Format(new TextValue("minutes", minutes)),
            Active(TimeSpan.FromSeconds(secondsLeft)).EndsText);

    [TestMethod]
    [DataRow(0)]
    [DataRow(-30)]
    public void A_role_whose_time_has_run_out_is_not_active(int minutesLeft)
    {
        PimRoleRowViewModel row = Active(TimeSpan.FromMinutes(minutesLeft));

        Assert.IsFalse(row.IsActive);
        Assert.AreEqual(AppTexts.PimEligible.Format(), row.StateText);
        Assert.AreEqual(AppTexts.PimActivate.Format(), row.ActionText);
        Assert.AreEqual(AppTexts.PimEndsNever.Format(), row.EndsText);
    }

    [TestMethod]
    public void Each_area_has_its_name()
    {
        Assert.AreEqual(AppTexts.PimAreaEntra.Format(), In(PimArea.Entra).AreaText);
        Assert.AreEqual(AppTexts.PimAreaAzure.Format(), In(PimArea.Azure).AreaText);
        Assert.AreEqual(AppTexts.PimAreaGroups.Format(), In(PimArea.Groups).AreaText);
        Assert.AreEqual(PimArea.Azure, In(PimArea.Azure).Area);
    }

    [TestMethod]
    public void An_area_this_build_does_not_know_is_shown_as_it_came() =>
        Assert.AreEqual("99", In((PimArea)99).AreaText);

    private static PimRoleRowViewModel Active(TimeSpan left) =>
        new(new PimRole(PimArea.Azure, "Reader", "mg-contoso", Now + left), Now);

    private static PimRoleRowViewModel In(PimArea area) => new(new PimRole(area, "Role", "Scope", null), Now);
}
