using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunHistoryRowViewModelTests
{
    // Ten past midnight on the 16th to the person, who is an hour ahead of UTC.
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 23, 10, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(-5, "today 00:05", true)]
    [DataRow(-15, "yesterday 23:55", false)]
    [DataRow(-60 * 24, "yesterday 00:10", false)]
    [DataRow(-60 * 49, "Sun 13 Dec 23:10", false)]
    public void A_run_says_when_it_started_on_the_persons_own_clock(int minutes, string expected, bool today)
    {
        RunHistoryRowViewModel row = Row(Now.AddMinutes(minutes), []);

        Assert.AreEqual((expected, today), (row.WhenText, row.IsToday));
    }

    [TestMethod]
    public void A_run_names_the_first_step_that_failed_and_why_even_one_since_taken_out()
    {
        RunHistoryRowViewModel row = Row(Now,
        [
            new StepRecord("gone", StepState.Failed, null, "Refused.", TimeSpan.Zero),
            new StepRecord("jira", StepState.Failed, null, "Expired.", TimeSpan.Zero),
            new StepRecord("sign-in", StepState.Succeeded, "Signed in.", null, TimeSpan.Zero),
        ]);

        Assert.AreEqual(AppTexts.RunsHistoryFailed.Format(new TextValue("step", "gone"), new TextValue("problem", "Refused.")), row.ProblemText);
        Assert.AreEqual(AppTexts.RunsHistorySomeDone.FormatCount(3, new TextValue("done", 1)), row.OutcomeText);
        Assert.AreEqual((false, true, string.Empty), (row.AllDone, row.HasFailure, row.AgainText));
    }

    [TestMethod]
    public void A_run_where_a_step_was_stopped_before_it_failed_has_no_failure_to_name()
    {
        RunHistoryRowViewModel row = Row(Now, [new StepRecord("jira", StepState.Waiting, null, null, TimeSpan.Zero)]);

        Assert.AreEqual((false, string.Empty), (row.HasFailure, row.ProblemText));
        Assert.AreEqual(AppTexts.RunsHistoryFailed.Format(new TextValue("step", "Add Jira comment"), new TextValue("problem", string.Empty)),
            Row(Now, [new StepRecord("jira", StepState.Failed, null, null, TimeSpan.Zero)]).ProblemText);
    }

    // Steps turned off and steps not needed are both left out of the count, and both said.
    [TestMethod]
    public void A_run_with_steps_turned_off_and_not_needed_counts_only_those_it_ran_and_says_both()
    {
        RunHistoryRowViewModel row = Row(Now,
        [
            new StepRecord("pim", StepState.TurnedOff, null, null, TimeSpan.Zero),
            new StepRecord("alerts", StepState.Succeeded, "None.", null, TimeSpan.Zero),
            new StepRecord("deep", StepState.NotNeeded, null, null, TimeSpan.Zero),
        ]);

        Assert.AreEqual((true, AppTexts.RunsHistoryAllDone.FormatCount(1)), (row.AllDone, row.OutcomeText));
        Assert.AreEqual(AppTexts.RunsHistoryOff.Format(new TextValue("off", 1)) + ", " + AppTexts.RunsHistoryNotNeeded.Format(new TextValue("count", 1)), row.OffText);
        Assert.AreEqual(string.Empty, Row(Now, [new StepRecord("alerts", StepState.Succeeded, "None.", null, TimeSpan.Zero)]).OffText);
    }

    // A manual check the person skipped says so, apart from a step whose condition was not met.
    [TestMethod]
    public void A_run_with_manual_checks_skipped_says_so_apart_from_conditions_not_met()
    {
        RunHistoryRowViewModel row = Row(Now,
        [
            new StepRecord("mailbox", StepState.NotNeeded, "Skipped.", null, TimeSpan.FromMinutes(1)),
            new StepRecord("log", StepState.NotNeeded, "Skipped.", null, TimeSpan.FromMinutes(1)),
            new StepRecord("alerts", StepState.Succeeded, "None.", null, TimeSpan.Zero),
            new StepRecord("deep", StepState.NotNeeded, null, null, TimeSpan.Zero),
        ]);

        Assert.AreEqual((true, AppTexts.RunsHistoryAllDone.FormatCount(1)), (row.AllDone, row.OutcomeText));
        Assert.AreEqual("1 condition not met, 2 manual checks skipped", row.OffText);
        Assert.AreEqual("1 manual check skipped", Row(Now, [new StepRecord("mailbox", StepState.NotNeeded, "Skipped.", null, TimeSpan.Zero)]).OffText);
    }

    private static RunHistoryRowViewModel Row(DateTimeOffset started, StepRecord[] steps)
    {
        FakeTimeProvider clock = new(Now);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("test-ahead", TimeSpan.FromHours(1), "An hour ahead", "An hour ahead"));
        return new RunHistoryRowViewModel(new RunRecord("book", started, TimeSpan.FromSeconds(1), false, steps), new Dictionary<string, string> { ["jira"] = "Add Jira comment" }, clock);
    }
}
