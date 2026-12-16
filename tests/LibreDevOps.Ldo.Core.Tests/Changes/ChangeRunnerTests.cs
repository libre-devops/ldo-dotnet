using System.Diagnostics;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Tracing;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Changes;

[TestClass]
public sealed class ChangeRunnerTests
{
    private static readonly TextEntry Refused = new("test.change.refused", "The service refused it.");
    private readonly FakeTimeProvider clock = new();

    [TestMethod]
    public async Task Each_change_is_sent_once_in_order_with_its_own_permit_and_the_rest_is_left_alone()
    {
        Sender sender = new();
        List<string> news = [];

        ChangeReport<Row> report = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Same("b"), Row.Will("c")), sender, Progress(news), CancellationToken.None);

        Assert.AreEqual("a:1 c:2", string.Join(' ', sender.Sent));
        Assert.AreEqual("a:Changed c:Changed", Results(report));
        Assert.AreEqual("b", string.Join(' ', report.LeftAlone.Select(row => row.Key)));
        Assert.AreEqual(ReportState.Done, report.State);
        Assert.AreEqual("1/2 a Sending, 1/2 a Finished, 2/2 c Sending, 2/2 c Finished", string.Join(", ", news));
    }

    [TestMethod]
    public async Task After_a_change_fails_the_rest_are_not_attempted_and_the_run_has_failed()
    {
        Sender sender = new() { Failing = "b" };

        ChangeReport<Row> report = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Will("b"), Row.Will("c")), sender, Progress([]), CancellationToken.None);

        Assert.AreEqual("a:1 b:2", string.Join(' ', sender.Sent));
        Assert.AreEqual("a:Changed b:Failed c:NotAttempted", Results(report));
        Assert.AreEqual("test.change.refused", report.Rows[1].Outcome.Problem?.Code);
        Assert.AreEqual(ReportState.Failed, report.State);
    }

    [TestMethod]
    public async Task Anything_a_sender_throws_is_that_rows_failure()
    {
        Sender sender = new() { Throwing = "a" };

        ChangeReport<Row> report = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Will("b")), sender, Progress([]), CancellationToken.None);

        Assert.AreEqual("a:Failed b:NotAttempted", Results(report));
        Assert.AreEqual("problem.unexpected", report.Rows[0].Outcome.Problem?.Code);
    }

    [TestMethod]
    public async Task A_change_that_was_taken_with_an_answer_that_cannot_be_read_does_not_stop_the_rest()
    {
        Sender sender = new() { Unread = "a" };

        ChangeReport<Row> report = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Will("b")), sender, Progress([]), CancellationToken.None);

        Assert.AreEqual("a:AcceptedAnswerUnread b:Changed", Results(report));
        Assert.AreEqual(ReportState.NeedsAttention, report.State);
    }

    [TestMethod]
    public async Task Stopping_lets_the_change_being_sent_finish_and_sends_no_more()
    {
        using CancellationTokenSource stop = new();
        Sender sender = new() { OnSend = _ => stop.Cancel() };

        ChangeReport<Row> report = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Will("b")), sender, Progress([]), stop.Token);

        Assert.AreEqual("a:Changed b:Stopped", Results(report));
        Assert.AreEqual(ReportState.NeedsAttention, report.State);
    }

    [TestMethod]
    public async Task A_change_that_waits_for_approval_or_a_row_left_alone_with_a_problem_needs_attention()
    {
        Sender waiting = new() { Waiting = "a" };
        ChangeReport<Row> waits = await ChangeRunner.RunAsync(Confirm(Row.Will("a")), waiting, Progress([]), CancellationToken.None);
        ChangeReport<Row> alone = await ChangeRunner.RunAsync(Confirm(Row.Will("a"), Row.Alone("b")), new Sender(), Progress([]), CancellationToken.None);

        Assert.AreEqual(ReportState.NeedsAttention, waits.State);
        Assert.AreEqual("PendingApproval", waits.Rows[0].Outcome.ServiceStatus);
        Assert.AreEqual(ReportState.NeedsAttention, alone.State);
    }

    [TestMethod]
    public async Task A_row_the_person_left_out_is_their_choice_and_needs_no_attention()
    {
        Plan<Row> plan = new Plan<Row>([Row.Will("a"), Row.Unread("b"), Row.Will("c")], clock.GetUtcNow(), default).LeaveOut("b").LeaveOut("c");

        ChangeReport<Row> report = await ChangeRunner.RunAsync(plan.Confirm(clock), new Sender(), Progress([]), CancellationToken.None);

        Assert.AreEqual(ReportState.Done, report.State);
        Assert.AreEqual("b c", string.Join(' ', report.LeftAlone.Select(row => row.Key)));
    }

    [TestMethod]
    public async Task A_confirmed_plan_is_carried_out_once()
    {
        ConfirmedPlan<Row> plan = Confirm(Row.Will("a"));
        Sender sender = new();
        await ChangeRunner.RunAsync(plan, sender, Progress([]), CancellationToken.None);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => ChangeRunner.RunAsync(plan, sender, Progress([]), CancellationToken.None));
        Assert.HasCount(1, sender.Sent);
    }

    private static string Results(ChangeReport<Row> report) => string.Join(' ', report.Rows.Select(row => $"{row.Change.Key}:{row.Outcome.Result}"));

    private static Progress<ChangeProgress> Progress(List<string> news) => new SameThreadProgress(news);

    [TestMethod]
    public async Task A_run_is_a_trace_of_its_own_linked_to_where_it_was_planned_with_a_span_for_each_change_sent()
    {
        using SpanRecorder spans = new(ChangeRunner.SourceName);
        using MetricCollector<long> counted = new(CoreMetrics.ChangesSent);
        ActivityContext planned = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        ConfirmedPlan<Row> plan = new Plan<Row>([Row.Will("a"), Row.Will("b"), Row.Will("c")], clock.GetUtcNow(), planned).Confirm(clock);

        _ = await ChangeRunner.RunAsync(plan, new Sender { Throwing = "b" }, Progress([]), CancellationToken.None);

        Activity run = spans.Named("send changes");
        Assert.AreEqual((planned, null), (run.Links.Single().Context, run.ParentId));
        Assert.AreEqual("failed", run.GetTagItem(SpanTags.Outcome));
        Activity[] sent = [.. spans.Stopped.Where(span => span.DisplayName == "send change")];
        Assert.AreEqual("changed failed", string.Join(' ', sent.Select(span => span.GetTagItem(SpanTags.Outcome))));
        Assert.IsTrue(sent.All(span => span.ParentSpanId == run.SpanId));
        Assert.AreEqual("LibreDevOps.Ldo.Core.Changes.ChangeRunner.SendAsync", SpanTags.ReadCode(sent[0]).Function);
        Assert.IsTrue(spans.Stopped.SelectMany(span => span.TagObjects).All(tag => SpanTags.Allowed.Contains(tag.Key)));
        Assert.AreEqual("changed failed", string.Join(' ', counted.GetMeasurementSnapshot().Select(one => one.Tags[SpanTags.Outcome])));
    }

    [TestMethod]
    [DataRow("waiting", "waiting_for_approval needs_attention", DisplayName = "waiting for approval")]
    [DataRow("unread", "accepted_answer_unread needs_attention", DisplayName = "accepted, answer unread")]
    [DataRow("none", "changed done", DisplayName = "changed")]
    public async Task Each_ending_is_a_fixed_word(string how, string words)
    {
        using SpanRecorder spans = new(ChangeRunner.SourceName);
        Sender sender = how switch
        {
            "waiting" => new Sender { Waiting = "a" },
            "unread" => new Sender { Unread = "a" },
            _ => new Sender(),
        };

        _ = await ChangeRunner.RunAsync(Confirm(Row.Will("a")), sender, Progress([]), CancellationToken.None);

        Assert.AreEqual(words, $"{spans.Named("send change").GetTagItem(SpanTags.Outcome)} {spans.Named("send changes").GetTagItem(SpanTags.Outcome)}");
        Assert.AreEqual(ActivityStatusCode.Unset, spans.Named("send change").Status);
    }

    private ConfirmedPlan<Row> Confirm(params Row[] rows) => new Plan<Row>(rows, clock.GetUtcNow(), default).Confirm(clock);

    // Progress<T> posts to the pool; a test wants the news in order, as it happens.
    private sealed class SameThreadProgress(List<string> news) : Progress<ChangeProgress>
    {
        protected override void OnReport(ChangeProgress value) => news.Add($"{value.Position}/{value.Count} {value.Key} {value.Step}");
    }

    private sealed class Sender : IChangeSender<Row>
    {
        public List<string> Sent { get; } = [];

        public string? Failing { get; init; }

        public string? Throwing { get; init; }

        public string? Unread { get; init; }

        public string? Waiting { get; init; }

        public Action<string>? OnSend { get; init; }

        public Task<ChangeOutcome> SendOneAsync(Row change, WritePermit permit)
        {
            permit.Use();
            Sent.Add($"{change.Key}:{permit.Position}");
            OnSend?.Invoke(change.Key);
            if (change.Key == Throwing)
            {
                throw new FormatException("bad");
            }

            if (change.Key == Unread)
            {
                return Task.FromException<ChangeOutcome>(new AcceptedUnreadException(Refused.With()) { Api = "Graph", Status = 200 });
            }

            return Task.FromResult(change.Key == Failing
                ? new ChangeOutcome(ChangeResult.Failed, null, Problem.Of(Refused.With(), null, ProblemKind.Refused))
                : new ChangeOutcome(change.Key == Waiting ? ChangeResult.WaitingForApproval : ChangeResult.Changed, change.Key == Waiting ? "PendingApproval" : "Provisioned", null));
        }
    }
}
