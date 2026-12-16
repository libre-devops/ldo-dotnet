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
    public async Task Stopping_the_run_is_not_a_step_failing()
    {
        FakeStep stopped = FakeStep.Failing("stopped", new OperationCanceledException());

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => Runner().RunAsync(FakeStep.Book(stopped), [], _ => { }, CancellationToken.None));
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
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => Runner().RunAsync(FakeStep.Book(FakeStep.Failing("stopped", new OperationCanceledException())), [], _ => { }, CancellationToken.None));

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
