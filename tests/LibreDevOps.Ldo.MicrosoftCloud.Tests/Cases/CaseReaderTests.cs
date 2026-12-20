using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Cases;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Cases;

[TestClass]
public sealed class CaseReaderTests : IDisposable
{
    // The shape of Microsoft Learn's examples for Graph's beta case management, with made-up values.
    private const string Incident = """
        {"@odata.type": "#microsoft.graph.security.caseManagement.incidentCase", "id": "c-1", "displayName": "Spray", "status": "Triage",
         "severity": "high", "assignedTo": "", "summary": "Failed sign-ins.", "incidentId": 4126, "incidentWebUrl": "https://security.microsoft.com/incidents/4126",
         "classification": "unknown", "determination": "unknown", "createdDateTime": "2026-12-16T07:20:00Z", "createdBy": "Microsoft Defender XDR",
         "lastModifiedDateTime": "2026-12-16T07:30:00Z", "lastModifiedBy": "Microsoft Defender XDR",
         "slaPolicies": [{"policyId": "p2", "policyDisplayName": "Resolve", "status": "active", "breachTargetDateTime": "2026-12-17T07:20:00Z"},
                         {"policyId": "p1", "policyDisplayName": "Contain", "status": "breached", "breachTargetDateTime": "2026-12-16T08:20:00Z"}],
         "alertCounts": {"total": 3, "active": 2}, "impactedAssets": {"total": 5, "users": 5}}
        """;

    private const string Generic = """
        {"@odata.type": "#microsoft.graph.security.caseManagement.genericCase", "id": "987757fb-6ef4-1061-17e7-9de0d088e1dd", "createdDateTime": "2026-05-20T11:12:28Z",
         "createdBy": "user@contoso.com", "lastModifiedDateTime": "2026-12-16T09:00:00Z", "lastModifiedBy": "user@contoso.com", "displayName": "Case MS-001",
         "status": "Open", "description": "Investigation for a confirmed phishing campaign", "assignedTo": "user@contoso.com", "priority": "high",
         "incidentWebUrl": "http://example.com/not-https"}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly CaseReader reader;

    public CaseReaderTests() => reader = Reader("public");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_reads_every_page_of_cases_a_hundred_at_a_time_the_latest_changed_first()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Incident}}, 7], "@odata.nextLink": "https://graph.microsoft.com/beta/security/caseManagement/cases?$skiptoken=next"}""");
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Generic}}, {"@odata.type": "#microsoft.graph.security.caseManagement.somethingNew", "id": "x"}]}""");

        IReadOnlyList<SecurityCase> cases = await reader.ListAsync(CancellationToken.None);

        Assert.AreEqual(("/beta/security/caseManagement/cases", "?%24top=100"), (network.Sent[0].Url.AbsolutePath, network.Sent[0].Url.Query));
        Assert.AreEqual("?$skiptoken=next", network.Sent[1].Url.Query);
        Assert.AreEqual("Case MS-001|Spray|", string.Join('|', cases.Select(item => item.DisplayName)));
        Assert.AreEqual("Generic Incident Other", string.Join(' ', cases.Select(item => item.Kind)));
    }

    [TestMethod]
    public async Task An_incidents_case_carries_its_incident_counts_and_service_levels_worst_first()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Incident}}, {{Generic}}]}""");

        IReadOnlyList<SecurityCase> cases = await reader.ListAsync(CancellationToken.None);
        SecurityCase spray = cases.Single(item => item.Kind == CaseKind.Incident);
        SecurityCase phishing = cases.Single(item => item.Kind == CaseKind.Generic);

        Assert.AreEqual((4126L, "high", 3, 2, 5), (spray.IncidentId, spray.Severity, spray.AlertsTotal, spray.AlertsActive, spray.AssetsTotal));
        Assert.AreEqual("https://security.microsoft.com/incidents/4126", spray.IncidentUrl?.AbsoluteUri);
        Assert.AreEqual("Contain breached|Resolve active", string.Join('|', spray.Slas.Select(sla => $"{sla.Name} {sla.Status}")));
        Assert.IsTrue(spray.WorstSla!.IsBreached);
        Assert.AreEqual(("high", string.Empty, null, null, null), (phishing.Priority, phishing.Severity, phishing.IncidentId, phishing.AlertsTotal, phishing.WorstSla));
        Assert.IsNull(phishing.IncidentUrl, "Only an HTTPS address is kept, since it may be opened in a browser.");
    }

    // An address Graph gives is opened in a browser, so only one on the Defender portal's own host is offered.
    [TestMethod]
    [DataRow("https://evil.example/incidents/4126", DisplayName = "another host")]
    [DataRow("https://security.microsoft.com.evil.example/incidents/4126", DisplayName = "a host that starts the same")]
    public async Task An_incident_address_off_the_defender_portal_is_never_offered(string address)
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Incident.Replace("https://security.microsoft.com/incidents/4126", address, StringComparison.Ordinal)}}]}""");

        IReadOnlyList<SecurityCase> cases = await reader.ListAsync(CancellationToken.None);

        Assert.IsNull(cases.Single().IncidentUrl);
    }

    [TestMethod]
    public async Task A_cases_tasks_come_still_to_do_first_by_when_due_and_its_activity_newest_first()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "t1", "displayName": "Done", "status": "completed", "dueDateTime": "2026-12-16T08:00:00Z"},
              {"id": "t2", "displayName": "Later", "status": "new", "dueDateTime": "2026-12-18T08:00:00Z", "category": "investigate", "priority": "high"},
              {"id": "t3", "displayName": "Soon", "status": "inProgress", "dueDateTime": "2026-12-16T10:00:00Z"},
              {"id": "t4", "displayName": "Whenever", "status": "notSet"}]}
            """);
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"@odata.type": "#microsoft.graph.security.caseManagement.auditLog", "id": "a1", "action": "create", "createdBy": "x", "createdDateTime": "2026-12-16T07:00:00Z"},
              {"@odata.type": "#microsoft.graph.security.caseManagement.comment", "id": "a2", "message": "On it.", "createdBy": "y", "createdDateTime": "2026-12-16T09:00:00Z"}]}
            """);

        IReadOnlyList<CaseTask> tasks = await reader.TasksAsync("c-1", CancellationToken.None);
        IReadOnlyList<CaseActivity> activity = await reader.ActivityAsync("c-1", CancellationToken.None);

        Assert.AreEqual("/beta/security/caseManagement/cases/c-1/tasks /beta/security/caseManagement/cases/c-1/activities", string.Join(' ', network.Sent.Select(sent => sent.Url.AbsolutePath)));
        Assert.AreEqual("Soon Later Whenever Done", string.Join(' ', tasks.Select(task => task.Title)));
        Assert.AreEqual(("investigate", "high"), (tasks[1].Category, tasks[1].Priority));
        Assert.AreEqual("Comment:On it. AuditLog:create", string.Join(' ', activity.Select(each => $"{each.Kind}:{(each.Kind == CaseActivityKind.Comment ? each.Message : each.Action)}")));
    }

    [TestMethod]
    [DataRow("../incidents", DisplayName = "a path")]
    [DataRow("c-1?$top=1", DisplayName = "a query")]
    [DataRow("", DisplayName = "nothing")]
    [DataRow("c-1\n", DisplayName = "a trailing line break")]
    public async Task An_id_that_could_change_the_path_is_refused_before_anything_is_sent(string id)
    {
        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => reader.TasksAsync(id, CancellationToken.None));

        Assert.AreEqual("case.id.bad", error.What.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_refusal_says_which_permission_and_roles_cases_need()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ListAsync(CancellationToken.None));

        Assert.AreEqual(("cases.hint.scope", 403), (error.Hint?.Code, error.Status));
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        CaseReader browser = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public", SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.ListAsync(CancellationToken.None));

        Assert.AreEqual(("cases.hint.scope.app", 403), (error.Hint?.Code, error.Status));
        Assert.DoesNotContain("Azure CLI", error.Hint!.ToString());
    }

    [TestMethod]
    public async Task Another_failure_is_left_as_graph_gave_it()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "No."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ActivityAsync("c-1", CancellationToken.None));

        Assert.AreNotEqual("cases.hint.scope", error.Hint?.Code);
    }

    [TestMethod]
    [DataRow("usgov")]
    [DataRow("china")]
    public async Task A_cloud_without_case_management_is_told_so_before_anything_is_sent(string cloud)
    {
        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => Reader(cloud).ListAsync(CancellationToken.None));

        Assert.AreEqual(("cases.no.cloud", "cases.no.cloud.hint"), (error.What.Code, error.Hint?.Code));
        Assert.IsEmpty(network.Sent);
    }

    private CaseReader Reader(string cloud) =>
        new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud);
}
