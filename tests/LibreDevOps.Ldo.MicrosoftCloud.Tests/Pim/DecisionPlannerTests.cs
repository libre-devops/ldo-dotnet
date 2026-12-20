using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class DecisionPlannerTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DecisionPlannerTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    [DataRow(PimArea.Entra, "PATCH graph.microsoft.com/beta/roleManagement/directory/roleAssignmentApprovals/93939393-0000-0000-0000-000000000001/steps/97979797-0000-0000-0000-000000000001")]
    [DataRow(PimArea.Groups, "PATCH graph.microsoft.com/beta/identityGovernance/privilegedAccess/group/assignmentApprovals/94949494-0000-0000-0000-000000000001/steps/97979797-0000-0000-0000-000000000002")]
    [DataRow(PimArea.Azure, "PATCH management.azure.com/providers/Microsoft.Authorization/roleAssignmentApprovals/96969696-0000-0000-0000-000000000001/stages/97979797-0000-0000-0000-000000000003?api-version=2021-01-01-preview")]
    public async Task A_request_waiting_on_you_is_planned_from_its_approval_and_approved_once(PimArea area, string sent)
    {
        PimRequest request = await WaitingAsync(area);

        Plan<DecisionChange> plan = await Session.PimDecisions.PlanAsync([request, request], PimDecision.Approve, "  Checked with the team lead  ", CancellationToken.None);
        int asked = network.Asked.Count;
        ChangeReport<DecisionChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), Session.PimDecisionSender, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual((1, PlannedState.WillChange, "Checked with the team lead"), (plan.Rows.Count, plan.Rows[0].State, plan.Rows[0].Reason));
        Assert.IsTrue(network.Asked.Take(asked).All(line => line.StartsWith("GET ", StringComparison.Ordinal)));
        Assert.AreEqual((ChangeResult.Changed, "Approve"), (report.Rows.Single().Outcome.Result, report.Rows.Single().Outcome.ServiceStatus));
        Assert.AreEqual(sent, network.Asked[^1]);
        Assert.AreEqual("Approve: Checked with the team lead", network.Approvals.Decisions.Single());
        Assert.AreEqual(2, network.Approvals.Waiting);
    }

    [TestMethod]
    public async Task A_request_decided_already_is_left_as_it_is_when_asked_the_same_and_left_alone_when_asked_otherwise()
    {
        PimRequest request = await WaitingAsync(PimArea.Entra);
        Plan<DecisionChange> first = await Session.PimDecisions.PlanAsync([request], PimDecision.Deny, "Not on the rota", CancellationToken.None);
        _ = await ChangeRunner.RunAsync(first.Confirm(clock), Session.PimDecisionSender, new Progress<ChangeProgress>(), CancellationToken.None);

        Plan<DecisionChange> same = await Session.PimDecisions.PlanAsync([request], PimDecision.Deny, "Not on the rota", CancellationToken.None);
        Plan<DecisionChange> other = await Session.PimDecisions.PlanAsync([request], PimDecision.Approve, "Changed my mind", CancellationToken.None);

        Assert.AreEqual(PlannedState.AsAskedAlready, same.Rows[0].State);
        Assert.AreEqual(PlanCheck.NothingToChange, same.Check(clock));
        Assert.AreEqual((PlannedState.LeftAlone, "You already reviewed this request (Deny)."), (other.Rows[0].State, other.Rows[0].Problem?.Text));
    }

    [TestMethod]
    public async Task Another_approver_deciding_first_fails_the_send_saying_so()
    {
        PimRequest request = await WaitingAsync(PimArea.Groups);
        Plan<DecisionChange> mine = await Session.PimDecisions.PlanAsync([request], PimDecision.Approve, "Fine", CancellationToken.None);
        Plan<DecisionChange> theirs = await Session.PimDecisions.PlanAsync([request], PimDecision.Approve, "Fine", CancellationToken.None);
        _ = await ChangeRunner.RunAsync(theirs.Confirm(clock), Session.PimDecisionSender, new Progress<ChangeProgress>(), CancellationToken.None);

        ChangeReport<DecisionChange> report = await ChangeRunner.RunAsync(mine.Confirm(clock), Session.PimDecisionSender, new Progress<ChangeProgress>(), CancellationToken.None);

        ChangeOutcome outcome = report.Rows.Single().Outcome;
        Assert.AreEqual((ChangeResult.Failed, 409, "pim.decision.conflict.hint"), (outcome.Result, outcome.Problem?.Status, outcome.Problem?.HintCode));
    }

    [TestMethod]
    public async Task A_step_not_assigned_to_you_or_an_approval_that_cannot_be_read_is_not_planned_to_send()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport fake = new();
        _ = fake.Answer(HttpStatusCode.OK, """{"id":"x","steps":[{"id":"97979797-0000-0000-0000-000000000009","assignedToMe":false,"status":"InProgress","reviewResult":"NotReviewed"},{"id":"not-a-guid","assignedToMe":true,"status":"InProgress"}]}""")
            .Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        using ProfileSessions others = new(new EngineParts { Clock = clock, Transport = fake, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });
        DecisionPlanner planner = others.For(contoso).PimDecisions;
        PimRequest entra = await WaitingAsync(PimArea.Entra);

        Plan<DecisionChange> notMine = await planner.PlanAsync([entra], PimDecision.Approve, "Fine", CancellationToken.None);
        Plan<DecisionChange> refused = await planner.PlanAsync([entra], PimDecision.Approve, "Fine", CancellationToken.None);
        Plan<DecisionChange> noId = await planner.PlanAsync([entra with { Id = "not-a-guid" }], PimDecision.Approve, "Fine", CancellationToken.None);

        Assert.AreEqual((PlannedState.LeftAlone, "This request isn't pending your approval."), (notMine.Rows[0].State, notMine.Rows[0].Problem?.Text));
        Assert.AreEqual((PlannedState.CannotPlan, 403, "pim.hint.scopes.entra"), (refused.Rows[0].State, refused.Rows[0].Problem?.Status, refused.Rows[0].Problem?.HintCode));
        Assert.AreEqual((PlannedState.CannotPlan, "Couldn't find an approval for this request."), (noId.Rows[0].State, noId.Rows[0].Problem?.Text));
        Assert.AreEqual(PlanCheck.HasProblems, refused.Check(clock));
        Assert.AreEqual(2, fake.Sent.Count);
    }

    [TestMethod]
    [DataRow("96969696-0000-0000-0000-000000000001", "96969696-0000-0000-0000-000000000001")]
    [DataRow("/providers/Microsoft.Authorization/roleAssignmentApprovals/96969696-0000-0000-0000-00000000000A", "96969696-0000-0000-0000-00000000000a")]
    [DataRow("/providers/Microsoft.Authorization/roleAssignmentApprovals/../../x", null)]
    [DataRow("", null)]
    public void Azures_approval_id_is_a_guid_or_a_resource_id_ending_in_one(string written, string? expected)
    {
        using JsonDocument raw = JsonDocument.Parse($$$"""{"properties":{"approvalId":"{{{written}}}"}}""");

        Assert.AreEqual(expected, ApprovalSteps.AzureApprovalId(raw.RootElement));
    }

    [TestMethod]
    [DataRow(null, "Reason is required. PIM records it with your decision.")]
    [DataRow("   ", "Reason is required. PIM records it with your decision.")]
    [DataRow("fine", null)]
    public void A_reason_must_be_given(string? reason, string? problem) =>
        Assert.AreEqual(problem, DecisionPlanner.ReasonProblem(reason)?.ToString());

    [TestMethod]
    public async Task A_reason_too_long_is_refused_and_planning_without_checking_it_throws()
    {
        Assert.AreEqual("Reason must be 500 characters or fewer.", DecisionPlanner.ReasonProblem(new string('x', 501))?.ToString());

        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => Session.PimDecisions.PlanAsync([], PimDecision.Deny, " ", CancellationToken.None));
    }

    // The sessions own it: it goes when they do.
    private ProfileSession Session => sessions.For(DemoTenant.Profile);

    private async Task<PimRequest> WaitingAsync(PimArea area) =>
        (await Session.Pim.ReadApprovalsAsync(area, CancellationToken.None)).Requests.Single();
}
