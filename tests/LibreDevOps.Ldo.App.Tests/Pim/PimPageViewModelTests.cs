using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimPageViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void It_shows_every_role_and_counts_them()
    {
        PimPageViewModel page = Page();

        Assert.AreEqual("pim", page.Id);
        Assert.AreEqual(AppTexts.PimName.Format(), page.Name);
        Assert.HasCount(3, page.Rows);
        Assert.AreEqual(AppTexts.PimCountActive.FormatCount(1), page.ActiveText);
        Assert.AreEqual(AppTexts.PimCountEligible.FormatCount(2), page.EligibleText);
        Assert.IsFalse(page.HasPlan);
    }

    [TestMethod]
    [DataRow("reader", "Security Reader")]
    [DataRow("CONTOSO", "Contributor")]
    [DataRow("  groups ", "Member")]
    public void The_filter_keeps_a_role_by_its_name_its_scope_or_its_area_whatever_the_case(string filter, string kept)
    {
        PimPageViewModel page = Page();

        page.FilterText = filter;

        Assert.HasCount(1, page.Rows);
        Assert.AreEqual(kept, page.Rows[0].Role);
    }

    [TestMethod]
    public void A_filter_nothing_matches_leaves_no_rows_and_clearing_it_brings_them_back()
    {
        PimPageViewModel page = Page();

        page.FilterText = "nothing like this";
        Assert.IsEmpty(page.Rows);

        page.FilterText = " ";
        Assert.HasCount(3, page.Rows);
    }

    [TestMethod]
    public void Asking_to_activate_only_says_what_it_would_do()
    {
        PimPageViewModel page = Page();

        page.ShowPlanCommand.Execute(page.Rows[0]);

        Assert.IsTrue(page.HasPlan);
        Assert.AreEqual(
            AppTexts.PimPlanActivate.Format(new TextValue("role", "Security Reader"), new TextValue("scope", "Directory")),
            page.PlanText);
    }

    [TestMethod]
    public void Asking_to_deactivate_only_says_what_it_would_do()
    {
        PimPageViewModel page = Page();

        page.ShowPlanCommand.Execute(page.Rows[1]);

        Assert.AreEqual(
            AppTexts.PimPlanDeactivate.Format(new TextValue("role", "Contributor"), new TextValue("scope", "sub-contoso-platform-prod")),
            page.PlanText);
    }

    [TestMethod]
    public void Dismissing_puts_the_dry_run_away_and_says_so()
    {
        PimPageViewModel page = Page();
        page.ShowPlanCommand.Execute(page.Rows[0]);
        List<string?> changed = [];
        page.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

        page.DismissPlanCommand.Execute(null);

        Assert.IsFalse(page.HasPlan);
        Assert.AreEqual(string.Empty, page.PlanText);
        Assert.Contains(nameof(PimPageViewModel.HasPlan), changed);
    }

    private static PimPageViewModel Page() => new(
        [
            new PimRole(PimArea.Entra, "Security Reader", "Directory", null),
            new PimRole(PimArea.Azure, "Contributor", "sub-contoso-platform-prod", Now.AddHours(2)),
            new PimRole(PimArea.Groups, "Member", "sg-soc-analysts", null),
        ],
        new FakeTimeProvider(Now));
}
