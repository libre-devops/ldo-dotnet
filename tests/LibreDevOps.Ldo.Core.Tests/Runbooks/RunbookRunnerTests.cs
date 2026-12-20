using System.Diagnostics;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Testing.Runbooks;
using LibreDevOps.Ldo.Testing.Tracing;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class RunbookRunnerTests
{
    [TestMethod]
    public async Task Every_step_runs_once_and_the_reports_come_in_the_order_the_steps_are_listed()
    {
        FakeStep a = FakeStep.Passing("a");
        FakeStep b = FakeStep.Passing("b", "a");
        FakeStep c = FakeStep.Passing("c", "a");
        List<string> told = [];

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(a, b, c), [], report => told.Add($"{report.StepId}:{report.State}"), CancellationToken.None);

        Assert.AreEqual("a:Succeeded b:Succeeded c:Succeeded", string.Join(' ', reports.Select(report => $"{report.StepId}:{report.State}")));
        Assert.AreEqual("a:Running a:Succeeded b:Running b:Succeeded c:Running c:Succeeded", string.Join(' ', told));
        Assert.AreEqual(3, a.Runs + b.Runs + c.Runs);
        Assert.IsTrue(reports.All(report => report.Outcome is not null && report.Error is null));
    }

    [TestMethod]
    public async Task A_step_is_given_what_the_steps_it_needs_gave()
    {
        FakeStep last = FakeStep.Passing("last", "a", "b");

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(FakeStep.Passing("a"), FakeStep.Passing("b"), FakeStep.Passing("other"), last), [], _ => { }, CancellationToken.None);

        Assert.IsNotNull(last.Given);
        Assert.HasCount(2, last.Given);
        Assert.AreSame(reports[0].Outcome, last.Given["a"]);
        Assert.AreSame(reports[1].Outcome, last.Given["b"]);
    }

    [TestMethod]
    public async Task The_steps_of_a_stage_run_side_by_side_and_each_is_timed_on_the_clock()
    {
        FakeTimeProvider clock = new();
        FakeStep quick = Slow("quick", clock, seconds: 1);
        FakeStep slow = Slow("slow", clock, seconds: 3);
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(FakeStep.Book(quick, slow), [], _ => { }, CancellationToken.None);

        // Both are under way before either has finished, so three seconds see both done, not four.
        Assert.AreEqual(2, quick.Runs + slow.Runs);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsFalse(run.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(2));
        IReadOnlyList<StepReport> reports = await run;

        Assert.AreEqual(TimeSpan.FromSeconds(1), reports[0].Took);
        Assert.AreEqual(TimeSpan.FromSeconds(3), reports[1].Took);
    }

    // A manual check waiting for its answer holds up the record that waits for it, and nothing else:
    // a step after one beside it starts as soon as that one ends.
    [TestMethod]
    public async Task A_step_that_takes_long_holds_up_only_the_steps_that_wait_for_it()
    {
        FakeTimeProvider clock = new();
        FakeStep slow = Slow("slow", clock, seconds: 5);
        FakeStep quick = FakeStep.Passing("quick");
        FakeStep next = FakeStep.Passing("next", "quick");
        FakeStep last = FakeStep.Passing("last", "slow", "next");
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(FakeStep.Book(slow, quick, next, last), [], _ => { }, CancellationToken.None);

        Assert.AreEqual((1, 1, 0), (quick.Runs, next.Runs, last.Runs));
        Assert.IsFalse(run.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(5));
        IReadOnlyList<StepReport> reports = await run;

        Assert.AreEqual("Succeeded Succeeded Succeeded Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual(1, last.Runs);
        Assert.HasCount(2, last.Given!);
    }

    [TestMethod]
    public async Task A_step_that_fails_stops_only_the_steps_that_need_it()
    {
        InvalidOperationException boom = new("boom");
        FakeStep needsBroken = FakeStep.Passing("needs-broken", "broken");
        FakeStep needsThat = FakeStep.Passing("needs-that", "needs-broken");
        FakeStep apart = FakeStep.Passing("apart", "fine");
        List<string> told = [];

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(
            FakeStep.Book(FakeStep.Passing("fine"), FakeStep.Failing("broken", boom), needsBroken, apart, needsThat),
            [],
            report => told.Add($"{report.StepId}:{report.State}"),
            CancellationToken.None);

        Assert.AreEqual("Succeeded Failed Skipped Succeeded Skipped", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreSame(boom, reports[1].Error);
        Assert.IsNull(reports[1].Outcome);
        Assert.AreEqual(0, needsBroken.Runs + needsThat.Runs);
        Assert.AreEqual(1, apart.Runs);
        Assert.Contains("broken:Failed", told);
        Assert.Contains("needs-broken:Skipped", told);
        Assert.Contains("needs-that:Skipped", told);
    }

    [TestMethod]
    public async Task A_step_that_throws_before_it_gives_a_task_fails_alone_too()
    {
        FakeStep thrower = new("thrower", [], (_, _) => throw new FormatException("bad"));

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(thrower, FakeStep.Passing("fine")), [], _ => { }, CancellationToken.None);

        Assert.AreEqual("Failed Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.IsInstanceOfType<FormatException>(reports[0].Error);
    }

    [TestMethod]
    public async Task A_cancellation_nobody_asked_for_such_as_a_timeout_is_the_step_failing_and_the_rest_carry_on()
    {
        FakeStep timedOut = FakeStep.Failing("timed-out", new TaskCanceledException());

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(timedOut, FakeStep.Passing("fine")), [], _ => { }, CancellationToken.None);

        Assert.AreEqual("Failed Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.IsInstanceOfType<TaskCanceledException>(reports[0].Error);
    }

    [TestMethod]
    public async Task Stopping_the_run_keeps_what_finished_stops_what_runs_and_starts_nothing_more()
    {
        FakeTimeProvider clock = new();
        using CancellationTokenSource stop = new();
        List<string> told = [];
        FakeStep after = FakeStep.Passing("after", "slow");
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(
            FakeStep.Book(FakeStep.Passing("quick"), Slow("slow", clock, 5), after), [], report => told.Add($"{report.StepId}:{report.State}"), stop.Token);

        await stop.CancelAsync();
        IReadOnlyList<StepReport> reports = await run;

        Assert.AreEqual("Succeeded Stopped Waiting", string.Join(' ', reports.Select(report => report.State)));
        Assert.IsNull(reports[1].Error);
        Assert.AreEqual(0, after.Runs);
        Assert.AreEqual("quick:Running quick:Succeeded slow:Running slow:Stopped", string.Join(' ', told));
    }

    [TestMethod]
    public async Task A_run_stopped_before_it_starts_runs_nothing()
    {
        FakeStep only = FakeStep.Passing("only");

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(only), [], _ => { }, new CancellationToken(canceled: true));

        Assert.AreEqual((StepState.Waiting, 0), (reports.Single().State, only.Runs));
    }

    [TestMethod]
    public async Task A_second_run_does_only_what_did_not_succeed_the_first_time()
    {
        int tries = 0;
        FakeStep fine = FakeStep.Passing("fine");
        FakeStep flaky = new("flaky", ["fine"], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        FakeStep after = FakeStep.Passing("after", "flaky");
        Runbook runbook = FakeStep.Book(fine, flaky, after);
        RunbookRunner runner = Runner();

        IReadOnlyList<StepReport> first = await runner.RunAsync(runbook, [], _ => { }, CancellationToken.None);
        List<string> told = [];
        IReadOnlyList<StepReport> second = await runner.RunAsync(runbook, first, report => told.Add($"{report.StepId}:{report.State}"), CancellationToken.None);

        Assert.AreEqual("Succeeded Failed Skipped", string.Join(' ', first.Select(report => report.State)));
        Assert.AreEqual("Succeeded Succeeded Succeeded", string.Join(' ', second.Select(report => report.State)));
        Assert.AreSame(first[0], second[0]);
        Assert.AreEqual(1, fine.Runs);
        Assert.AreEqual(2, flaky.Runs);
        Assert.AreEqual(1, after.Runs);
        Assert.AreEqual("flaky:Running flaky:Succeeded after:Running after:Succeeded", string.Join(' ', told));
    }

    // Such as forgetting a sign-in refused before: a run again, whose sign-in step is kept, asks again too.
    [TestMethod]
    public async Task What_a_runbook_does_as_each_run_starts_is_done_before_any_step_on_every_run_and_run_again()
    {
        List<string> told = [];
        int tries = 0;
        FakeStep kept = new("kept", [], (_, _) =>
        {
            told.Add("kept ran");
            return Task.FromResult(FakeStep.Outcome("kept"));
        });
        FakeStep flaky = new("flaky", ["kept"], (_, _) =>
        {
            told.Add("flaky ran");
            return ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky"));
        });
        Runbook runbook = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [kept, flaky]) { Starting = () => told.Add("starting") };
        RunbookRunner runner = Runner();

        IReadOnlyList<StepReport> first = await runner.RunAsync(runbook, [], _ => { }, CancellationToken.None);
        _ = await runner.RunAsync(runbook, first, _ => { }, CancellationToken.None);

        Assert.AreEqual("starting|kept ran|flaky ran|starting|flaky ran", string.Join('|', told));
        Assert.IsNull(FakeStep.Book(kept).Starting);
    }

    [TestMethod]
    public async Task A_step_turned_off_is_passed_over_and_the_steps_after_it_run_without_its_outcome()
    {
        FakeStep pim = FakeStep.Passing("pim");
        FakeStep hunt = FakeStep.Passing("hunt", "pim");
        FakeStep record = FakeStep.Passing("record", "hunt");
        List<string> told = [];

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(pim, hunt, record), [], report => told.Add($"{report.StepId}:{report.State}"), new HashSet<string>(["pim"]), CancellationToken.None);

        Assert.AreEqual("TurnedOff Succeeded Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual((0, 1), (pim.Runs, hunt.Runs));
        Assert.IsEmpty(hunt.Given!);
        Assert.AreEqual("pim:TurnedOff", told[0]);
        Assert.IsNull(reports[0].Outcome);
    }

    // Only if alerts found some: the deep hunt runs when they did; when they did not, it is not
    // needed, and the record after it runs as if it had done its part.
    [TestMethod]
    [DataRow(true, "Succeeded Succeeded Succeeded", 1)]
    [DataRow(false, "Succeeded NotNeeded Succeeded", 0)]
    public async Task A_step_runs_only_if_its_condition_is_met_and_the_steps_after_one_not_needed_still_run(bool found, string states, int deepRuns)
    {
        StepTable rows = new(["Device"], found ? [["web01"]] : []);
        FakeStep alerts = new("alerts", [], (_, _) => Task.FromResult(new StepOutcome(FakeStep.Outcome("alerts").Summary, [], rows)));
        FakeStep deep = FakeStep.Passing("deep", "alerts");
        FakeStep record = FakeStep.Passing("record", "alerts", "deep");
        List<string> told = [];
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [alerts, deep, record], new Dictionary<string, StepCondition> { ["deep"] = new("alerts", StepTest.FoundSome) });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], report => told.Add($"{report.StepId}:{report.State}"), CancellationToken.None);

        Assert.AreEqual(states, string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual((deepRuns, 1), (deep.Runs, record.Runs));
        Assert.AreEqual(found ? 2 : 1, record.Given!.Count);
        Assert.AreEqual(!found, told.Contains("deep:NotNeeded"));
    }

    // A manual check the person skipped: it says so in an outcome of its own, the steps after it run
    // without it, and its span and measurement say it was skipped, not that it failed.
    [TestMethod]
    public async Task A_step_that_says_it_was_not_needed_ends_not_needed_and_the_steps_after_it_still_run()
    {
        using SpanRecorder spans = new(RunbookRunner.SourceName);
        using MetricCollector<double> measured = new(CoreMetrics.StepDuration);
        FakeStep mailbox = new("mailbox", [], (_, _) => Task.FromResult(FakeStep.Outcome("mailbox") with { NotNeeded = true }));
        FakeStep after = FakeStep.Passing("after", "mailbox");

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(FakeStep.Book(mailbox, after), [], _ => { }, CancellationToken.None);

        Assert.AreEqual("NotNeeded Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual(FakeStep.Outcome("mailbox").Summary.ToString(), reports[0].Outcome!.Summary.ToString());
        Assert.IsEmpty(after.Given!);
        Assert.AreEqual("skipped", spans.Named("mailbox").GetTagItem(SpanTags.Outcome));
        Assert.AreEqual("skipped succeeded", string.Join(' ', measured.GetMeasurementSnapshot().Select(one => one.Tags[SpanTags.Outcome])));
    }

    // The person's skip is an answer, kept as one that succeeded is; a condition not met is asked again.
    [TestMethod]
    public async Task A_second_run_keeps_a_step_that_said_it_was_not_needed_and_asks_again_of_one_whose_condition_was_not_met()
    {
        int tries = 0;
        FakeStep mailbox = new("mailbox", [], (_, _) => Task.FromResult(FakeStep.Outcome("mailbox") with { NotNeeded = true }));
        FakeStep alerts = Finding("alerts", some: false);
        FakeStep deep = FakeStep.Passing("deep", "alerts");
        FakeStep flaky = new("flaky", ["mailbox"], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [mailbox, alerts, deep, flaky], new Dictionary<string, StepCondition> { ["deep"] = new("alerts", StepTest.FoundSome) });
        RunbookRunner runner = Runner();

        IReadOnlyList<StepReport> first = await runner.RunAsync(book, [], _ => { }, CancellationToken.None);
        List<string> told = [];
        IReadOnlyList<StepReport> second = await runner.RunAsync(book, first, report => told.Add($"{report.StepId}:{report.State}"), CancellationToken.None);

        Assert.AreEqual("NotNeeded Succeeded NotNeeded Failed", string.Join(' ', first.Select(report => report.State)));
        Assert.AreEqual("NotNeeded Succeeded NotNeeded Succeeded", string.Join(' ', second.Select(report => report.State)));
        Assert.AreSame(first[0], second[0]);
        Assert.AreEqual((1, 0, 2), (mailbox.Runs, deep.Runs, flaky.Runs));
        Assert.AreEqual("deep:NotNeeded flaky:Running flaky:Succeeded", string.Join(' ', told));
        Assert.AreEqual((true, false), (first[0].IsSettled, first[2].IsSettled));
    }

    // A condition on a step that did not run, turned off here, is never met.
    [TestMethod]
    public async Task A_step_whose_condition_asks_about_a_step_turned_off_is_not_needed()
    {
        FakeStep alerts = FakeStep.Passing("alerts");
        FakeStep deep = FakeStep.Passing("deep", "alerts");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [alerts, deep], new Dictionary<string, StepCondition> { ["deep"] = new("alerts", StepTest.LooksFine) });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, new HashSet<string>(["alerts"]), CancellationToken.None);

        Assert.AreEqual("TurnedOff NotNeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual(0, deep.Runs);
    }

    // Raise only if any check found rows, hunt on only if none did: over every step each waits for,
    // or the steps one names, and a check turned off is left out of the count.
    [TestMethod]
    [DataRow("some none", "", "Succeeded Succeeded Succeeded Succeeded NotNeeded", DisplayName = "one check found rows")]
    [DataRow("none none", "", "Succeeded Succeeded Succeeded NotNeeded Succeeded", DisplayName = "neither found rows")]
    [DataRow("some none", "incidents", "TurnedOff Succeeded Succeeded NotNeeded Succeeded", DisplayName = "the check that found rows turned off")]
    public async Task A_condition_over_several_steps_asks_about_every_one_and_leaves_out_one_turned_off(string found, string off, string states)
    {
        string[] finds = found.Split(' ');
        FakeStep incidents = Finding("incidents", finds[0] == "some");
        FakeStep alerts = Finding("alerts", finds[1] == "some");
        FakeStep pim = FakeStep.Passing("pim");
        FakeStep raise = FakeStep.Passing("raise", "incidents", "alerts");
        FakeStep deeper = FakeStep.Passing("deeper", "pim", "incidents", "alerts");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [incidents, alerts, pim, raise, deeper], new Dictionary<string, StepCondition>
        {
            ["raise"] = new([], StepTest.FoundSome),
            ["deeper"] = new(["incidents", "alerts"], StepTest.FoundNone),
        });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, new HashSet<string>(off.Split(' ', StringSplitOptions.RemoveEmptyEntries)), CancellationToken.None);

        Assert.AreEqual(states, string.Join(' ', reports.Select(report => report.State)));
    }

    // One hunt fails: the record still runs, told what became of each check, and the step after a
    // failed check that is not a record is skipped as before.
    [TestMethod]
    public async Task A_record_runs_when_one_check_failed_and_is_told_what_became_of_every_check_in_order()
    {
        InvalidOperationException boom = new("boom");
        Recorder record = new("record", "fixes", "broken", "quiet", "off");
        FakeStep after = FakeStep.Passing("after", "fixes", "broken");
        FakeStep quiet = FakeStep.Passing("quiet", "fixes");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [FakeStep.Passing("fixes"), FakeStep.Failing("broken", boom), FakeStep.Passing("off"), quiet, record, after], new Dictionary<string, StepCondition>
        {
            ["quiet"] = new("fixes", StepTest.NeedsLook),
        });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, new HashSet<string>(["off"]), CancellationToken.None);

        Assert.AreEqual("Succeeded Failed TurnedOff NotNeeded Succeeded Skipped", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual("fixes:Succeeded broken:Failed quiet:NotNeeded off:TurnedOff", string.Join(' ', record.Told!.Select(report => $"{report.StepId}:{report.State}")));
        Assert.AreSame(boom, record.Told![1].Error);
        Assert.AreSame(reports[0].Outcome, record.Told[0].Outcome);
        Assert.AreEqual(0, after.Runs);
    }

    // With nothing to record a record is skipped, as any step is when what it waits for failed.
    [TestMethod]
    public async Task A_record_all_of_whose_checks_failed_or_were_skipped_is_skipped()
    {
        Recorder record = new("record", "broken", "behind");
        Runbook book = FakeStep.Book(FakeStep.Failing("pim", new TimeoutException()), FakeStep.Failing("broken", new FormatException("bad")), FakeStep.Passing("behind", "pim"), record);

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, CancellationToken.None);

        Assert.AreEqual("Failed Failed Skipped Skipped", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual(0, record.Runs);
    }

    // As any step: one whose checks were all turned off, or not needed, runs, and says so.
    [TestMethod]
    public async Task A_record_whose_checks_were_all_turned_off_or_not_needed_runs_as_any_step_does()
    {
        Recorder record = new("record", "off", "quiet");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [FakeStep.Passing("off"), FakeStep.Passing("fixes"), FakeStep.Passing("quiet", "fixes"), record], new Dictionary<string, StepCondition>
        {
            ["quiet"] = new("fixes", StepTest.NeedsLook),
        });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, new HashSet<string>(["off"]), CancellationToken.None);

        Assert.AreEqual(("TurnedOff Succeeded NotNeeded Succeeded", 1), (string.Join(' ', reports.Select(report => report.State)), record.Runs));
        Assert.AreEqual("off:TurnedOff quiet:NotNeeded", string.Join(' ', record.Told!.Select(report => $"{report.StepId}:{report.State}")));
    }

    // Raise only if any check has a warning: a check that failed is left out of "any", so the
    // record runs on what the others found; found none needs every check's answer, so it doesn't.
    [TestMethod]
    [DataRow(StepTest.NeedsLook, true, "Succeeded Failed Succeeded", DisplayName = "a warning beside a failure")]
    [DataRow(StepTest.NeedsLook, false, "Succeeded Failed NotNeeded", DisplayName = "no warning beside a failure")]
    [DataRow(StepTest.FoundNone, false, "Succeeded Failed NotNeeded", DisplayName = "found none beside a failure")]
    public async Task A_records_own_condition_is_asked_of_the_checks_that_ran(StepTest test, bool look, string states)
    {
        FakeStep alerts = new("alerts", [], (_, _) => Task.FromResult(new StepOutcome(FakeStep.Outcome("alerts").Summary, [], new StepTable(["Id"], []), NeedsAttention: look)));
        Recorder record = new("record", "alerts", "broken");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [alerts, FakeStep.Failing("broken", new FormatException("bad")), record], new Dictionary<string, StepCondition> { ["record"] = new([], test) });

        IReadOnlyList<StepReport> reports = await Runner().RunAsync(book, [], _ => { }, CancellationToken.None);

        Assert.AreEqual(states, string.Join(' ', reports.Select(report => report.State)));
    }

    // Re-run failed steps: the check that failed now succeeds, and the record kept from the first run
    // records again with what it found and what the kept check gave. Failing again, nothing new is
    // found, and the record is kept as it was.
    [TestMethod]
    public async Task A_record_kept_from_a_run_records_again_when_a_check_it_records_succeeds_on_a_run_again()
    {
        int tries = 0;
        FakeStep fixes = FakeStep.Passing("fixes");
        FakeStep flaky = new("flaky", [], (_, _) => ++tries <= 2 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        Recorder record = new("record", "fixes", "flaky");
        Runbook book = FakeStep.Book(fixes, flaky, record);
        RunbookRunner runner = Runner();

        IReadOnlyList<StepReport> first = await runner.RunAsync(book, [], _ => { }, CancellationToken.None);
        List<string> told = [];
        IReadOnlyList<StepReport> second = await runner.RunAsync(book, first, report => told.Add($"{report.StepId}:{report.State}"), CancellationToken.None);
        Assert.AreEqual(("Succeeded Failed Succeeded", 1), (string.Join(' ', first.Select(report => report.State)), record.Runs));
        Assert.AreEqual(("Succeeded Failed Succeeded", "flaky:Running flaky:Failed", 1), (string.Join(' ', second.Select(report => report.State)), string.Join(' ', told), record.Runs));
        Assert.AreSame(first[2], second[2]);

        IReadOnlyList<StepReport> third = await runner.RunAsync(book, second, _ => { }, CancellationToken.None);

        Assert.AreEqual(("Succeeded Succeeded Succeeded", 2, 1), (string.Join(' ', third.Select(report => report.State)), record.Runs, fixes.Runs));
        Assert.AreEqual("fixes:Succeeded flaky:Succeeded", string.Join(' ', record.Told!.Select(report => $"{report.StepId}:{report.State}")));
        Assert.AreSame(first[0], record.Told![0]);
        Assert.AreNotSame(first[2], third[2]);
    }

    // A record kept from a run that would not run now (turned off, or its condition no longer met)
    // keeps what it did then: what it wrote is still there.
    [TestMethod]
    [DataRow(true, DisplayName = "turned off since")]
    [DataRow(false, DisplayName = "condition no longer met")]
    public async Task A_record_kept_from_a_run_that_would_not_run_now_keeps_what_it_did_then(bool off)
    {
        int tries = 0;
        FakeStep alerts = new("alerts", [], (_, _) => Task.FromResult(new StepOutcome(FakeStep.Outcome("alerts").Summary, [], null, NeedsAttention: true)));
        FakeStep flaky = new("flaky", [], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        Recorder record = new("record", "alerts", "flaky");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [alerts, flaky, record], new Dictionary<string, StepCondition> { ["record"] = new([], StepTest.NeedsLook) });
        RunbookRunner runner = Runner();
        IReadOnlyList<StepReport> first = await runner.RunAsync(book, [], _ => { }, CancellationToken.None);

        // Run again with the alerts kept no more: they are read again and pass, and so does the flaky check.
        StepReport[] kept = off ? [.. first] : [first[1], first[2]];
        string[] turnedOff = off ? ["record"] : [];
        book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [FakeStep.Passing("alerts"), flaky, record], new Dictionary<string, StepCondition> { ["record"] = new([], StepTest.NeedsLook) });
        IReadOnlyList<StepReport> second = await runner.RunAsync(book, kept, _ => { }, new HashSet<string>(turnedOff), CancellationToken.None);

        Assert.AreEqual(("Succeeded", 1), (first[2].State.ToString(), record.Runs));
        Assert.AreSame(first[2], second[2]);
        Assert.AreEqual(StepState.Succeeded, second[1].State);
    }

    // Stopped part way, a run starts nothing more: a record after a check that was stopped never runs.
    [TestMethod]
    public async Task A_run_stopped_while_a_check_runs_never_starts_the_record()
    {
        FakeTimeProvider clock = new();
        using CancellationTokenSource stop = new();
        Recorder record = new("record", "quick", "slow");
        Task<IReadOnlyList<StepReport>> run = new RunbookRunner(clock).RunAsync(FakeStep.Book(FakeStep.Passing("quick"), Slow("slow", clock, 5), record), [], _ => { }, stop.Token);

        await stop.CancelAsync();
        IReadOnlyList<StepReport> reports = await run;

        Assert.AreEqual(("Succeeded Stopped Waiting", 0), (string.Join(' ', reports.Select(report => report.State)), record.Runs));
    }

    [TestMethod]
    public async Task A_step_run_again_is_still_given_what_a_kept_step_gave()
    {
        FakeStep fine = FakeStep.Passing("fine");
        int tries = 0;
        FakeStep flaky = new("flaky", ["fine"], (_, _) => ++tries == 1 ? Task.FromException<StepOutcome>(new TimeoutException()) : Task.FromResult(FakeStep.Outcome("flaky")));
        Runbook runbook = FakeStep.Book(fine, flaky);
        RunbookRunner runner = Runner();

        IReadOnlyList<StepReport> first = await runner.RunAsync(runbook, [], _ => { }, CancellationToken.None);
        await runner.RunAsync(runbook, first, _ => { }, CancellationToken.None);

        Assert.IsNotNull(flaky.Given);
        Assert.AreSame(first[0].Outcome, flaky.Given["fine"]);
    }

    [TestMethod]
    public async Task A_run_is_a_trace_of_its_own_and_each_step_a_span_under_it_saying_how_it_ended()
    {
        using SpanRecorder spans = new(RunbookRunner.SourceName);
        using MetricCollector<double> measured = new(CoreMetrics.StepDuration);
        using Activity outer = new("outer");
        _ = outer.Start();

        _ = await Runner().RunAsync(FakeStep.Book(FakeStep.Passing("fine"), FakeStep.Failing("broken", new FormatException("bad"))), [], _ => { }, CancellationToken.None);
        using CancellationTokenSource stop = new();
        FakeStep stopping = new("stopped", [], async (_, _) =>
        {
            await stop.CancelAsync();
            throw new OperationCanceledException(stop.Token);
        });
        _ = await Runner().RunAsync(FakeStep.Book(stopping), [], _ => { }, stop.Token);

        Activity run = spans.Stopped.First(span => span.DisplayName == "book");
        Assert.IsNull(run.ParentId);
        Assert.AreEqual("LibreDevOps.Ldo.Core.Runbooks.RunbookRunner.RunAsync", SpanTags.ReadCode(run).Function);
        Assert.AreEqual("src/LibreDevOps.Ldo.Core/Runbooks/RunbookRunner.cs", SpanTags.ReadCode(run).File);
        Assert.AreEqual(run.SpanId, spans.Named("fine").ParentSpanId);
        Assert.AreEqual(
            "fine:succeeded broken:failed stopped:cancelled",
            string.Join(' ', "fine broken stopped".Split(' ').Select(id => $"{id}:{spans.Named(id).GetTagItem(SpanTags.Outcome)}")));
        Assert.AreEqual(("System.FormatException", ActivityStatusCode.Error), (spans.Named("broken").GetTagItem(SpanTags.ErrorType), spans.Named("broken").Status));
        Assert.AreEqual(ActivityStatusCode.Unset, spans.Named("stopped").Status);
        Assert.AreSame(outer, Activity.Current);
        Assert.AreEqual("succeeded failed cancelled", string.Join(' ', measured.GetMeasurementSnapshot().Select(one => one.Tags[SpanTags.Outcome])));
    }

    // A preview reads for real: every step that only reads runs; a step that changes something gives
    // its plan and is never run; the steps after it go on with what the plan gave; a step turned off
    // is passed over as in a run.
    [TestMethod]
    public async Task A_preview_runs_every_read_and_each_change_only_plans_with_the_steps_after_it_going_on()
    {
        FakeStep read = FakeStep.Passing("read");
        Writer write = new("write", false, "read");
        FakeStep after = FakeStep.Passing("after", "write");
        FakeStep off = FakeStep.Passing("off", "read");
        List<string> told = [];

        IReadOnlyList<StepReport> reports = await Runner().PreviewAsync(FakeStep.Book(read, write, after, off), report => told.Add($"{report.StepId}:{report.State}"), new HashSet<string>(["off"]), CancellationToken.None);

        Assert.AreEqual("Succeeded Succeeded Succeeded TurnedOff", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual((1, 0, 1, 1, 0), (read.Runs, write.Runs, write.Previews, after.Runs, off.Runs));
        Assert.IsTrue(reports[1].Outcome!.Planned);
        Assert.AreSame(reports[1].Outcome, after.Given!["write"]);
        Assert.AreSame(reports[0].Outcome, write.Given!["read"]);
        Assert.Contains("off:TurnedOff", told);
    }

    // A preview starts from nothing, whatever ran before: what a run kept is not taken as done.
    [TestMethod]
    public async Task A_preview_starts_from_nothing_and_runs_what_an_earlier_run_kept_again()
    {
        FakeStep read = FakeStep.Passing("read");
        Writer write = new("write", false, "read");
        Runbook book = FakeStep.Book(read, write);
        RunbookRunner runner = Runner();
        _ = await runner.RunAsync(book, [], _ => { }, CancellationToken.None);

        IReadOnlyList<StepReport> previewed = await runner.PreviewAsync(book, _ => { }, new HashSet<string>(), CancellationToken.None);

        Assert.AreEqual((2, 1, 1), (read.Runs, write.Runs, write.Previews));
        Assert.IsTrue(previewed[1].Outcome!.Planned);
    }

    // Run conditions are asked of what the preview gave: a plan that needs attention meets "has a
    // warning", and one that does not leaves the step after it not needed.
    [TestMethod]
    [DataRow(true, "Succeeded Succeeded", 1)]
    [DataRow(false, "Succeeded NotNeeded", 0)]
    public async Task A_previews_run_conditions_are_asked_of_what_the_preview_gave(bool warns, string states, int runs)
    {
        Writer write = new("write", warns);
        FakeStep after = FakeStep.Passing("after", "write");
        Runbook book = new("book", FakeStep.Outcome("b").Summary, FakeStep.Outcome("b").Summary, [write, after], new Dictionary<string, StepCondition> { ["after"] = new("write", StepTest.NeedsLook) });

        IReadOnlyList<StepReport> reports = await Runner().PreviewAsync(book, _ => { }, new HashSet<string>(), CancellationToken.None);

        Assert.AreEqual(states, string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual((runs, 0), (after.Runs, write.Runs));
    }

    // A record that changes something previews its record: told what became of every check, the one
    // that failed included, as a run's record is.
    [TestMethod]
    public async Task A_preview_of_a_record_is_told_what_became_of_every_check_and_never_records()
    {
        Writer record = new("record", false, "fixes", "broken") { Recording = true };
        Runbook book = FakeStep.Book(FakeStep.Passing("fixes"), FakeStep.Failing("broken", new FormatException("bad")), record);

        IReadOnlyList<StepReport> reports = await Runner().PreviewAsync(book, _ => { }, new HashSet<string>(), CancellationToken.None);

        Assert.AreEqual("Succeeded Failed Succeeded", string.Join(' ', reports.Select(report => report.State)));
        Assert.AreEqual("fixes:Succeeded broken:Failed", string.Join(' ', record.Told!.Select(report => $"{report.StepId}:{report.State}")));
        Assert.AreEqual((0, 1), (record.Runs, record.Previews));
    }

    // Each span of a preview says it was one, the run's own included, and a planned change ends
    // planned; a run's spans say nothing of it. The step's measurement is tagged the same way.
    [TestMethod]
    public async Task A_preview_is_a_trace_tagged_as_one_whose_planned_change_ends_planned()
    {
        using SpanRecorder spans = new(RunbookRunner.SourceName);
        using MetricCollector<double> measured = new(CoreMetrics.StepDuration);
        Runbook book = FakeStep.Book(FakeStep.Passing("read"), new Writer("write", false, "read"));

        _ = await Runner().PreviewAsync(book, _ => { }, new HashSet<string>(), CancellationToken.None);
        Activity[] previewed = [.. spans.Stopped];
        _ = await Runner().RunAsync(book, [], _ => { }, CancellationToken.None);

        Assert.HasCount(3, previewed);
        Assert.IsTrue(previewed.All(span => span.GetTagItem(SpanTags.Preview) is true));
        Assert.AreEqual(("succeeded", "planned"), (previewed.Single(span => span.DisplayName == "read").GetTagItem(SpanTags.Outcome), previewed.Single(span => span.DisplayName == "write").GetTagItem(SpanTags.Outcome)));
        Assert.IsTrue(spans.Stopped.Skip(3).All(span => span.GetTagItem(SpanTags.Preview) is null));
        Assert.IsTrue(spans.Stopped.SelectMany(span => span.TagObjects).All(tag => SpanTags.Allowed.Contains(tag.Key)));
        Assert.AreEqual(
            "succeeded:True planned:True succeeded:False succeeded:False",
            string.Join(' ', measured.GetMeasurementSnapshot().Select(one => $"{one.Tags[SpanTags.Outcome]}:{one.Tags.ContainsKey(SpanTags.Preview)}")));
    }

    private static RunbookRunner Runner() => new(new FakeTimeProvider());

    private static FakeStep Slow(string id, FakeTimeProvider clock, int seconds) => new(id, [], async (_, stop) =>
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds), clock, stop);
        return FakeStep.Outcome(id);
    });

    // A check that lists a row, or none.
    private static FakeStep Finding(string id, bool some) =>
        new(id, [], (_, _) => Task.FromResult(new StepOutcome(FakeStep.Outcome(id).Summary, [], new StepTable(["Id"], some ? [["1"]] : []))));

    // A step that records what it waits for, as a Jira step does, and remembers what it was told.
    private sealed class Recorder(string id, params string[] dependsOn)
        : RunbookStep(id, StepKind.Record, FakeStep.Outcome(id).Summary, FakeStep.Outcome(id).Summary, dependsOn)
    {
        public int Runs { get; private set; }

        public IReadOnlyList<StepReport>? Told { get; private set; }

        public override bool Records => true;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public override Task<StepOutcome> RecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken)
        {
            Runs++;
            Told = waited;
            return Task.FromResult(FakeStep.Outcome(Id));
        }
    }

    // A step that changes something, as PIM and Jira steps do: a run runs it, and a preview gets its
    // plan, which may need attention; it remembers which it was asked for and what it was given.
    private sealed class Writer(string id, bool warns, params string[] dependsOn)
        : RunbookStep(id, StepKind.Record, FakeStep.Outcome(id).Summary, FakeStep.Outcome(id).Summary, dependsOn)
    {
        public int Runs { get; private set; }

        public int Previews { get; private set; }

        public bool Recording { get; init; }

        public IReadOnlyDictionary<string, StepOutcome>? Given { get; private set; }

        public IReadOnlyList<StepReport>? Told { get; private set; }

        public override bool Changes => true;

        public override bool Records => Recording;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Runs++;
            return Task.FromResult(FakeStep.Outcome(Id));
        }

        public override Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
        {
            Previews++;
            Given = earlier;
            return Task.FromResult(FakeStep.Outcome(Id) with { NeedsAttention = warns, Planned = true });
        }

        public override Task<StepOutcome> PreviewRecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken)
        {
            Told = waited;
            return PreviewAsync(new Dictionary<string, StepOutcome>(), cancellationToken);
        }
    }
}
