using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookPageViewModelTests : IDisposable
{
    // Half past six in the morning in UTC, in a time zone an hour ahead: half past seven to the person.
    private static readonly DateTimeOffset Morning = new(2026, 12, 16, 6, 30, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo AnHourAhead = TimeZoneInfo.CreateCustomTimeZone("test-ahead", TimeSpan.FromHours(1), "An hour ahead", "An hour ahead");
    private static readonly TextEntry ManualName = new("test.page.manual", "Phishing mailbox");

    private readonly FakeTimeProvider clock = Clock();
    private readonly RunHistory history = new(null);

    public void Dispose() => history.Dispose();

    [TestMethod]
    public async Task Each_run_is_kept_newest_first_and_the_next_start_says_todays_checks_ran()
    {
        int tries = 0;
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), flaky);
        Assert.AreEqual((PageMark.None, string.Empty), (page.Mark, page.MarkText));

        await page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual((PageMark.Problem, page.SummaryText), (page.Mark, page.MarkText));
        clock.Advance(TimeSpan.FromMinutes(5));
        await page.RunAgainCommand.ExecuteAsync(null);

        Assert.AreEqual("True:True False:False", string.Join(' ', page.History.Select(row => $"{row.AllDone}:{row.IsAgain}")));
        RunHistoryRowViewModel first = page.History[1];
        Assert.AreEqual(AppTexts.RunsHistorySomeDone.FormatCount(2, new TextValue("done", 1)), first.OutcomeText);
        Assert.AreEqual(AppTexts.RunsHistoryFailed.Format(new TextValue("step", page.Steps[1].Name), new TextValue("problem", first.Run.Steps[1].Problem!)), first.ProblemText);
        Assert.AreEqual(AppTexts.RunsWhenToday.Format(new TextValue("time", "07:30")), first.WhenText);
        Assert.AreEqual((AppTexts.RunsHistoryAgain.Format(), true, false), (page.History[0].AgainText, page.History[0].IsToday, page.History[0].HasFailure));

        RunbookPageViewModel later = Page(FakeStep.Passing("a"), flaky);
        await later.LoadHistoryCommand.ExecuteAsync(null);

        Assert.IsTrue(later.HasHistory);
        Assert.AreEqual((PageMark.Good, later.SummaryText), (later.Mark, later.MarkText));
        Assert.AreEqual(AppTexts.RunsSummaryToday.FormatCount(2, new TextValue("time", "07:35"), new TextValue("done", 2)), later.SummaryText);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_run_that_ends_while_its_page_is_not_on_show_leaves_a_note_saying_how_it_went()
    {
        int tries = 0;
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), flaky);
        ShellViewModel shell = new([page, Page(FakeStep.Passing("other"))], null, isDemo: true, "1.2.3", clock: clock);

        await page.RunCommand.ExecuteAsync(null);
        Assert.IsEmpty(shell.Toasts.Items);

        shell.CurrentPage = shell.Pages[1];
        await page.RunAgainCommand.ExecuteAsync(null);
        ToastViewModel done = shell.Toasts.Items.Single();
        Assert.AreEqual((AppTexts.RunsToast.Format(new TextValue("name", page.Name), new TextValue("summary", page.SummaryText)), false), (done.Text, done.IsFailure));

        tries = 0;
        await page.RunCommand.ExecuteAsync(null);
        Assert.IsTrue(shell.Toasts.Items[^1].IsFailure);

        // Its Open button goes back to the run.
        shell.Toasts.Items[^1].OpenCommand.Execute(null);
        Assert.AreSame(page, shell.CurrentPage);
    }

    [TestMethod]
    public async Task Checks_last_run_before_today_are_said_not_to_have_run_today()
    {
        _ = await history.AddAsync(new RunRecord("book", Morning.AddDays(-1), TimeSpan.FromSeconds(3), false, [new StepRecord("a", StepState.Succeeded, null, null, TimeSpan.Zero)]), CancellationToken.None);
        RunbookPageViewModel page = Page(FakeStep.Passing("a"));

        await page.LoadHistoryCommand.ExecuteAsync(null);

        Assert.AreEqual(AppTexts.RunsSummaryNotToday.FormatCount(1, new TextValue("when", AppTexts.RunsWhenYesterday.Format(new TextValue("time", "07:30"))), new TextValue("done", 1)), page.SummaryText);
        Assert.AreEqual(AppTexts.RunsHistoryTook.Format(new TextValue("seconds", 3.0)), page.History.Single().TookText);
        Assert.AreEqual((PageMark.None, string.Empty), (page.Mark, page.MarkText));
    }

    [TestMethod]
    public async Task A_run_that_cannot_be_kept_is_still_shown_and_says_so()
    {
        // A file where the folder should be: the folder cannot be made.
        string blocked = Path.Join(Path.GetTempPath(), "ldo-blocked-" + Guid.NewGuid().ToString("N"));
        await File.WriteAllTextAsync(blocked, "a file, not a folder");
        try
        {
            using RunHistory nowhere = new(Path.Join(blocked, "runs"));
            RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("a")), new RunbookRunner(clock), clock, nowhere);

            await page.RunCommand.ExecuteAsync(null);

            Assert.AreEqual(StepState.Succeeded, page.Steps[0].State);
            Assert.IsFalse(page.HasHistory);
            StringAssert.StartsWith(page.HistoryProblem, AppTexts.RunsHistoryNotKept.Format(new TextValue("problem", string.Empty)), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(blocked);
        }
    }

    [TestMethod]
    public void It_lays_the_steps_out_in_columns_and_opens_on_the_first()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Passing("b", "a"), FakeStep.Passing("c", "a"), FakeStep.Passing("d", "b", "c"));

        Assert.AreEqual(("runs/book", "runs", "A runbook for tests"), (page.Id, page.Kind, page.Name));
        Assert.AreEqual("A runbook for tests", page.Title);
        Assert.AreEqual("A runbook for tests", page.Intro);
        Assert.AreEqual(AppTexts.RunsPrompt.Format(new TextValue("id", "book")), page.PromptText);
        Assert.AreEqual(AppTexts.RunsRun.Format(new TextValue("name", "A runbook for tests")), page.RunText);
        Assert.AreEqual("a:0:0/1 b:1:0/2 c:1:1/2 d:2:0/1", string.Join(' ', page.Steps.Select(step => $"{step.Id}:{step.Stage}:{step.Lane}/{step.LanesInStage}")));
        Assert.AreSame(page.Steps[0], page.SelectedStep);
        Assert.AreEqual(AppTexts.RunsSummaryIdle.Format(), page.SummaryText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_run_that_goes_well_marks_every_step_done_and_says_how_long_it_took()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Passing("b", "a"));

        await page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.Steps.All(step => step.State == StepState.Succeeded));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0)), page.SummaryText);
        Assert.IsFalse(page.IsRunning);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));

        // Running and done, for each of two steps.
        Assert.AreEqual(4, page.Progress);
    }

    [TestMethod]
    public async Task A_check_that_finds_what_it_did_not_expect_is_counted_kept_and_marks_the_page_for_a_look()
    {
        FakeStep found = new("found", [], (_, _) => Task.FromResult(FakeStep.Outcome("found") with { NeedsAttention = true }));
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), found);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("False True", string.Join(' ', page.Steps.Select(step => step.NeedsAttention)));
        Assert.AreEqual(AppTexts.RunsLineAttention.Format(new TextValue("seconds", 0.0)), page.Steps[1].StatusLine);
        Assert.AreEqual(AppTexts.RunsSummaryDoneLook.FormatCount(2, new TextValue("seconds", 0.0), new TextValue("looks", 1)), page.SummaryText);
        Assert.AreEqual((PageMark.Attention, true), (page.Mark, page.History[0].HasLook));
        Assert.AreEqual(AppTexts.RunsHistoryLook.Format(new TextValue("looks", 1)), page.History[0].LookText);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));

        page.Steps[1].Reset();
        Assert.IsFalse(page.Steps[1].NeedsAttention);
    }

    [TestMethod]
    public async Task A_step_turned_off_is_kept_passed_over_by_a_run_and_turned_back_on_runs_again()
    {
        List<IReadOnlyCollection<string>> kept = [];
        FakeStep pim = FakeStep.Passing("pim");
        FakeStep hunt = FakeStep.Passing("hunt", "pim");
        RunbookPageViewModel page = new(FakeStep.Book(pim, hunt), new RunbookRunner(clock), clock, history, keepTurnedOff: off =>
        {
            kept.Add(off);
            return true;
        });
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        RunbookStepViewModel step = page.Steps[0];

        page.TurnCommand.Execute(step);
        Assert.AreEqual((true, "pim"), (step.IsOff, string.Join(' ', kept[^1])));
        Assert.AreEqual((AppTexts.RunsTurnOn.Format(), AppTexts.RunsStateTurnedOff.Format(), AppTexts.RunsWhyTurnedOff.Format()), (step.TurnText, step.StatusLine, step.Summary));
        Assert.IsFalse(toasts[^1].IsFailure);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((0, 1), (pim.Runs, hunt.Runs));
        Assert.AreEqual("TurnedOff Succeeded", string.Join(' ', page.Steps.Select(each => each.State)));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(1, new TextValue("seconds", 0.0)) + " " + AppTexts.RunsSummaryOff.Format(new TextValue("off", 1)), page.SummaryText);
        Assert.AreEqual((PageMark.Good, true, AppTexts.RunsHistoryOff.Format(new TextValue("off", 1))), (page.Mark, page.History[0].AllDone, page.History[0].OffText));
        Assert.AreEqual(AppTexts.RunsHistoryAllDone.FormatCount(1), page.History[0].OutcomeText);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));

        // Turned back on after the run, it is left over: a run again runs it.
        page.TurnCommand.Execute(step);
        Assert.AreEqual((false, string.Empty), (step.IsOff, string.Join(' ', kept[^1])));
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));
        await page.RunAgainCommand.ExecuteAsync(null);
        Assert.AreEqual((1, 1), (pim.Runs, hunt.Runs));
        Assert.AreEqual("Succeeded Succeeded", string.Join(' ', page.Steps.Select(each => each.State)));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0)), page.SummaryText);
    }

    // Only if the alerts found some: they found none, so the deep hunt is not needed, the run is
    // all done, and a run again has nothing left over to run.
    [TestMethod]
    public async Task A_step_not_needed_is_counted_apart_and_leaves_nothing_to_run_again()
    {
        FakeStep alerts = new("alerts", [], (_, _) => Task.FromResult(new StepOutcome(FakeStep.Outcome("alerts").Summary, [], new StepTable(["Id"], []))));
        FakeStep deep = FakeStep.Passing("deep", "alerts");
        FakeStep record = FakeStep.Passing("record", "alerts", "deep");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [alerts, deep, record], new Dictionary<string, StepCondition> { ["deep"] = new("alerts", StepTest.FoundSome) });
        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);
        string condition = AppTexts.RunsOnlyIfFoundSome.Format(new TextValue("step", "Step alerts"));
        Assert.AreEqual(",True,", string.Join(',', page.Steps.Select(step => step.HasOnlyIf ? "True" : string.Empty)));
        Assert.AreEqual(condition, page.Steps[1].OnlyIfText);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("Succeeded NotNeeded Succeeded", string.Join(' ', page.Steps.Select(each => each.State)));
        Assert.AreEqual((0, 1), (deep.Runs, record.Runs));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0)) + " " + AppTexts.RunsSummaryNotNeeded.Format(new TextValue("count", 1)), page.SummaryText);
        Assert.AreEqual((PageMark.Good, true), (page.Mark, page.History[0].AllDone));
        Assert.AreEqual((AppTexts.RunsHistoryAllDone.FormatCount(2), AppTexts.RunsHistoryNotNeeded.Format(new TextValue("count", 1))), (page.History[0].OutcomeText, page.History[0].OffText));
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    // Each test in words, naming the step it asks about.
    [TestMethod]
    [DataRow(StepTest.FoundSome, "Check alerts has results")]
    [DataRow(StepTest.FoundNone, "Check alerts has no results")]
    [DataRow(StepTest.NeedsLook, "Check alerts has a warning")]
    [DataRow(StepTest.LooksFine, "Check alerts passed")]
    public void A_condition_is_said_in_words_naming_its_step(StepTest test, string said) =>
        Assert.AreEqual(said, RunbookPageViewModel.ConditionWords(test, "Check alerts"));

    // Of several steps, each test in words that are true of all of them.
    [TestMethod]
    [DataRow(StepTest.FoundSome, "any of 4 checks has results")]
    [DataRow(StepTest.FoundNone, "none of 4 checks has results")]
    [DataRow(StepTest.NeedsLook, "any of 4 checks has a warning")]
    [DataRow(StepTest.LooksFine, "each of 4 checks passed")]
    public void A_condition_on_several_steps_is_said_in_words_counting_them(StepTest test, string said) =>
        Assert.AreEqual(said, RunbookPageViewModel.SeveralWords(test, "4 checks"));

    // Several steps are counted, as checks when each is one; a condition that names none asks about
    // what the step waits for, and of one step names it.
    [TestMethod]
    public void A_condition_on_several_steps_is_said_by_how_many_it_asks_about()
    {
        Runbook book = new(
            "book",
            FakeStep.Outcome("b").Summary,
            FakeStep.Outcome("b").Summary,
            [FakeStep.Passing("alerts"), FakeStep.Passing("queue"), new Gate("pim"), FakeStep.Passing("raise", "alerts", "queue"), FakeStep.Passing("deep", "alerts", "queue"), FakeStep.Passing("look", "queue", "pim"), FakeStep.Passing("one", "alerts")],
            new Dictionary<string, StepCondition>
            {
                ["raise"] = new([], StepTest.NeedsLook),
                ["deep"] = new(["alerts", "queue"], StepTest.FoundNone),
                ["look"] = new(["queue", "pim"], StepTest.LooksFine),
                ["one"] = new([], StepTest.FoundSome),
            });

        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);

        Assert.AreEqual(
            "raise:any of 2 checks has a warning|deep:none of 2 checks has results|look:each of 2 steps passed|one:Step alerts has results",
            string.Join('|', page.Steps.Where(step => step.OnlyIfText.Length > 0).Select(step => $"{step.Id}:{step.OnlyIfText}")));
    }

    // One check fails: the record of the checks still runs and ends with a warning, which the run
    // and its history show. Re-run once the check succeeds, the record is made again, without one.
    [TestMethod]
    public async Task A_record_made_while_a_check_failed_warns_and_is_made_again_on_a_re_run()
    {
        int tries = 0;
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        Recorder record = new("record", "fine", "flaky");
        RunbookPageViewModel page = Page(FakeStep.Passing("fine"), flaky, record);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("Succeeded Failed Succeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((true, true), (page.Steps[2].NeedsAttention, page.History[0].HasLook));
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));

        await page.RunAgainCommand.ExecuteAsync(null);

        Assert.AreEqual(("Succeeded Succeeded Succeeded", 2), (string.Join(' ', page.Steps.Select(step => step.State)), record.Runs));
        Assert.IsFalse(page.Steps[2].NeedsAttention);
    }

    [TestMethod]
    public void Steps_turned_off_before_start_show_so_and_one_that_cannot_be_kept_says_so()
    {
        RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("pim"), FakeStep.Passing("hunt", "pim")), new RunbookRunner(clock), clock, history, new HashSet<string>(["pim"]), _ => false);
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        Assert.AreEqual("True False", string.Join(' ', page.Steps.Select(step => step.IsOff)));

        page.TurnCommand.Execute(page.Steps[1]);
        page.TurnCommand.Execute(null);

        Assert.IsTrue(page.Steps[1].IsOff);
        Assert.IsTrue(toasts.Single().IsFailure);
        Assert.AreEqual(AppTexts.RunsOffNotKept.Format(new TextValue("step", page.Steps[1].Name)), toasts[0].Text);
        page.IsRunning = true;
        Assert.IsFalse(page.TurnCommand.CanExecute(page.Steps[0]));
        page.TurnCommand.Execute(page.Steps[0]);
        Assert.IsTrue(page.Steps[0].IsOff);
    }

    // On a profile that signs in with the Azure CLI: the steps left on that it can't run are named
    // before a run, each step it can't reach says why in its panel, and a run goes as it would.
    [TestMethod]
    public async Task The_steps_the_sign_in_cant_run_are_named_before_a_run_each_says_why_and_nothing_is_stopped()
    {
        FakeStep queue = FakeStep.Passing("queue");
        FakeStep roles = FakeStep.Passing("roles");
        FakeStep requests = FakeStep.Passing("requests");
        FakeStep alerts = FakeStep.Passing("alerts");
        StepReach cant = new(true, AppTexts.ReachCant.Format(), CloudTexts.IncidentHintScope.Format());
        StepReach less = new(false, AppTexts.ReachApprovals.Format(), CloudTexts.PimHintScopes.Format());
        RunbookPageViewModel page = new(FakeStep.Book(queue, roles, requests, alerts), new RunbookRunner(clock), clock, history)
        {
            Reach = new Dictionary<string, StepReach> { ["queue"] = cant, ["roles"] = cant, ["requests"] = less },
        };
        List<string?> said = [];
        page.PropertyChanged += (_, e) => said.Add(e.PropertyName);

        Assert.AreEqual(AppTexts.ReachRun.FormatCount(2, new TextValue("steps", "Step queue and Step roles")), page.ReachText);
        Assert.IsTrue(page.HasReach);
        Assert.AreEqual("True:True True:True True:False False:False", string.Join(' ', page.Steps.Select(step => $"{step.HasReach}:{step.CantRun}")));
        Assert.AreEqual((AppTexts.ReachBlockCant.Format(), cant.Why, less.Line, less.Why), (page.Steps[0].ReachText, page.Steps[0].ReachWhy, page.Steps[2].ReachText, page.Steps[2].ReachWhy));
        Assert.AreEqual((string.Empty, string.Empty, null), (page.Steps[3].ReachText, page.Steps[3].ReachWhy, page.Steps[3].Reach));

        page.TurnCommand.Execute(page.Steps[0]);
        Assert.AreEqual(AppTexts.ReachRun.FormatCount(1, new TextValue("steps", "Step roles")), page.ReachText);
        Assert.Contains(nameof(RunbookPageViewModel.HasReach), said);
        page.TurnCommand.Execute(page.Steps[1]);
        Assert.AreEqual((string.Empty, false), (page.ReachText, page.HasReach));
        page.TurnCommand.Execute(page.Steps[0]);
        page.TurnCommand.Execute(page.Steps[1]);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("1 1 1 1", string.Join(' ', new[] { queue, roles, requests, alerts }.Select(step => step.Runs)));
        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.IsTrue(page.HasReach, "Said before each run, whatever the last one did.");

        RunbookPageViewModel told = Page(FakeStep.Passing("queue"));
        Assert.AreEqual((string.Empty, false, false), (told.ReachText, told.HasReach, told.Steps[0].HasReach));
        Assert.ThrowsExactly<ArgumentNullException>(() => new RunbookPageViewModel(FakeStep.Book(FakeStep.Passing("a")), new RunbookRunner(clock), clock, history) { Reach = null! });
    }

    // A role activated in the run can take a while to reach a service: a step refused after it says
    // so before its own hint, in this run and its re-runs. Not for a refusal that isn't one, Jira's,
    // or a step the sign-in can't run at all; and not in a run that activated nothing.
    [TestMethod]
    public async Task A_step_refused_after_a_role_was_activated_in_the_run_says_the_role_may_not_have_taken_effect_yet()
    {
        int asked = 0;
        FakeStep pim = new("pim", [], (_, _) => Task.FromResult(new StepOutcome(
            ++asked == 1
                ? CloudTexts.StepPimActivated.With(new TextValue("role", "Security Reader"), new TextValue("lasts", "1h"))
                : CloudTexts.StepPimAlready.With(new TextValue("role", "Security Reader")),
            [])));
        FakeStep second = new("second", [], (_, _) => Task.FromResult(new StepOutcome(CloudTexts.StepPimActivated.With(new TextValue("role", "Global Reader"), new TextValue("lasts", "1h")), [])));
        FakeStep hunt = FakeStep.Failing("hunt", Refused("Microsoft Graph", 403), "pim", "second");
        FakeStep queue = FakeStep.Failing("queue", Refused("Microsoft Graph", 403), "pim", "second");
        FakeStep record = FakeStep.Failing("record", Refused(JiraApi.Name, 403), "pim", "second");
        FakeStep gone = FakeStep.Failing("gone", Refused("Microsoft Graph", 404), "pim", "second");
        RunbookPageViewModel page = new(FakeStep.Book(pim, second, hunt, queue, record, gone), new RunbookRunner(clock), clock, history)
        {
            Reach = new Dictionary<string, StepReach> { ["queue"] = new(true, AppTexts.ReachCant.Format(), CloudTexts.IncidentHintScope.Format()) },
        };
        string own = CloudTexts.HuntingHintScopeApp.Format();
        string fresh = AppTexts.ReachFresh.FormatCount(2, new TextValue("roles", "Security Reader and Global Reader"));

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual($"{fresh} {own}", page.Steps[2].Hint);
        Assert.AreEqual($"{own}|{own}|{own}", string.Join('|', page.Steps.Skip(3).Select(step => step.Hint)));

        // Re-run failed steps keeps what the run activated: the roles were activated in it.
        await page.RunAgainCommand.ExecuteAsync(null);
        Assert.AreEqual((1, $"{fresh} {own}"), (asked, page.Steps[2].Hint));

        // A run from the start finds the first role already active, and the second sent again.
        await page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual($"{AppTexts.ReachFresh.FormatCount(1, new TextValue("roles", "Global Reader"))} {own}", page.Steps[2].Hint);

        RunbookPageViewModel none = Page(FakeStep.Passing("pim"), FakeStep.Failing("hunt", Refused("Microsoft Graph", 403), "pim"));
        await none.RunCommand.ExecuteAsync(null);
        Assert.AreEqual(own, none.Steps[1].Hint);
    }

    [TestMethod]
    public async Task Stop_keeps_what_finished_says_the_run_was_stopped_and_a_run_again_finishes_the_rest()
    {
        FakeStep slow = new("slow", ["quick"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return FakeStep.Outcome("slow");
        });
        FakeStep last = FakeStep.Passing("last", "slow");
        RunbookPageViewModel page = Page(FakeStep.Passing("quick"), slow, last);
        Assert.IsFalse(page.StopCommand.CanExecute(null));

        Task run = page.RunCommand.ExecuteAsync(null);
        Assert.IsTrue(page.StopCommand.CanExecute(null));
        page.StopCommand.Execute(null);
        await run;

        Assert.AreEqual("Succeeded Stopped Waiting", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((page.Steps[1], false, true), (page.SelectedStep, page.Steps[1].IsFailed, page.Steps[1].IsLeftOver));
        Assert.AreEqual((AppTexts.RunsStateStopped.Format(), AppTexts.RunsWhyStopped.Format()), (page.Steps[1].StatusLine, page.Steps[1].Summary));
        Assert.AreEqual(AppTexts.RunsSummaryHalted.FormatCount(3, new TextValue("done", 1)) + " " + AppTexts.RunsSummaryFinish.Format(), page.SummaryText);
        Assert.AreEqual((false, true), (page.StopCommand.CanExecute(null), page.RunAgainCommand.CanExecute(null)));
        Assert.AreEqual(PageMark.Attention, page.Mark);
        Assert.AreEqual((true, AppTexts.RunsHistoryStopped.Format(), false), (page.History.Single().IsStopped, page.History.Single().StoppedText, page.History.Single().HasFailure));

        Task again = page.RunAgainCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        await again;

        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((1, false, string.Empty), (last.Runs, page.History[0].IsStopped, page.History[0].StoppedText));
        Assert.AreEqual(PageMark.Good, page.Mark);
    }

    // A manual check asks the person on its panel, which is shown, and says so above the diagram; the
    // steps that don't wait for it run meanwhile, and those after it wait for the answer.
    [TestMethod]
    public async Task A_manual_check_asks_on_its_panel_holds_up_only_the_steps_after_it_and_its_answer_counts()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), Check("mailbox", "a"), FakeStep.Passing("after", "mailbox"), FakeStep.Passing("apart", "a"));
        RunbookStepViewModel mailbox = page.Steps[1];

        Task run = page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("a mailbox apart after", string.Join(' ', page.Steps.Select(step => step.Id)));
        Assert.AreEqual("Succeeded Running Succeeded Waiting", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((true, mailbox, true), (mailbox.IsAsking, page.SelectedStep, page.IsAsking));
        Assert.AreEqual("Action required: Phishing mailbox.", page.AskingText);
        Assert.AreEqual(AppTexts.RunsSummaryRunning.FormatCount(4, new TextValue("done", 2)), page.SummaryText);

        mailbox.Note = "Report from the CFO needs follow-up.";
        mailbox.FoundCommand.Execute(null);
        await run;

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((false, string.Empty, true), (page.IsAsking, page.AskingText, mailbox.NeedsAttention));
        Assert.AreEqual(("Found something", "Report from the CFO needs follow-up."), (mailbox.StatusLine, mailbox.Summary));
        Assert.AreEqual(AppTexts.RunsSummaryDoneLook.FormatCount(4, new TextValue("seconds", 0.0), new TextValue("looks", 1)), page.SummaryText);
        Assert.AreEqual(PageMark.Attention, page.Mark);
    }

    // Two checks asking at once: the one on show stays on show, and once answered the next is shown.
    [TestMethod]
    public async Task Of_two_manual_checks_asking_the_one_on_show_stays_and_the_next_is_shown_once_it_is_answered()
    {
        RunbookPageViewModel page = Page(Check("mailbox"), Check("log"));

        Task run = page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((page.Steps[0], "Action required: Phishing mailbox and Phishing mailbox."), (page.SelectedStep, page.AskingText));
        page.Steps[0].DoneCommand.Execute(null);
        Assert.AreEqual((page.Steps[1], "Action required: Phishing mailbox."), (page.SelectedStep, page.AskingText));
        page.Steps[1].SkipCommand.Execute(null);
        await run;

        Assert.AreEqual("Succeeded NotNeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(1, new TextValue("seconds", 0.0)) + " " + AppTexts.RunsSummarySkippedChecks.FormatCount(1), page.SummaryText);
        Assert.AreEqual("1 manual check skipped", page.History.Single().OffText);
    }

    // Cancel run ends the wait, and Re-run failed steps asks again; a check answered is kept, skipped included.
    [TestMethod]
    public async Task Stop_ends_a_manual_checks_wait_and_a_run_again_asks_again_but_keeps_one_answered()
    {
        int tries = 0;
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        RunbookPageViewModel page = Page(flaky, Check("mailbox"), Check("log"));

        Task run = page.RunCommand.ExecuteAsync(null);
        page.Steps[1].SkipCommand.Execute(null);
        page.Steps[2].Note = "Half read.";
        page.StopCommand.Execute(null);
        await run;

        Assert.AreEqual("Failed NotNeeded Stopped", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual((false, false, true), (page.IsAsking, page.Steps[2].IsAsking, page.RunAgainCommand.CanExecute(null)));

        Task again = page.RunAgainCommand.ExecuteAsync(null);

        Assert.AreEqual((false, true, "Half read."), (page.Steps[1].IsAsking, page.Steps[2].IsAsking, page.Steps[2].Note), "The check skipped is kept; the one cancelled asks again, with what was typed.");
        Assert.AreEqual("Skipped", page.Steps[1].StatusLine);
        page.Steps[2].DoneCommand.Execute(null);
        await again;

        Assert.AreEqual("Succeeded NotNeeded Succeeded", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual("Half read.", page.Steps[2].Summary);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    // On another page, a note in the corner says the run waits for the person, until they close it.
    [TestMethod]
    public async Task A_manual_check_asking_while_its_page_is_not_on_show_leaves_a_note_that_stays()
    {
        RunbookPageViewModel page = Page(Check("mailbox"));
        ShellViewModel shell = new([page, Page(FakeStep.Passing("other"))], null, isDemo: true, "1.2.3", clock: clock);
        shell.CurrentPage = shell.Pages[1];

        Task run = page.RunCommand.ExecuteAsync(null);

        ToastViewModel asked = shell.Toasts.Items.Single();
        Assert.AreEqual(($"{page.Name}: Phishing mailbox requires action.", false), (asked.Text, asked.IsFailure));
        asked.OpenCommand.Execute(null);
        Assert.AreSame(page, shell.CurrentPage);
        page.Steps[0].DoneCommand.Execute(null);
        await run;

        Assert.AreEqual((StepState.Succeeded, "Done"), (page.Steps[0].State, page.Steps[0].StatusLine));
    }

    // On a schedule a runbook with a manual check left on is offered, never run by itself.
    [TestMethod]
    public void A_runbook_with_a_manual_check_left_on_waits_for_the_person_on_a_schedule()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), Check("mailbox", "a"));
        RunbookPageViewModel off = new(FakeStep.Book(FakeStep.Passing("a"), Check("mailbox", "a")), new RunbookRunner(clock), clock, history, new HashSet<string>(["mailbox"], StringComparer.Ordinal));

        Assert.AreEqual(AppTexts.ScheduleWaitsForManual.Format(), page.WaitsForPerson);
        Assert.IsNull(off.WaitsForPerson);
        Assert.IsNull(Page(FakeStep.Passing("a")).WaitsForPerson);
    }

    // A condition on several manual checks counts them as checks.
    [TestMethod]
    public void A_condition_on_several_manual_checks_counts_them_as_checks()
    {
        RunbookStep record = new Recorder("jira", "mailbox", "log");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [Check("mailbox"), Check("log"), record], onlyIf: new Dictionary<string, StepCondition>(StringComparer.Ordinal) { ["jira"] = new StepCondition([], StepTest.NeedsLook) });

        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);

        Assert.AreEqual(RunbookPageViewModel.SeveralWords(StepTest.NeedsLook, AppTexts.RunsOnlyIfChecks.Format(new TextValue("count", 2))), page.Steps[2].OnlyIfText);
    }

    [TestMethod]
    public async Task While_a_run_is_under_way_it_says_how_far_it_has_got_and_cannot_be_started_again()
    {
        FakeStep slow = new("slow", ["quick"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return FakeStep.Outcome("slow");
        });
        RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("quick"), slow), new RunbookRunner(clock), clock, history);

        Task run = page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.IsRunning);
        Assert.AreEqual(PageMark.Busy, page.Mark);
        Assert.IsFalse(page.RunCommand.CanExecute(null));
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
        Assert.AreEqual(AppTexts.RunsSummaryRunning.FormatCount(2, new TextValue("done", 1)), page.SummaryText);
        Assert.AreEqual(StepState.Running, page.Steps[1].State);

        clock.Advance(TimeSpan.FromSeconds(2));
        await run;

        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 2.0)), page.SummaryText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task When_a_step_fails_the_rest_stands_and_the_failed_step_is_opened()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Failing("broken", new TimeoutException(), "a"), FakeStep.Passing("after", "broken"), FakeStep.Passing("apart", "a"));

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("Succeeded Failed Succeeded Skipped", string.Join(' ', page.Steps.Select(step => step.State)));
        Assert.AreEqual("broken", page.SelectedStep.Id);
        Assert.AreEqual(AppTexts.RunsSummaryStopped.FormatCount(4, new TextValue("done", 2)) + " " + AppTexts.RunsSummaryFix.Format(), page.SummaryText);
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));
    }

    // A report goes to others: it says how the run went, not which button to press next.
    [TestMethod]
    public async Task A_report_says_how_the_run_went_without_what_to_do_on_this_page()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), FakeStep.Failing("broken", new TimeoutException(), "a"));
        List<string> copied = [];
        page.Connect(text => { copied.Add(text); return true; });
        await page.RunCommand.ExecuteAsync(null);

        page.CopyReportCommand.Execute(null);

        StringAssert.Contains(copied.Single(), " " + AppTexts.RunsSummaryStopped.FormatCount(2, new TextValue("done", 1)) + Environment.NewLine, StringComparison.Ordinal);
        Assert.DoesNotContain(AppTexts.RunsSummaryFix.Format(), copied.Single());
    }

    // Every step disabled on this device: nothing ran, and nothing failed to say fix.
    [TestMethod]
    public async Task A_run_with_every_step_disabled_says_no_steps_ran()
    {
        FakeStep only = FakeStep.Passing("only");
        RunbookPageViewModel page = new(FakeStep.Book(only), new RunbookRunner(clock), clock, history, new HashSet<string>(["only"]));

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(0, only.Runs);
        Assert.AreEqual(AppTexts.RunsSummaryNoneRan.Format() + " " + AppTexts.RunsSummaryOff.Format(new TextValue("off", 1)), page.SummaryText);
        Assert.AreEqual(AppTexts.RunsHistoryNoneRan.Format(), page.History[0].OutcomeText);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    // A run again gives the rest the inputs the run started with: once the boxes hold others, it is
    // not offered, and the summary says to start a new run.
    [TestMethod]
    public async Task Once_the_inputs_change_after_a_run_re_run_is_not_offered_until_they_are_put_back()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);
        FakeStep hunt = FakeStep.Failing("hunt", new TimeoutException());
        Runbook book = new("look", FakeStep.Outcome("look").Summary, FakeStep.Outcome("look").Summary, [hunt], inputs: inputs);
        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);
        (RunInputViewModel device, RunInputViewModel ip) = (page.Inputs[0], page.Inputs[1]);
        device.Text = "lt-con-0142";
        await page.RunCommand.ExecuteAsync(null);
        string failed = AppTexts.RunsSummaryStopped.FormatCount(1, new TextValue("done", 0));
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));

        int told = 0;
        page.RunAgainCommand.CanExecuteChanged += (_, _) => told++;
        device.Text = "lt-con-0143";

        Assert.IsGreaterThan(0, told);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
        Assert.AreEqual(failed + " " + AppTexts.RunsSummaryInputsChanged.Format(), page.SummaryText);
        Assert.IsTrue(page.RunCommand.CanExecute(null), "Run starts again with the new values.");

        // The same values written another way are the same values.
        device.Text = " lt-con-0142 ";
        ip.Text = " ";
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));
        Assert.AreEqual(failed + " " + AppTexts.RunsSummaryFix.Format(), page.SummaryText);

        ip.Text = "203.0.113.42";
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
        await page.RunAgainCommand.ExecuteAsync(null);
        Assert.AreEqual(1, hunt.Runs, "Asked for anyway, it runs nothing.");
    }

    // Steps kept from a run on an earlier day, such as a sign-in or a role activated, may no longer
    // hold: after midnight, Re-run is not offered, and the page says so as it comes on show.
    [TestMethod]
    public async Task A_run_from_an_earlier_day_cannot_be_re_run_and_says_to_start_a_new_one()
    {
        FakeStep signIn = FakeStep.Passing("sign-in");
        FakeStep hunt = FakeStep.Failing("hunt", new TimeoutException(), "sign-in");
        RunbookPageViewModel page = Page(signIn, hunt);
        ShellViewModel shell = new([page, Page(FakeStep.Passing("other"))], null, isDemo: true, "1.2.3", clock: clock);
        await page.RunCommand.ExecuteAsync(null);
        Assert.IsTrue(page.RunAgainCommand.CanExecute(null));
        shell.CurrentPage = shell.Pages[1];

        // 07:30 in the person's time: the day turns at 23:00 UTC.
        clock.Advance(TimeSpan.FromHours(16.5));
        await page.RunAgainCommand.ExecuteAsync(null);
        Assert.AreEqual((1, 1), (signIn.Runs, hunt.Runs), "Asked for anyway after midnight, it runs nothing.");

        shell.CurrentPage = page;

        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
        Assert.AreEqual(
            AppTexts.RunsSummaryStopped.FormatCount(2, new TextValue("done", 1)) + " "
                + AppTexts.RunsSummaryEarlierDay.Format(new TextValue("when", AppTexts.RunsWhenYesterday.Format(new TextValue("time", "07:30")))),
            page.SummaryText);
        await page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual(2, signIn.Runs, "Run starts again from the sign-in.");
    }

    [TestMethod]
    public async Task Running_again_does_only_what_did_not_finish_and_adds_to_the_time()
    {
        int tries = 0;
        FakeStep fine = new("fine", [], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1), clock, stop);
            return FakeStep.Outcome("fine");
        });
        FakeStep flaky = new("flaky", ["fine"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return ++tries == 1 ? throw new TimeoutException() : FakeStep.Outcome("flaky");
        });
        RunbookPageViewModel page = new(FakeStep.Book(fine, flaky), new RunbookRunner(clock), clock, history);

        Task first = page.RunCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(1));
        clock.Advance(TimeSpan.FromSeconds(2));
        await first;
        Task second = page.RunAgainCommand.ExecuteAsync(null);

        // What succeeded keeps its result while the rest runs again.
        Assert.AreEqual("Succeeded Running", string.Join(' ', page.Steps.Select(step => step.State)));
        clock.Advance(TimeSpan.FromSeconds(2));
        await second;

        Assert.AreEqual(1, fine.Runs);
        Assert.AreEqual(2, flaky.Runs);
        Assert.IsTrue(page.Steps.All(step => step.State == StepState.Succeeded));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 5.0)), page.SummaryText);
        Assert.IsFalse(page.RunAgainCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task A_fresh_run_starts_every_step_again()
    {
        FakeStep a = FakeStep.Passing("a");
        RunbookPageViewModel page = Page(a);

        await page.RunCommand.ExecuteAsync(null);
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(2, a.Runs);
    }

    [TestMethod]
    public async Task Changes_that_happen_on_another_thread_are_brought_back_to_the_pages_own()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"));
        CountingContext home = new();
        SynchronizationContext? before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(home);
        try
        {
            await page.RunCommand.ExecuteAsync(null);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }

        // Running and done were both posted, not applied where they happened.
        Assert.IsGreaterThanOrEqualTo(2, home.Posts);
        Assert.AreEqual(StepState.Succeeded, page.Steps[0].State);
    }

    // What a step found goes on: its table to the clipboard, a hunt's query to the Hunting page.
    [TestMethod]
    public async Task A_steps_table_is_copied_tab_separated_and_a_hunt_step_opens_in_hunting_once_connected()
    {
        HuntStep hunt = new("logons", StepWords.With(), StepWords.With(), "DeviceLogonEvents | take 2", new TwoRows(), [], HuntWindow.LastWeek, workspace: "law-soc");
        FakeStep table = new("table", [], (_, _) => Task.FromResult(new StepOutcome(StepWords.With(), [], new StepTable(["Device", "Seen"], [["web01", "today"], ["web\t02", "a\nweek ago"]]))));
        RunbookPageViewModel page = Page(hunt, table);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        Assert.IsFalse(page.CopyTableCommand.CanExecute(null));
        Assert.IsFalse(page.OpenInHuntingCommand.CanExecute(null), "Nothing to open it in until the app connects the page.");
        Assert.IsTrue(page.Steps[0].IsHunt);
        Assert.IsFalse(page.Steps[1].IsHunt);

        List<string> copied = [];
        List<(HuntStep Step, string Query)> opened = [];
        page.Connect(text => { copied.Add(text); return true; }, (step, query) => opened.Add((step, query)));
        Assert.IsTrue(page.OpenInHuntingCommand.CanExecute(null), "A hunt's query can be opened before it has run.");
        Assert.IsFalse(page.CopyTableCommand.CanExecute(null));

        page.OpenInHuntingCommand.Execute(null);
        Assert.AreSame(hunt, opened.Single().Step);
        Assert.AreEqual("DeviceLogonEvents | take 2", opened.Single().Query);

        await page.RunCommand.ExecuteAsync(null);
        page.SelectedStep = page.Steps[1];
        Assert.IsFalse(page.OpenInHuntingCommand.CanExecute(null));
        page.CopyTableCommand.Execute(null);

        Assert.AreEqual("Device\tSeen\nweb01\ttoday\nweb 02\ta week ago", copied.Single().ReplaceLineEndings("\n"));
        Assert.AreEqual(AppTexts.RunsTableCopied.FormatCount(2), shell.Toasts.Items.Single().Text);
    }

    // Given the devices a step found, a hunt opens as it last ran, lists and all; before a run, with them empty.
    [TestMethod]
    public async Task A_hunt_given_lists_opens_in_hunting_as_it_last_ran()
    {
        FakeStep found = new("found", [], (_, _) => Task.FromResult(new StepOutcome(StepWords.With(), [], new StepTable(["Device"], [["web01"]]))));
        HuntStep hunt = new("deep", StepWords.With(), StepWords.With(), "T | where D in (found_Device)", new TwoRows(), ["found"], uses: [new HuntInput("found_Device", "found", "Device", "Found")]);
        RunbookPageViewModel page = Page(found, hunt);
        List<string> opened = [];
        page.Connect(_ => true, (_, query) => opened.Add(query));
        page.SelectedStep = page.Steps[1];

        page.OpenInHuntingCommand.Execute(null);
        await page.RunCommand.ExecuteAsync(null);
        page.OpenInHuntingCommand.Execute(null);

        Assert.AreEqual("let found_Device = dynamic([]);\nT | where D in (found_Device)", opened[0]);
        Assert.AreEqual("let found_Device = dynamic([\"web01\"]);\nT | where D in (found_Device)", opened[1]);
    }

    // A check's results lead to its page, such as Alerts; a step with no page has nothing to open.
    [TestMethod]
    public void A_check_step_opens_its_page_once_connected_and_a_step_with_none_cannot()
    {
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        AlertsStep alerts = new("alerts", StepWords.With(), StepWords.With(), sessions.For(DemoTenant.Profile).Alerts, []);
        RunbookPageViewModel page = Page(alerts, FakeStep.Passing("plain"));
        Assert.IsFalse(page.OpenPageCommand.CanExecute(null), "Nowhere to go until the app connects the page.");

        List<string> opened = [];
        page.Connect(_ => true, openPage: (id, step) => opened.Add($"{id} {step.Id}"));
        Assert.IsTrue(page.OpenPageCommand.CanExecute(null), "Its page can be opened before it has run.");
        page.OpenPageCommand.Execute(null);
        Assert.AreEqual("alerts alerts", opened.Single());

        page.SelectedStep = page.Steps[1];
        Assert.IsFalse(page.OpenPageCommand.CanExecute(null));
        page.OpenPageCommand.Execute(null);
        Assert.HasCount(1, opened);
    }

    [TestMethod]
    public async Task A_table_the_clipboard_would_not_take_says_so()
    {
        FakeStep table = new("table", [], (_, _) => Task.FromResult(new StepOutcome(StepWords.With(), [], new StepTable(["Device"], [["web01"]]))));
        RunbookPageViewModel page = Page(table);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        page.Connect(_ => false);
        await page.RunCommand.ExecuteAsync(null);

        page.CopyTableCommand.Execute(null);

        Assert.AreEqual((AppTexts.RunsTableCopyFailed.Format(), true), (shell.Toasts.Items.Single().Text, shell.Toasts.Items.Single().IsFailure));
        Assert.ThrowsExactly<ArgumentNullException>(() => page.Connect(null!));
    }

    // A step's table goes on as far as its find box leaves it: copied, or saved as CSV in a file named
    // for the runbook, the step and when the run began, in the person's own time. A cancelled save
    // says nothing.
    [TestMethod]
    public async Task A_steps_table_is_saved_as_csv_named_for_the_step_and_copy_and_save_take_the_rows_found()
    {
        FakeStep table = new("table", [], (_, _) => Task.FromResult(new StepOutcome(StepWords.With(), [], new StepTable(["Device", "Seen"], [["web01", "today"], ["web02", "a week ago"]]))));
        RunbookPageViewModel page = Page(table);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        List<string> copied = [];
        Saver saver = new(SaveOutcome.Saved);
        Assert.IsFalse(page.CanSaveTables);
        page.Connect(text => { copied.Add(text); return true; }, saver: saver);
        Assert.IsTrue(page.CanSaveTables);
        Assert.IsFalse(page.SaveTableCommand.CanExecute(null), "Nothing to save before a run.");

        await page.RunCommand.ExecuteAsync(null);
        page.SelectedStep.Grid!.Find = "week";
        page.CopyTableCommand.Execute(null);
        page.SaveTableCommand.Execute(null);
        saver.Outcome = SaveOutcome.Failed;
        page.SaveTableCommand.Execute(null);
        saver.Outcome = SaveOutcome.Cancelled;
        page.SaveTableCommand.Execute(null);

        Assert.AreEqual("Device\tSeen\nweb02\ta week ago", copied.Single().ReplaceLineEndings("\n"));
        Assert.AreEqual(("book-table-20261216-0730.csv", "csv", "Device,Seen\r\nweb02,a week ago\r\n"), (saver.Offered!.Name, saver.Offered.Extension, saver.Offered.Text));
        Assert.AreEqual(
            $"{AppTexts.RunsTableCopied.FormatCount(1)}:False|{AppTexts.ResultsSaved.FormatCount(1)}:False|{AppTexts.ResultsSaveFailed.Format()}:True",
            string.Join('|', shell.Toasts.Items.Select(toast => $"{toast.Text}:{toast.IsFailure}")));
    }

    // A cell's value is copied as the service gave it, a time in UTC included, whatever zone it is drawn in.
    [TestMethod]
    public async Task A_cells_value_is_copied_as_the_service_gave_it_and_a_busy_clipboard_says_so()
    {
        FakeStep table = new("table", [], (_, _) => Task.FromResult(new StepOutcome(StepWords.With(), [], new StepTable(["Seen"], [["2026-12-16T05:30:00Z"]]))));
        RunbookPageViewModel page = Page(table);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        bool takes = true;
        List<string> copied = [];
        Assert.IsFalse(page.CopyValueCommand.CanExecute(new ResultCell("web01", 72, 0)), "No clipboard until the app connects the page.");
        page.Connect(text => { copied.Add(text); return takes; });
        await page.RunCommand.ExecuteAsync(null);
        ResultCell cell = page.SelectedStep.Grid!.Rows[0].Cells[0];

        page.CopyValueCommand.Execute(cell);
        takes = false;
        page.CopyValueCommand.Execute(cell);

        Assert.AreEqual(("2026-12-16 06:30:00", "2026-12-16T05:30:00Z"), (cell.Shown, copied[0]));
        Assert.IsFalse(page.CopyValueCommand.CanExecute(null));
        Assert.AreEqual(
            $"{AppTexts.ResultsValueCopied.Format()}:False|{AppTexts.ResultsCopyFailed.Format()}:True",
            string.Join('|', shell.Toasts.Items.Select(toast => $"{toast.Text}:{toast.IsFailure}")));
    }

    // A row leads to the page the step built for it, such as an incident's in the portal, which it
    // opens or copies; nothing a cell holds is ever opened, however much it looks like an address.
    [TestMethod]
    public async Task A_row_opens_or_copies_the_page_the_step_built_for_it_and_never_what_a_cell_holds()
    {
        Uri incident = new("https://security.microsoft.com/incidents/7?tid=00000000-0000-0000-0000-000000000001");
        FakeStep table = new("incidents", [], (_, _) => Task.FromResult(new StepOutcome(
            StepWords.With(),
            [],
            new StepTable(["Id", "Url"], [["7", "https://evil.example/"], ["8", "https://contoso.example/"]]) { Links = [incident, null] })));
        RunbookPageViewModel page = Page(table);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        Opener opener = new();
        List<string> copied = [];
        page.Connect(_ => true);
        await page.RunCommand.ExecuteAsync(null);
        ResultGridViewModel grid = page.SelectedStep.Grid!;
        Assert.IsFalse(page.OpenRowCommand.CanExecute(grid.Rows[0].Cells[0]), "Nothing opens a browser until the app connects one.");

        page.Connect(text => { copied.Add(text); return true; }, opener: opener);
        page.CopyRowLinkCommand.Execute(grid.Rows[0].Cells[1]);
        foreach (ResultCell cell in grid.Rows.SelectMany(row => row.Cells))
        {
            page.OpenRowCommand.Execute(cell);
        }

        page.OpenRowCommand.Execute(new ResultCell("https://evil.example/", 72, 1));
        opener.Works = false;
        page.OpenRowCommand.Execute(grid.Rows[0].Cells[1]);

        Assert.AreEqual($"{incident} {incident} {incident}", string.Join(' ', opener.Opened));
        Assert.AreEqual(incident.AbsoluteUri, copied.Single());
        Assert.IsFalse(page.OpenRowCommand.CanExecute(grid.Rows[1].Cells[0]), "A row the step gave no page.");
        Assert.IsFalse(page.CopyRowLinkCommand.CanExecute(grid.Rows[1].Cells[0]));
        Assert.IsFalse(page.OpenRowCommand.CanExecute(null));
        Assert.AreEqual(
            $"{AppTexts.ResultsLinkCopied.Format()}:False|{AppTexts.ResultsRowNotOpened.Format()}:True",
            string.Join('|', shell.Toasts.Items.Select(toast => $"{toast.Text}:{toast.IsFailure}")));
    }

    // A fact that leads to a page, such as the Jira issue a step raised, opens it in the browser or
    // copies its address; one that is only words does neither.
    [TestMethod]
    public async Task A_fact_that_leads_to_a_page_opens_it_or_copies_its_link_and_says_when_it_could_not()
    {
        Uri issue = new("https://contoso-demo.atlassian.net/browse/OPS-123");
        FakeStep raised = new("raise", [], (_, _) => Task.FromResult(new StepOutcome(
            StepWords.With(),
            [new StepFact(StepWords.With(), "OPS-123"), new StepFact(StepWords.With(), issue.AbsoluteUri) { Link = issue, LinkName = "OPS-123" }])));
        RunbookPageViewModel page = Page(raised);
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        Opener opener = new();
        bool takes = true;
        List<string> copied = [];
        page.Connect(text => { copied.Add(text); return takes; }, opener: opener);
        await page.RunCommand.ExecuteAsync(null);
        (StepFactViewModel words, StepFactViewModel link) = (page.SelectedStep.ResultFacts[0], page.SelectedStep.ResultFacts[1]);

        page.OpenFactCommand.Execute(link);
        page.CopyFactLinkCommand.Execute(link);
        opener.Works = false;
        takes = false;
        page.OpenFactCommand.Execute(link);
        page.CopyFactLinkCommand.Execute(link);

        Assert.AreEqual($"{issue} {issue}", string.Join(' ', opener.Opened));
        Assert.AreEqual(issue.AbsoluteUri, copied[0]);
        Assert.IsFalse(page.OpenFactCommand.CanExecute(words));
        Assert.IsFalse(page.CopyFactLinkCommand.CanExecute(words));
        Assert.AreEqual(
            $"{AppTexts.ResultsLinkCopied.Format()}:False|{AppTexts.ResultsNotOpened.Format(new TextValue("name", "OPS-123"))}:True|{AppTexts.ResultsCopyFailed.Format()}:True",
            string.Join('|', shell.Toasts.Items.Select(toast => $"{toast.Text}:{toast.IsFailure}")));
    }

    // A finished run is written up for whoever comes next: copied, or saved as a file named for the
    // runbook and when the run began, in the person's own time.
    [TestMethod]
    public async Task A_finished_run_is_copied_as_a_report_or_saved_as_markdown_named_for_when_it_began()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"));
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        List<string> copied = [];
        Saver saver = new(SaveOutcome.Saved);
        Assert.IsFalse(page.CanSaveReports);
        page.Connect(text => { copied.Add(text); return true; }, saver: saver);
        Assert.IsTrue(page.CanSaveReports);
        Assert.IsFalse(page.HasRun);
        Assert.IsFalse(page.CopyReportCommand.CanExecute(null), "Nothing to report before a run.");
        Assert.IsFalse(page.SaveReportCommand.CanExecute(null));

        await page.RunCommand.ExecuteAsync(null);
        Assert.IsTrue(page.HasRun);
        page.CopyReportCommand.Execute(null);
        page.SaveReportCommand.Execute(null);

        string report = copied.Single().ReplaceLineEndings("\n");
        Assert.StartsWith("# A runbook for tests\n\nStarted 2026-12-16 07:30, duration 0 s. ", report);
        StringAssert.Contains(report, "| Step a | ", StringComparison.Ordinal);
        Assert.AreEqual(("book-20261216-0730.md", "md", copied[0]), (saver.Offered!.Name, saver.Offered.Extension, saver.Offered.Text));
        Assert.AreEqual(
            $"{AppTexts.RunsReportCopied.Format()}|{AppTexts.RunsReportSaved.Format()}",
            string.Join('|', shell.Toasts.Items.Select(toast => toast.Text)));
    }

    // The note a run was given goes in its report as given at Run, though the box has changed since.
    [TestMethod]
    public async Task A_note_the_run_was_given_goes_in_its_report()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("handover", RunInputKind.Note, Optional: true)]);
        Runbook book = new("look", FakeStep.Outcome("look").Summary, FakeStep.Outcome("look").Summary, [FakeStep.Passing("hunt")], inputs: inputs);
        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);
        List<string> copied = [];
        page.Connect(text => { copied.Add(text); return true; });
        Assert.IsTrue(page.Inputs[1].IsNote);
        page.Inputs[0].Text = "lt-con-0142";
        page.Inputs[1].Text = "Host isolated.\r\nWaiting on OPS-123.";
        await page.RunCommand.ExecuteAsync(null);
        page.Inputs[1].Text = "Something else.";

        page.CopyReportCommand.Execute(null);

        string report = copied.Single().ReplaceLineEndings("\n");
        StringAssert.Contains(report, "\n\n**handover**\n\nHost isolated.  \nWaiting on OPS-123.\n\n| Step |", StringComparison.Ordinal);
        Assert.DoesNotContain("lt-con-0142", report);
    }

    [TestMethod]
    public async Task A_report_the_clipboard_or_the_disk_would_not_take_says_so_and_a_cancelled_save_says_nothing()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("a"));
        ShellViewModel shell = new([page], null, isDemo: true, "1.2.3", clock: clock);
        Saver saver = new(SaveOutcome.Failed);
        page.Connect(_ => false, saver: saver);
        await page.RunCommand.ExecuteAsync(null);

        page.CopyReportCommand.Execute(null);
        page.SaveReportCommand.Execute(null);
        saver.Outcome = SaveOutcome.Cancelled;
        page.SaveReportCommand.Execute(null);

        Assert.AreEqual(
            $"{AppTexts.RunsTableCopyFailed.Format()}:True|{AppTexts.RunsReportSaveFailed.Format()}:True",
            string.Join('|', shell.Toasts.Items.Select(toast => $"{toast.Text}:{toast.IsFailure}")));
    }

    // A run again of what was left over is part of the same run: the report keeps when it began.
    [TestMethod]
    public async Task A_run_again_keeps_the_reports_start()
    {
        int tries = 0;
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        RunbookPageViewModel page = Page(FakeStep.Passing("a"), flaky);
        List<string> copied = [];
        page.Connect(text => { copied.Add(text); return true; });
        await page.RunCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(5));

        await page.RunAgainCommand.ExecuteAsync(null);
        page.CopyReportCommand.Execute(null);

        StringAssert.Contains(copied.Single(), "Started 2026-12-16 07:30", StringComparison.Ordinal);
        Assert.IsFalse(page.CanSaveReports);
        Assert.IsFalse(page.SaveReportCommand.CanExecute(null));
    }

    private static FakeTimeProvider Clock()
    {
        FakeTimeProvider made = new(Morning);
        made.SetLocalTimeZone(AnHourAhead);
        return made;
    }

    // Run waits for what the runbook asks for, the field says what is wrong as it is typed, and the
    // run is given what was typed, made plain. The fields are locked while it runs.
    [TestMethod]
    public async Task Run_waits_for_what_the_runbook_asks_for_and_the_run_is_given_it()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);
        Runbook book = new("look", FakeStep.Outcome("look").Summary, FakeStep.Outcome("look").Summary, [FakeStep.Passing("a")], inputs: inputs);
        RunbookPageViewModel page = new(book, new RunbookRunner(clock), clock, history);
        (RunInputViewModel device, RunInputViewModel ip) = (page.Inputs[0], page.Inputs[1]);

        Assert.IsTrue(page.HasInputs);
        Assert.IsFalse(Page(FakeStep.Passing("a")).HasInputs);
        Assert.AreEqual(("device", "Device", "IP address, optional"), (device.Name, device.Label, ip.Label));
        Assert.AreEqual((false, "Enter the required inputs to run.", string.Empty), (page.RunCommand.CanExecute(null), page.SummaryText, device.Problem));

        device.Text = "lt con";
        Assert.AreEqual((true, false), (device.HasProblem, page.RunCommand.CanExecute(null)));
        device.Text = " lt-con-0142 ";
        ip.Text = "nowhere";
        Assert.AreEqual((false, true, false), (device.HasProblem, ip.HasProblem, page.RunCommand.CanExecute(null)));
        ip.Text = " ";
        Assert.AreEqual((true, "Not run yet."), (page.RunCommand.CanExecute(null), page.SummaryText));

        List<string?> changed = [];
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(("lt-con-0142", string.Empty), (inputs.Values["device"], inputs.Values["ip"]));
        Assert.AreEqual(2, changed.Count(name => name == nameof(RunbookPageViewModel.CanEditInputs)), "Locked as it ran, and open again after.");
        Assert.IsTrue(page.CanEditInputs);
        device.Text = string.Empty;
        Assert.AreNotEqual("Enter the required inputs to run.", page.SummaryText, "Once it has run, the summary is the run's.");
    }

    // A preview runs every read, and a step that changes something only plans it: the page says so
    // first, the planned step shows what it would send and is opened, and nothing is kept.
    [TestMethod]
    public async Task A_preview_runs_every_read_plans_each_change_and_is_never_kept()
    {
        FakeStep check = FakeStep.Passing("check");
        Writer writer = new("writer", "check");
        RunbookPageViewModel page = Page(check, writer);

        await page.PreviewCommand.ExecuteAsync(null);

        Assert.AreEqual((1, 0, 1), (check.Runs, writer.Runs, writer.Previews));
        Assert.AreEqual($"{AppTexts.RunsSummaryPreview.Format()} {AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0))}", page.SummaryText);
        RunbookStepViewModel planned = page.Steps[1];
        Assert.AreEqual((true, true, false, "Preview, not sent", "Preview"), (page.IsPreview, planned.IsPlanned, page.Steps[0].IsPlanned, planned.StatusLine, planned.StateText));
        Assert.AreEqual(("Would add a comment.", "comment (not sent)", "Checks for today."), (planned.Summary, planned.DraftHeading, planned.DraftText));
        Assert.AreEqual((false, false), (page.Steps[0].HasDraft, string.IsNullOrEmpty(planned.DraftText)));
        Assert.AreSame(planned, page.SelectedStep);
        Assert.AreEqual((false, PageMark.None, string.Empty), (page.HasHistory, page.Mark, page.MarkText));
        Assert.AreEqual((true, true, true), (page.HasRun, page.RunCommand.CanExecute(null), page.PreviewCommand.CanExecute(null)));
        RunbookPageViewModel later = Page(check, writer);
        await later.LoadHistoryCommand.ExecuteAsync(null);
        Assert.IsFalse(later.HasHistory, "A preview is never kept.");
    }

    // A preview that fails offers no Re-run failed steps, nor says to select it: a step's advice says
    // to preview again, and the summary says nothing more.
    [TestMethod]
    public async Task A_preview_that_fails_offers_no_re_run_and_says_to_preview_again()
    {
        AuthException notSignedIn = new(CloudTexts.StepSignInNotReady.With(new TextValue("problem", "no account")), CloudTexts.StepSignInNotReadyHint.With());
        RunbookPageViewModel page = Page(FakeStep.Failing("sign-in", notSignedIn), FakeStep.Failing("crash", new InvalidOperationException()), FakeStep.Passing("a"));

        await page.PreviewCommand.ExecuteAsync(null);

        Assert.AreEqual($"{AppTexts.RunsSummaryPreview.Format()} {AppTexts.RunsSummaryStopped.FormatCount(3, new TextValue("done", 1))}", page.SummaryText);
        Assert.AreEqual((false, false, false), (page.RunAgainCommand.CanExecute(null), page.Steps[0].IsLeftOver, page.Steps[1].IsLeftOver));
        Assert.AreEqual((AppTexts.RunsPreviewSignInHint.Format(), AppTexts.RunsCrashedHintPreview.Format()), (page.Steps[0].Hint, page.Steps[1].Hint));
        Assert.AreSame(page.Steps[0], page.SelectedStep);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((CloudTexts.StepSignInNotReadyHint.Format(), AppTexts.RunsCrashedHint.Format()), (page.Steps[0].Hint, page.Steps[1].Hint));
        Assert.AreEqual((true, true, false), (page.RunAgainCommand.CanExecute(null), page.Steps[0].IsLeftOver, page.IsPreview));
    }

    // Run after a preview starts from nothing: every step runs, the change is sent, and the run is kept.
    [TestMethod]
    public async Task Run_after_a_preview_starts_from_nothing_and_is_kept()
    {
        FakeStep check = FakeStep.Passing("check");
        Writer writer = new("writer", "check");
        RunbookPageViewModel page = Page(check, writer);
        await page.PreviewCommand.ExecuteAsync(null);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((2, 1, 1), (check.Runs, writer.Runs, writer.Previews));
        Assert.AreEqual((false, false, string.Empty), (page.IsPreview, page.Steps[1].IsPlanned, page.Steps[1].DraftText));
        Assert.AreEqual(AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0)), page.SummaryText);
        Assert.AreEqual((1, PageMark.Good), (page.History.Count, page.Mark));
    }

    // While a preview is under way the page says so, and Cancel says what it cancels; a cancelled
    // preview has nothing to finish.
    [TestMethod]
    public async Task While_a_preview_is_under_way_it_says_so_and_once_cancelled_has_nothing_to_finish()
    {
        FakeStep slow = new("slow", ["quick"], async (_, stop) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), clock, stop);
            return FakeStep.Outcome("slow");
        });
        RunbookPageViewModel page = Page(FakeStep.Passing("quick"), slow);
        Assert.AreEqual(AppTexts.RunsStop.Format(), page.StopText);

        Task preview = page.PreviewCommand.ExecuteAsync(null);

        Assert.AreEqual((true, PageMark.Busy, false, false), (page.IsRunning, page.Mark, page.RunCommand.CanExecute(null), page.PreviewCommand.CanExecute(null)));
        Assert.AreEqual(AppTexts.RunsSummaryPreviewing.FormatCount(2, new TextValue("done", 1)), page.SummaryText);
        Assert.AreEqual(AppTexts.RunsStopPreview.Format(), page.StopText);
        page.StopCommand.Execute(null);
        await preview;

        Assert.AreEqual($"{AppTexts.RunsSummaryPreview.Format()} {AppTexts.RunsSummaryHalted.FormatCount(2, new TextValue("done", 1))}", page.SummaryText);
        Assert.AreEqual((AppTexts.RunsWhyStoppedPreview.Format(), false, false), (page.Steps[1].Summary, page.Steps[1].IsLeftOver, page.RunAgainCommand.CanExecute(null)));
        Assert.IsFalse(page.HasHistory);
    }

    // A preview's report says at the top that nothing was sent, and ends with what each change would
    // have sent; saved, its name says it was a preview.
    [TestMethod]
    public async Task A_previews_report_says_so_at_the_top_and_shows_what_each_change_would_send()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("check"), new Writer("writer", "check"));
        List<string> copied = [];
        Saver saver = new(SaveOutcome.Saved);
        page.Connect(text => { copied.Add(text); return true; }, saver: saver);
        await page.PreviewCommand.ExecuteAsync(null);

        page.CopyReportCommand.Execute(null);
        page.SaveReportCommand.Execute(null);

        string report = copied.Single().ReplaceLineEndings("\n");
        Assert.StartsWith($"# A runbook for tests\n\n{AppTexts.RunsSummaryPreview.Format()}\n\nStarted 2026-12-16 07:30, duration 0 s. {AppTexts.RunsSummaryDone.FormatCount(2, new TextValue("seconds", 0.0))}\n", report);
        Assert.EndsWith("| Preview, not sent | Would add a comment. |\n\n## Step writer is done.\n\nWould add a comment.\n\ncomment (not sent)\n\n```\nChecks for today.\n```\n", report);
        Assert.AreEqual(("book-preview-20261216-0730.md", copied[0]), (saver.Offered!.Name, saver.Offered.Text));
    }

    // The rail's mark speaks for today's runs: a preview after one leaves the mark, and its words, to the run.
    [TestMethod]
    public async Task A_preview_after_todays_run_leaves_the_rails_mark_to_the_run()
    {
        RunbookPageViewModel page = Page(FakeStep.Passing("check"), new Writer("writer", "check"));
        await page.RunCommand.ExecuteAsync(null);
        string ran = page.SummaryText;

        await page.PreviewCommand.ExecuteAsync(null);

        Assert.AreNotEqual(ran, page.SummaryText);
        Assert.AreEqual((PageMark.Good, AppTexts.RunsSummaryToday.FormatCount(2, new TextValue("time", "07:30"), new TextValue("done", 2))), (page.Mark, page.MarkText));
        Assert.HasCount(1, page.History);
    }

    private RunbookPageViewModel Page(params RunbookStep[] steps) => new(FakeStep.Book(steps), new RunbookRunner(clock), clock, history);

    // A step that changes something, as a Jira comment does: a run sends it, and a preview only plans it.
    private sealed class Writer(string id, params string[] dependsOn) : RunbookStep(id, StepKind.Record, FakeStep.Outcome(id).Summary, FakeStep.Outcome(id).Summary, dependsOn)
    {
        private static readonly TextEntry Would = new("test.writer.would", "Would add a comment.");
        private static readonly TextEntry Label = new("test.writer.label", "comment", kind: TextKind.Label);

        public int Runs { get; private set; }

        public int Previews { get; private set; }

        public override bool Changes => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Runs++;
            return Task.FromResult(FakeStep.Outcome(Id));
        }

        public override Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Previews++;
            return Task.FromResult(new StepOutcome(Would.With(), []) { Planned = true, Draft = new StepDraft(Label.With(), "Checks for today.") });
        }
    }

    private static ManualStep Check(string id, params string[] after) =>
        new(id, ManualName.With(), ManualName.With(), after, "Open the SOC mailbox.\nReview new reports.");

    // A service's refusal, with the hint a reader gives a browser sign-in's.
    private static ApiException Refused(string api, int status) => new(CloudTexts.HuntingEmpty.With(), CloudTexts.HuntingHintScopeApp.With()) { Api = api, Status = status };

    // A step that is not a check: a role, say.
    private sealed class Gate(string id) : RunbookStep(id, StepKind.Elevate, FakeStep.Outcome(id).Summary, FakeStep.Outcome(id).Summary, [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromResult(FakeStep.Outcome(Id));
    }

    // A step that records the checks it waits for, as a Jira step does: with a warning when one of them didn't succeed.
    private sealed class Recorder(string id, params string[] dependsOn) : RunbookStep(id, StepKind.Record, FakeStep.Outcome(id).Summary, FakeStep.Outcome(id).Summary, dependsOn)
    {
        public int Runs { get; private set; }

        public override bool Records => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public override Task<StepOutcome> RecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken)
        {
            Runs++;
            return Task.FromResult(new StepOutcome(FakeStep.Outcome(Id).Summary, [], NeedsAttention: waited.Any(report => report.State != StepState.Succeeded)));
        }
    }

    // Stands in for a UI thread's context: counts what is posted to it, and runs it at once.
    private sealed class CountingContext : SynchronizationContext
    {
        public int Posts { get; private set; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            Posts++;
            d(state);
        }
    }

    private static readonly TextEntry StepWords = new("test.step.words", "A step for tests");

    private sealed class TwoRows : IHuntRunner
    {
        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromResult(new HuntResult(["Name"], [["web01"], ["web02"]], TimeSpan.Zero));
    }

    // Says what it was asked to open, and never opens anything.
    private sealed class Opener : ILinkOpener
    {
        public List<Uri> Opened { get; } = [];

        public bool Works { get; set; } = true;

        public bool Open(Uri address)
        {
            Opened.Add(address);
            return Works;
        }
    }

    private sealed class Saver(SaveOutcome outcome) : IFileSaver
    {
        public SaveOutcome Outcome { get; set; } = outcome;

        public FileOffer? Offered { get; private set; }

        public SaveOutcome Save(FileOffer offer)
        {
            Offered = offer;
            return Outcome;
        }
    }
}
