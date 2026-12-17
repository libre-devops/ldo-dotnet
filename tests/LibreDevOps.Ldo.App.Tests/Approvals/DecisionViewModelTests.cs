using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Approvals;

[TestClass]
public sealed class DecisionViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly ApprovalsPageViewModel page;

    public DecisionViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        page = new ApprovalsPageViewModel(sessions.For(DemoTenant.Profile), clock);
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_reason_is_asked_for_then_the_plan_is_shown_then_the_decision_is_sent_once_and_the_page_read_again()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        page.ApproveCommand.Execute(page.Rows[1]);
        DecisionViewModel decision = page.Decision!;
        Assert.AreEqual(("Approve Sam Okafor's request", "Approve", DecisionStage.Asking), (decision.Title, decision.SendText, decision.Stage));

        await decision.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual(("Give a reason: PIM records it with your decision.", DecisionStage.Asking), (decision.ReasonProblem, decision.Stage));

        decision.Reason = "On the rota for the agent update";
        await decision.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((DecisionStage.Planned, true, false), (decision.Stage, decision.CanSend, decision.HasReasonProblem));
        Assert.AreEqual("Your step of the approval waits on you: this approves Sam Okafor's request.", decision.Said);
        Assert.IsEmpty(network.Approvals.Decisions);

        await decision.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((DecisionStage.Sent, PageMark.Good, "Approved Sam Okafor's request."), (decision.Stage, decision.Tone, decision.Said));
        Assert.AreEqual("Approve: On the rota for the agent update", network.Approvals.Decisions.Single());
        Assert.AreEqual(("2 requests wait on you.", 2), (page.CountText, page.Rows.Count));
        Assert.IsFalse(decision.SendCommand.CanExecute(null));
        page.CloseDecisionCommand.Execute(null);
        Assert.IsFalse(page.HasDecision);
        SpokenLines.AssertEachSaysWhatItIs(decision);
    }

    [TestMethod]
    public async Task A_denial_decided_already_sends_nothing_and_says_so()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        ApprovalRowViewModel row = page.Rows[0];
        DecisionViewModel first = new([row], PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Not this week" };
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);

        DecisionViewModel again = new([row], PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Not this week" };
        await again.ReviewCommand.ExecuteAsync(null);

        Assert.AreEqual(("Deny Jordan Blake's request", "Denied Jordan Blake's request."), (first.Title, first.Said));
        Assert.AreEqual((PageMark.Attention, false, "You decided it already, as asked: nothing is sent."), (again.Tone, again.CanSend, again.Said));
        Assert.HasCount(1, network.Approvals.Decisions);
    }

    [TestMethod]
    public async Task Another_approver_first_shows_the_refusal_and_a_stale_plan_is_read_again_rather_than_sent()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        ApprovalRowViewModel row = page.Rows[2];
        DecisionViewModel late = new([row], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        DecisionViewModel early = new([row], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        await late.ReviewCommand.ExecuteAsync(null);
        await early.ReviewCommand.ExecuteAsync(null);
        await early.SendCommand.ExecuteAsync(null);

        await late.SendCommand.ExecuteAsync(null);
        DecisionViewModel stale = new([page.Rows[0]], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        await stale.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));
        await stale.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Problem, "Another approver decided it first. Refresh to see where it stands."), (late.Tone, late.SaidHint));
        Assert.AreEqual((DecisionStage.Asking, false), (stale.Stage, stale.CanSend));
        Assert.StartsWith("This plan is more than", stale.Said);
        Assert.HasCount(1, network.Approvals.Decisions);
    }

    [TestMethod]
    public async Task Going_back_lets_the_reason_be_changed_and_one_decision_at_a_time_is_opened()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);
        page.DenyCommand.Execute(null);
        DecisionViewModel decision = page.Decision!;
        page.ApproveCommand.Execute(page.Rows[1]);
        decision.Reason = "Not now";
        await decision.ReviewCommand.ExecuteAsync(null);

        decision.BackCommand.Execute(null);

        Assert.AreSame(decision, page.Decision);
        Assert.AreEqual((PimDecision.Deny, "Jordan Blake"), (decision.Decision, decision.Row.Who));
        Assert.AreEqual((DecisionStage.Asking, string.Empty, false), (decision.Stage, decision.Said, decision.IsApproval));
        Assert.IsTrue(decision.IsAsking && !decision.IsPlanned && !decision.IsBusy && !decision.IsSent);
    }

    [TestMethod]
    public async Task Several_ticked_are_planned_under_one_reason_one_can_be_left_out_and_the_rest_are_sent_once_each()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        page.TickAllCommand.Execute(null);
        page.ApproveTickedCommand.Execute(null);
        DecisionViewModel decision = page.Decision!;
        Assert.AreEqual(("Approve 3 requests", "Approve 3", true), (decision.Title, decision.SendText, decision.IsMany));
        Assert.AreEqual("Jordan Blake Sam Okafor Priya Natarajan", string.Join(' ', decision.Lines.Select(line => line.Row.Who)));

        decision.Reason = "Agent update window";
        await decision.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual(("This approves 3 requests, one at a time, each sent once.", true), (decision.Said, decision.CanSend));
        Assert.IsTrue(decision.Lines.All(line => line is { What: "Your step waits on you: this approves it", Tone: LineTone.Change, CanLeaveOut: true }));

        decision.LeaveOutCommand.Execute(decision.Lines[1]);
        Assert.AreEqual(("This approves 2 requests, one at a time, each sent once.", "Left out: not sent this time", "Approve 2"), (decision.Said, decision.Lines[1].What, decision.SendText));
        decision.PutBackCommand.Execute(decision.Lines[1]);
        Assert.AreEqual(LineTone.Change, decision.Lines[1].Tone);
        decision.LeaveOutCommand.Execute(decision.Lines[1]);
        await decision.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Good, "Approved 2 requests."), (decision.Tone, decision.Said));
        Assert.AreEqual("Approved|Left out: not sent this time|Approved", string.Join('|', decision.Lines.Select(line => line.What)));
        Assert.AreEqual("Approve: Agent update window|Approve: Agent update window", string.Join('|', network.Approvals.Decisions));
        Assert.AreEqual(("Sam Okafor", true, 1), (page.Rows.Single().Who, page.Rows[0].IsTicked, page.TickedCount));
    }

    [TestMethod]
    public async Task When_PIM_refuses_one_of_several_the_rest_are_not_sent_and_each_says_what_became_of_it()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        DecisionViewModel many = new([.. page.Rows], PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Out of hours" };
        DecisionViewModel first = new([page.Rows[1]], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        await many.ReviewCommand.ExecuteAsync(null);
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);

        await many.SendCommand.ExecuteAsync(null);

        Assert.AreEqual((PageMark.Problem, "1 of 3 sent before PIM refused one; the rest were not sent."), (many.Tone, many.Said));
        Assert.AreEqual(
            "Denied|Done|Not sent: one before it was refused|Quiet",
            string.Join('|', new[] { many.Lines[0], many.Lines[2] }.SelectMany(line => new[] { line.What, line.Tone.ToString() })));
        Assert.AreEqual((LineTone.Problem, "Another approver decided it first. Refresh to see where it stands."), (many.Lines[1].Tone, many.Lines[1].Hint));
        Assert.IsFalse(many.Lines.Any(line => line.CanLeaveOut));
    }

    [TestMethod]
    public async Task A_withdrawn_request_blocks_the_plan_until_it_is_left_out_and_one_decided_already_is_left_alone()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        DecisionViewModel first = new([page.Rows[0]], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);
        network.Approvals.Withdraw(DemoApprovals.GroupAsker);
        DecisionViewModel many = new([.. page.Rows], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };

        await many.ReviewCommand.ExecuteAsync(null);
        Assert.AreEqual((PageMark.Problem, false), (many.Tone, many.CanSend));
        Assert.AreEqual("A request's approval could not be read, so nothing is sent yet.", many.Said);
        Assert.AreEqual(("You decided it already, as asked: nothing is sent.", false), (many.Lines[0].What, many.Lines[0].CanLeaveOut));
        Assert.AreEqual((LineTone.Problem, true), (many.Lines[2].Tone, many.Lines[2].CanLeaveOut));
        Assert.IsFalse(many.LeaveOutCommand.CanExecute(many.Lines[0]));

        many.LeaveOutCommand.Execute(many.Lines[2]);
        Assert.AreEqual(("This approves 1 request, sent once.", true), (many.Said, many.CanSend));
        many.LeaveOutCommand.Execute(many.Lines[1]);
        Assert.AreEqual((PageMark.Attention, "None of these waits on you now: nothing is sent.", false), (many.Tone, many.Said, many.CanSend));

        Assert.AreEqual("Approve 3", many.SendText);
        many.BackCommand.Execute(null);
        Assert.IsTrue(many.Lines.All(line => line is { What: "", Key: "", IsLeftOut: false, CanLeaveOut: false }));
        Assert.HasCount(1, network.Approvals.Decisions);
    }

    [TestMethod]
    public async Task A_plan_on_several_gone_stale_goes_back_to_the_reason_when_it_is_changed()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        DecisionViewModel many = new([page.Rows[0], page.Rows[1]], PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Not today" };
        await many.ReviewCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(6));

        many.LeaveOutCommand.Execute(many.Lines[0]);

        Assert.AreEqual((DecisionStage.Asking, false), (many.Stage, many.CanSend));
        Assert.StartsWith("This plan is more than", many.Said);
        Assert.AreEqual(("Deny 2 requests", "Deny 2"), (many.Title, many.SendText));
        Assert.ThrowsExactly<ArgumentException>(() => new DecisionViewModel([], PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask));
    }
}
