using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Cases;

[TestClass]
public sealed class CasesStepTests : IDisposable
{
    // Made-up cases in the shape of Graph's beta case management, read at 09:30 on 16 December.
    private const string Cases = """
        {"value": [
          {"@odata.type": "#microsoft.graph.security.caseManagement.incidentCase", "id": "c-1", "displayName": "Spray", "status": "Triage",
           "severity": "high", "assignedTo": "", "incidentId": 4126, "incidentWebUrl": "https://security.microsoft.com/incidents/4126",
           "createdDateTime": "2026-12-16T07:20:00Z", "lastModifiedDateTime": "2026-12-16T07:30:00Z",
           "slaPolicies": [{"policyId": "p1", "policyDisplayName": "Contain", "status": "breached", "breachTargetDateTime": "2026-12-16T08:20:00Z"}]},
          {"@odata.type": "#microsoft.graph.security.caseManagement.incidentCase", "id": "c-2", "displayName": "Cradle", "status": "Triage",
           "severity": "high", "assignedTo": "", "incidentId": 4127, "incidentWebUrl": "https://security.microsoft.com/incidents/4127",
           "createdDateTime": "2026-12-16T09:00:00Z", "lastModifiedDateTime": "2026-12-16T09:10:00Z",
           "slaPolicies": [{"policyId": "p1", "policyDisplayName": "Contain", "status": "atRisk", "breachTargetDateTime": "2026-12-16T09:52:00Z"}]},
          {"@odata.type": "#microsoft.graph.security.caseManagement.incidentCase", "id": "c-3", "displayName": "Forwarding", "status": "Investigating",
           "severity": "medium", "assignedTo": "avery.quinn@contoso.example", "incidentId": 4124, "incidentWebUrl": "https://security.microsoft.com/incidents/4124",
           "createdDateTime": "2026-12-15T08:00:00Z", "lastModifiedDateTime": "2026-12-16T08:00:00Z",
           "slaPolicies": [{"policyId": "p2", "policyDisplayName": "Resolve", "status": "active", "breachTargetDateTime": "2026-12-19T09:30:00Z"}]},
          {"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "c-4", "displayName": "Phishing review", "status": "Open",
           "priority": "high", "assignedTo": "jordan.blake@contoso.example", "dueDateTime": "2026-12-17T06:30:00Z",
           "createdDateTime": "2026-12-14T08:00:00Z", "lastModifiedDateTime": "2026-12-16T09:00:00Z"},
          {"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "c-5", "displayName": "Quarterly review", "status": "Open",
           "priority": "low", "assignedTo": "", "dueDateTime": "2026-12-28T09:00:00Z",
           "createdDateTime": "2026-12-01T08:00:00Z", "lastModifiedDateTime": "2026-12-02T08:00:00Z",
           "slaPolicies": [{"policyId": "p3", "policyDisplayName": "Review", "status": "paused", "breachTargetDateTime": "2026-12-16T10:00:00Z"}]},
          {"@odata.type": "#microsoft.graph.security.caseManagement.incidentCase", "id": "c-6", "displayName": "Ransomware", "status": "Closed - Fixed",
           "severity": "high", "assignedTo": "", "incidentId": 4109, "dueDateTime": "2026-12-10T09:00:00Z",
           "createdDateTime": "2026-12-09T08:00:00Z", "lastModifiedDateTime": "2026-12-11T08:00:00Z"},
          {"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "c-7", "displayName": "Old lead", "status": " resolved",
           "priority": "low", "assignedTo": "", "createdDateTime": "2026-11-01T08:00:00Z"}
        ]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly CaseReader reader;

    public CasesStepTests() =>
        reader = new CaseReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void The_plan_says_which_cases_it_lists_and_it_is_a_check()
    {
        Assert.AreEqual(
            "cases: open, overdue or due within a day (due date or SLA)|open, with no owner|all open",
            string.Join('|', new[] { CaseFilter.Overdue, CaseFilter.Unassigned, CaseFilter.AllOpen }.Select(show => Step(show).Plan.Single()).Select((fact, at) => at == 0 ? $"{fact.Label}: {fact.Value}" : fact.Value)));
        Assert.AreEqual(StepKind.Query, Step(CaseFilter.Overdue).Kind);
        Assert.IsFalse(Step(CaseFilter.Overdue).Changes);
    }

    [TestMethod]
    public async Task Overdue_lists_open_cases_breached_at_risk_or_due_within_a_day_most_urgent_first()
    {
        network.Answer(HttpStatusCode.OK, Cases);

        StepOutcome outcome = await Step(CaseFilter.Overdue).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("case.step.many.sla", "3 open cases are overdue or due within a day.", true), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Case Status SLA Due Severity Owner Incident Updated", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "Spray|Triage|Breached 1 h 10 min ago||High||4126|2026-12-16T07:30:00Z;"
                + "Cradle|Triage|At risk: 22 min left||High||4127|2026-12-16T09:10:00Z;"
                + "Phishing review|Open||2026-12-17T06:30:00Z|High|jordan.blake@contoso.example||2026-12-16T09:00:00Z",
            string.Join(';', outcome.Table.Rows.Select(row => string.Join('|', row))));
        Assert.AreEqual(
            "https://security.microsoft.com/incidents/4126 https://security.microsoft.com/incidents/4127 -",
            string.Join(' ', outcome.Table.Links!.Select(link => link?.ToString() ?? "-")));
        Assert.AreEqual("Defender", outcome.Table.LinksTo!.ToString());
        Assert.IsEmpty(outcome.Facts);
    }

    [TestMethod]
    public async Task Unassigned_lists_open_cases_nobody_owns_and_leaves_closed_ones_out()
    {
        network.Answer(HttpStatusCode.OK, Cases);

        StepOutcome outcome = await Step(CaseFilter.Unassigned).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("case.step.many.unassigned", "3 open cases have no owner."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.AreEqual("Spray Cradle Quarterly review", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("Paused", outcome.Table.Rows[2][2]);
    }

    [TestMethod]
    public async Task All_open_lists_every_case_not_closed_or_resolved()
    {
        network.Answer(HttpStatusCode.OK, Cases);

        StepOutcome outcome = await Step(CaseFilter.AllOpen).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("5 open cases.", outcome.Summary.ToString());
        Assert.AreEqual("Spray|Cradle|Forwarding|Quarterly review|Phishing review", string.Join('|', outcome.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("On track: 3 d left", outcome.Table.Rows[2][2]);
    }

    [TestMethod]
    public async Task One_case_or_none_is_said_as_such_and_none_found_is_not_a_warning()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "c-1", "displayName": "One", "status": "New", "assignedTo": ""}]}""");
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.OK, """{"value": []}""");

        StepOutcome one = await Step(CaseFilter.Unassigned).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome none = await Step(CaseFilter.Unassigned).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome noneDue = await Step(CaseFilter.Overdue).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome noneOpen = await Step(CaseFilter.AllOpen).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("1 open case has no owner.", true), (one.Summary.ToString(), one.NeedsAttention));
        Assert.AreEqual((string.Empty, string.Empty), (one.Table!.Rows[0][6], one.Table.Rows[0][4]));
        Assert.AreEqual(("No open cases without an owner.", false), (none.Summary.ToString(), none.NeedsAttention));
        Assert.IsTrue(new StepCondition("cases", StepTest.FoundNone).MetBy(none));
        Assert.AreEqual("No open cases are overdue or due within a day.|No open cases.", $"{noneDue.Summary}|{noneOpen.Summary}");
    }

    [TestMethod]
    public void Open_and_due_follow_the_status_the_due_date_and_the_service_levels()
    {
        DateTimeOffset now = clock.GetUtcNow();

        Assert.IsTrue(CasesStep.IsOpen(Case("New", due: null)));
        Assert.IsFalse(CasesStep.IsOpen(Case("CLOSED", due: null)));
        Assert.IsFalse(CasesStep.IsOpen(Case(" Resolved - false positive", due: null)));
        Assert.IsTrue(CasesStep.IsDue(Case("New", now.AddHours(23)), now));
        Assert.IsFalse(CasesStep.IsDue(Case("New", now.AddHours(25)), now));
        Assert.IsTrue(CasesStep.IsDue(Case("New", null, new CaseSla("p", "Resolve", "active", now.AddHours(20))), now));
        Assert.IsFalse(CasesStep.IsDue(Case("New", null, new CaseSla("p", "Resolve", "paused", now.AddHours(1))), now));
        Assert.IsFalse(CasesStep.IsDue(Case("New", null, new CaseSla("p", "Resolve", "completedBreached", now.AddHours(-1))), now));
        Assert.IsTrue(CasesStep.IsDue(Case("New", null, new CaseSla("p", "Resolve", "atRisk", now.AddDays(3))), now));
    }

    [TestMethod]
    public async Task More_cases_than_it_lists_are_counted_and_the_most_urgent_kept()
    {
        string many = string.Join(", ", Enumerable.Range(1, CasesStep.MostRows + 2).Select(at => $$"""{"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "c-{{at}}", "displayName": "Case {{at}}", "status": "New", "assignedTo": ""}"""));
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{many}}]}""");

        StepOutcome outcome = await Step(CaseFilter.AllOpen).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.HasCount(CasesStep.MostRows, outcome.Table!.Rows);
        Assert.AreEqual($"showing: first {CasesStep.MostRows} of {CasesStep.MostRows + 2}, most urgent first", $"{outcome.Facts[0].Label}: {outcome.Facts[0].Value}");
        Assert.AreEqual($"{CasesStep.MostRows + 2} open cases.", outcome.Summary.ToString());
    }

    [TestMethod]
    public async Task A_refusal_fails_the_step_with_the_readers_error()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing scope."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(CaseFilter.Overdue).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("cases.hint.scope", error.Hint?.Code);
    }

    private CasesStep Step(CaseFilter show) =>
        new("cases", CoreTexts.Written.With(new TextValue("text", "Cases")), CoreTexts.Written.With(new TextValue("text", "Check cases.")), [], reader, clock, show);

    private static SecurityCase Case(string status, DateTimeOffset? due, params CaseSla[] slas) =>
        new("c-1", CaseKind.Generic, "Case", status, "low", string.Empty, string.Empty, string.Empty, string.Empty, null, null, string.Empty, string.Empty, due, null, string.Empty, null, string.Empty, slas, null, null, null);
}
