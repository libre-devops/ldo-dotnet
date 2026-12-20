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

    private static RunbookRunner Runner() => new(new FakeTimeProvider());

    private static FakeStep Slow(string id, FakeTimeProvider clock, int seconds) => new(id, [], async (_, stop) =>
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds), clock, stop);
        return FakeStep.Outcome(id);
    });
}
