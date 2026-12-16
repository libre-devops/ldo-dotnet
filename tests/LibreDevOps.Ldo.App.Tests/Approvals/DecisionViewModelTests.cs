using LibreDevOps.Ldo.App.Approvals;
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
    }

    [TestMethod]
    public async Task A_denial_decided_already_sends_nothing_and_says_so()
    {
        await page.RefreshCommand.ExecuteAsync(null);
        ApprovalRowViewModel row = page.Rows[0];
        DecisionViewModel first = new(row, PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Not this week" };
        await first.ReviewCommand.ExecuteAsync(null);
        await first.SendCommand.ExecuteAsync(null);

        DecisionViewModel again = new(row, PimDecision.Deny, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Not this week" };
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
        DecisionViewModel late = new(row, PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        DecisionViewModel early = new(row, PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
        await late.ReviewCommand.ExecuteAsync(null);
        await early.ReviewCommand.ExecuteAsync(null);
        await early.SendCommand.ExecuteAsync(null);

        await late.SendCommand.ExecuteAsync(null);
        DecisionViewModel stale = new(page.Rows[0], PimDecision.Approve, sessions.For(DemoTenant.Profile), clock, () => Task.CompletedTask) { Reason = "Fine" };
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
}
