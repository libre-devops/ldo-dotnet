using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentReaderTests : IDisposable
{
    private static readonly DateTimeOffset Since = new(2026, 12, 9, 9, 30, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly IncidentReader reader;

    public IncidentReaderTests() =>
        reader = new IncidentReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_asks_graph_for_the_window_with_alerts_and_reads_each_incident_most_severe_first()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "7", "displayName": "Low one", "severity": "low", "status": "active", "createdDateTime": "2026-12-16T09:00:00Z", "alerts": []},
              {"id": "8", "displayName": "Older high", "severity": "high", "status": "active", "createdDateTime": "2026-12-15T09:00:00Z", "alerts": []},
              {"id": "9", "displayName": "Newer high", "severity": "High", "status": "inProgress", "createdDateTime": "2026-12-16T08:00:00Z",
               "lastUpdateDateTime": "2026-12-16T09:10:00Z", "assignedTo": "avery.quinn@contoso.example", "classification": "truePositive", "determination": "malware",
               "incidentWebUrl": "https://security.microsoft.com/incidents/9", "customTags": ["BEC"], "systemTags": ["Defender Experts"],
               "comments": [{"comment": "Looking."}, {"comment": ""}], "resolvingComment": "",
               "alerts": [
                 {"id": "a1", "title": "Cradle", "severity": "high", "status": "new", "serviceSource": "microsoftDefenderForEndpoint", "detectionSource": "antivirus",
                  "createdDateTime": "2026-12-16T08:00:00Z",
                  "evidence": [{"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "lt-con-0142.contoso.example"},
                               {"@odata.type": "#microsoft.graph.security.deviceEvidence", "hostName": "LT-CON-0142.contoso.example"},
                               {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"accountName": "morgan.lee"}},
                               {"@odata.type": "#microsoft.graph.security.ipEvidence", "ipAddress": "203.0.113.7"}]},
                 {"id": "a2", "title": "Spray", "serviceSource": "microsoftSentinel", "evidence": [{"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"userPrincipalName": "riley.chen@contoso.example"}}]}]}]}
            """);

        IReadOnlyList<Incident> incidents = await reader.ListAsync(new IncidentQuery(Since, OpenOnly: true, ["high", "medium"]), CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual("GET", sent.Method);
        Assert.AreEqual("/v1.0/security/incidents", sent.Url.AbsolutePath);
        Assert.AreEqual(
            "?$expand=alerts&$top=50&$filter=createdDateTime ge 2026-12-09T09:30:00Z and (status eq 'active' or status eq 'inProgress' or status eq 'awaitingAction') and (severity eq 'high' or severity eq 'medium')",
            Uri.UnescapeDataString(sent.Url.Query));
        Assert.AreEqual("9 8 7", string.Join(' ', incidents.Select(incident => incident.Id)));
        Incident newer = incidents[0];
        Assert.AreEqual(("Newer high", "avery.quinn@contoso.example", "truePositive", "malware", true), (newer.Title, newer.AssignedTo, newer.Classification, newer.Determination, newer.IsOpen));
        Assert.AreEqual("https://security.microsoft.com/incidents/9", newer.WebUrl?.AbsoluteUri);
        Assert.AreEqual(("BEC|Defender Experts", "BEC", "Looking."), (string.Join('|', newer.Tags), string.Join('|', newer.CustomTags), string.Join('|', newer.Comments)));
        Assert.AreEqual("Endpoint|Sentinel", string.Join('|', newer.SourceNames));
        Assert.AreEqual("lt-con-0142.contoso.example", string.Join('|', newer.Devices));
        Assert.AreEqual("morgan.lee|riley.chen@contoso.example", string.Join('|', newer.Users));
        Assert.AreEqual(("antivirus", new DateTimeOffset(2026, 12, 16, 9, 10, 0, TimeSpan.Zero)), (newer.Alerts[0].DetectionSource, newer.Updated));
        Assert.IsNull(incidents[1].WebUrl);
    }

    // An incident's page is offered to be opened only where it is on the Defender portal of the
    // tenant's cloud: the address Graph gave, never one elsewhere, and none by a reader not told the cloud.
    [TestMethod]
    public async Task An_incidents_page_is_offered_only_on_the_defender_portal_of_its_cloud()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "1", "severity": "high", "incidentWebUrl": "https://security.microsoft.com/incidents/1?tid=00000000-0000-0000-0000-000000000001", "alerts": []},
              {"id": "2", "severity": "high", "incidentWebUrl": "https://evil.example/incidents/2", "alerts": []},
              {"id": "3", "severity": "high", "incidentWebUrl": "http://security.microsoft.com/incidents/3", "alerts": []},
              {"id": "4", "severity": "high", "alerts": []}]}
            """);
        IncidentReader told = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud: Cloud.Public);

        IReadOnlyList<Incident> incidents = await told.ListAsync(new IncidentQuery(Since, OpenOnly: false, []), CancellationToken.None);

        Dictionary<string, Uri?> pages = incidents.ToDictionary(incident => incident.Id, told.PageOf);
        Assert.AreEqual("https://security.microsoft.com/incidents/1?tid=00000000-0000-0000-0000-000000000001", pages["1"]?.AbsoluteUri);
        Assert.AreEqual((null, null, null), (pages["2"], pages["3"], pages["4"]));
        Incident first = incidents.Single(incident => incident.Id == "1");
        Assert.IsNull(reader.PageOf(first), "A reader not told the cloud offers none.");
        Assert.IsNull(new IncidentReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud: Cloud.China).PageOf(first));
        Assert.ThrowsExactly<ArgumentNullException>(() => told.PageOf((Incident)null!));
    }

    // An alert's own page, as an incident's: only https on the portal of the tenant's cloud.
    [TestMethod]
    public async Task An_alerts_page_is_offered_only_on_the_defender_portal_of_its_cloud()
    {
        network.Answer(HttpStatusCode.OK, """
            {"id": "1", "status": "active", "alerts": [
              {"id": "a", "alertWebUrl": "https://security.microsoft.com/alerts/a?tid=00000000-0000-0000-0000-000000000001"},
              {"id": "b", "alertWebUrl": "https://evil.example/alerts/b"},
              {"id": "c", "alertWebUrl": "http://security.microsoft.com/alerts/c"},
              {"id": "d"}]}
            """);
        IncidentReader told = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud: Cloud.Public);

        Incident incident = await told.ReadAsync("1", CancellationToken.None);

        Assert.AreEqual("https://security.microsoft.com/alerts/a?tid=00000000-0000-0000-0000-000000000001", told.PageOf(incident.Alerts[0])?.AbsoluteUri);
        Assert.AreEqual((null, null, null), (told.PageOf(incident.Alerts[1]), told.PageOf(incident.Alerts[2]), told.PageOf(incident.Alerts[3])));
        Assert.IsNull(incident.Alerts[2].WebUrl, "Only an https address is kept.");
        Assert.IsNull(reader.PageOf(incident.Alerts[0]), "A reader not told the cloud offers none.");
        Assert.ThrowsExactly<ArgumentNullException>(() => told.PageOf((IncidentAlert)null!));
    }

    [TestMethod]
    public void A_query_for_every_status_and_severity_on_when_they_changed_filters_on_the_window_alone()
    {
        Assert.AreEqual("lastUpdateDateTime ge 2026-12-09T09:30:00Z", IncidentReader.Filter(new IncidentQuery(Since, OpenOnly: false, [], ByUpdated: true)));
        Assert.AreEqual("createdDateTime ge 2026-12-09T09:30:00Z and severity eq 'o''brien'", IncidentReader.Filter(new IncidentQuery(Since, OpenOnly: false, ["o'brien"])));
    }

    // A named owner is Graph's to filter on, quoted as OData quotes a string. No owner is not one
    // of its filter's values, and no window is no term at all.
    [TestMethod]
    public void A_named_owner_is_quoted_into_the_filter_and_no_owner_or_no_window_adds_nothing()
    {
        Assert.AreEqual(
            "createdDateTime ge 2026-12-09T09:30:00Z and assignedTo eq 'o''brien@contoso.example'",
            IncidentReader.Filter(new IncidentQuery(Since, OpenOnly: false, []) { AssignedTo = "o'brien@contoso.example" }));
        Assert.AreEqual("createdDateTime ge 2026-12-09T09:30:00Z", IncidentReader.Filter(new IncidentQuery(Since, OpenOnly: false, []) { AssignedTo = string.Empty }));
        Assert.AreEqual(
            "(status eq 'active' or status eq 'inProgress' or status eq 'awaitingAction')",
            IncidentReader.Filter(new IncidentQuery(null, OpenOnly: true, [], ByUpdated: true)));
        Assert.AreEqual(string.Empty, IncidentReader.Filter(new IncidentQuery(null, OpenOnly: false, [])));
    }

    // What Graph's filter can't say is picked from what it gives: no owner (null, or blank), an
    // owner whatever their name's case, and an alert from one of some services. A query with
    // nothing Graph filters on is sent no filter.
    [TestMethod]
    public async Task No_owner_a_named_owner_and_service_sources_are_picked_from_what_graph_gives()
    {
        const string Three = """
            {"value": [
              {"id": "1", "severity": "high", "assignedTo": "Avery.Quinn@contoso.example", "alerts": [{"id": "a", "serviceSource": "microsoftSentinel"}]},
              {"id": "2", "severity": "high", "assignedTo": null, "alerts": [{"id": "b", "serviceSource": "microsoftDefenderForEndpoint"}]},
              {"id": "3", "severity": "high", "assignedTo": " ", "alerts": [{"id": "c", "serviceSource": "microsoftSentinel"}, {"id": "d", "serviceSource": "microsoftDefenderForIdentity"}]}]}
            """;
        for (int answer = 0; answer < 4; answer++)
        {
            network.Answer(HttpStatusCode.OK, Three);
        }

        IReadOnlyList<Incident> all = await reader.ListAsync(new IncidentQuery(null, OpenOnly: false, []), CancellationToken.None);
        IReadOnlyList<Incident> unassigned = await reader.ListAsync(new IncidentQuery(null, OpenOnly: false, []) { AssignedTo = string.Empty }, CancellationToken.None);
        IReadOnlyList<Incident> avery = await reader.ListAsync(new IncidentQuery(null, OpenOnly: false, []) { AssignedTo = "avery.quinn@contoso.example" }, CancellationToken.None);
        IReadOnlyList<Incident> sentinel = await reader.ListAsync(new IncidentQuery(null, OpenOnly: false, []) { Sources = ["microsoftSentinel", "microsoftDefenderForCloud"] }, CancellationToken.None);

        Assert.AreEqual("?$expand=alerts&$top=50", Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.AreEqual("?$expand=alerts&$top=50", Uri.UnescapeDataString(network.Sent[1].Url.Query));
        Assert.AreEqual("?$expand=alerts&$top=50&$filter=assignedTo eq 'avery.quinn@contoso.example'", Uri.UnescapeDataString(network.Sent[2].Url.Query));
        Assert.AreEqual("1 2 3|2 3|1|1 3", string.Join('|', new[] { all, unassigned, avery, sentinel }.Select(read => string.Join(' ', read.Select(incident => incident.Id).Order(StringComparer.Ordinal)))));
    }

    [TestMethod]
    public async Task An_owner_that_cant_go_into_a_filter_is_refused_before_anything_is_sent()
    {
        foreach (string owner in new[] { "avery\nquinn@contoso.example", "avery\u0000@contoso.example", new string('a', IncidentReader.LongestOwner + 1) })
        {
            InputException refused = await Assert.ThrowsExactlyAsync<InputException>(() => reader.ListAsync(new IncidentQuery(Since, OpenOnly: true, []) { AssignedTo = owner }, CancellationToken.None));

            Assert.AreEqual("incident.owner.bad", refused.What.Code);
        }

        Assert.IsEmpty(network.Sent);
    }

    // The signed-in user is who Graph says the profile signs in as. A profile that signs in as an
    // app is nobody: Graph refuses /me for it, or gives no name. Any other refusal is said.
    [TestMethod]
    public async Task The_signed_in_user_is_read_from_graph_and_an_app_sign_in_is_nobody()
    {
        network.Answer(HttpStatusCode.OK, """{"userPrincipalName": "avery.quinn@contoso.example"}""");
        network.Answer(HttpStatusCode.BadRequest, """{"error": {"code": "BadRequest", "message": "/me request is only valid with delegated authentication flow."}}""");
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "Request_ResourceNotFound", "message": "No."}}""");
        network.Answer(HttpStatusCode.OK, "{}");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "No."}}""");

        Assert.AreEqual("avery.quinn@contoso.example", await reader.SignedInUserAsync(CancellationToken.None));
        Assert.IsNull(await reader.SignedInUserAsync(CancellationToken.None));
        Assert.IsNull(await reader.SignedInUserAsync(CancellationToken.None));
        Assert.IsNull(await reader.SignedInUserAsync(CancellationToken.None));
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.SignedInUserAsync(CancellationToken.None));

        Assert.AreEqual(403, refused.Status);
        Assert.AreEqual("GET /v1.0/me?$select=userPrincipalName", $"{network.Sent[0].Method} {Uri.UnescapeDataString(network.Sent[0].Url.PathAndQuery)}");
    }

    [TestMethod]
    public async Task A_refusal_for_want_of_a_permission_says_which_one_and_graphs_own_code_keeps_its_hint()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "TenantDisabled", "message": "The tenant is disabled."}}""");

        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ListAsync(new IncidentQuery(Since, true, []), CancellationToken.None));
        ApiException disabled = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ListAsync(new IncidentQuery(Since, true, []), CancellationToken.None));

        Assert.AreEqual(("incident.hint.scope", 403), (missing.Hint?.Code, missing.Status));
        Assert.AreNotEqual("incident.hint.scope", disabled.Hint?.Code);
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        IncidentReader browser = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");

        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.ReadAsync("7", CancellationToken.None));

        Assert.AreEqual("incident.hint.scope.app", missing.Hint?.Code);
        Assert.Contains("SecurityIncident.Read.All", missing.Hint!.ToString());
        Assert.DoesNotContain("Azure CLI", missing.Hint!.ToString());
    }

    [TestMethod]
    public async Task One_incident_is_read_by_its_id_written_one_way_and_one_not_there_is_said_so()
    {
        network.Answer(HttpStatusCode.OK, """{"id": "7", "displayName": "One", "severity": "medium", "status": "resolved", "resolvingComment": "Done.", "alerts": []}""");
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "Incident not found."}}""");

        Incident one = await reader.ReadAsync(" 007 ", CancellationToken.None);
        NotFoundException missing = await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.ReadAsync("8", CancellationToken.None));

        Assert.AreEqual("/v1.0/security/incidents/7?$expand=alerts", Uri.UnescapeDataString(network.Sent[0].Url.PathAndQuery));
        Assert.AreEqual(("One", false, "Done."), (one.Title, one.IsOpen, one.ResolvingComment));
        Assert.AreEqual("Incident 8 not found.", missing.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("7a")]
    [DataRow("7/../8")]
    [DataRow("1234567890123456789")]
    public void An_id_that_is_not_a_number_is_refused_before_anything_is_sent(string id)
    {
        InputException refused = Assert.ThrowsExactly<InputException>(() => IncidentReader.Id(id));

        Assert.EndsWith("isn't a valid incident ID. Incident IDs are numeric.", refused.Message);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public void The_summary_counts_by_severity_most_severe_first_then_status_and_service_the_most_first()
    {
        Incident Made(string severity, string status, params string[] sources) =>
            new("1", "t", severity, status, null, null, string.Empty, string.Empty, string.Empty, null, [], [.. sources.Select(source => new IncidentAlert("a", "t", severity, "new", source, string.Empty, null, [], []))]);

        IncidentSummary summary = IncidentSummary.Of([Made("low", "active", "microsoftSentinel"), Made("High", "active", "microsoftSentinel", "microsoftDefenderForEndpoint"), Made("", "resolved"), Made("odd", "active", "newService")]);

        Assert.AreEqual(4, summary.Total);
        Assert.AreEqual("high 1, low 1, odd 1, unknown 1", string.Join(", ", summary.BySeverity.Select(pair => $"{pair.Key} {pair.Value}")));
        Assert.AreEqual("active 3, resolved 1", string.Join(", ", summary.ByStatus.Select(pair => $"{pair.Key} {pair.Value}")));
        Assert.AreEqual("Sentinel 2, Endpoint 1, newService 1", string.Join(", ", summary.BySource.Select(pair => $"{pair.Key} {pair.Value}")));
    }

    [TestMethod]
    public void Severities_from_a_floor_take_those_above_it_and_an_unknown_floor_is_refused()
    {
        Assert.AreEqual("high medium", string.Join(' ', IncidentSeverities.From(" Medium ")));
        Assert.ThrowsExactly<ArgumentException>(() => IncidentSeverities.From("critical"));
        Assert.AreEqual(("unknown", "Endpoint", "unknown"), (IncidentSources.Name(string.Empty), IncidentSources.Name("microsoftDefenderForEndpoint"), IncidentSeverities.Name(string.Empty)));
    }
}
