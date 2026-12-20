using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoIncidentsTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoIncidentsTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    private IncidentReader Reader => sessions.For(DemoTenant.Profile).Incidents;

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task The_queue_honours_the_window_the_status_and_the_severity_the_reader_asks_for()
    {
        DateTimeOffset week = clock.GetUtcNow().AddDays(-7);

        IReadOnlyList<Incident> all = await Reader.ListAsync(new IncidentQuery(week, OpenOnly: false, []), CancellationToken.None);
        IReadOnlyList<Incident> open = await Reader.ListAsync(new IncidentQuery(week, OpenOnly: true, []), CancellationToken.None);
        IReadOnlyList<Incident> high = await Reader.ListAsync(new IncidentQuery(clock.GetUtcNow().AddDays(-1), OpenOnly: true, ["high"]), CancellationToken.None);
        IReadOnlyList<Incident> changed = await Reader.ListAsync(new IncidentQuery(clock.GetUtcNow().AddHours(-1), OpenOnly: false, [], ByUpdated: true), CancellationToken.None);

        Assert.AreEqual("4127 4126 4124 4121 4118 4112 4109 4101", string.Join(' ', network.Incidents.Ids));
        Assert.AreEqual((8, 6, "4127 4126", "4127 4124"), (all.Count, open.Count, string.Join(' ', high.Select(incident => incident.Id)), string.Join(' ', changed.Select(incident => incident.Id))));
        Assert.AreEqual("Sentinel", high[1].SourceNames.Single());
    }

    // Most open incidents have no owner, one is the signed-in user's and one a colleague's. The
    // owner the app writes into the filter for Me is honoured, whatever the name's case; no owner
    // and the services are the reader's to pick, as Graph's filter takes neither. One incident
    // created two days ago was updated today.
    [TestMethod]
    public async Task The_queue_honours_an_owner_and_holds_incidents_with_no_owner_the_signed_in_users_and_a_colleagues()
    {
        DateTimeOffset day = clock.GetUtcNow().AddDays(-1);
        IncidentQuery open = new(null, OpenOnly: true, []);

        IReadOnlyList<Incident> anyone = await Reader.ListAsync(open, CancellationToken.None);
        IReadOnlyList<Incident> mine = await Reader.ListAsync(open with { AssignedTo = "Avery.Quinn@contoso.example" }, CancellationToken.None);
        IReadOnlyList<Incident> unassigned = await Reader.ListAsync(open with { AssignedTo = string.Empty }, CancellationToken.None);
        IReadOnlyList<Incident> sentinel = await Reader.ListAsync(open with { Sources = ["microsoftSentinel"] }, CancellationToken.None);
        IReadOnlyList<Incident> created = await Reader.ListAsync(new IncidentQuery(day, OpenOnly: true, []), CancellationToken.None);
        IReadOnlyList<Incident> updated = await Reader.ListAsync(new IncidentQuery(day, OpenOnly: true, [], ByUpdated: true), CancellationToken.None);

        Assert.AreEqual(
            "4127 4126 4124 4121 4118 4112|4124|4127 4126 4121 4112|4126|4127 4126 4124 4121 4118|4127 4126 4124 4121 4118 4112",
            string.Join('|', new[] { anyone, mine, unassigned, sentinel, created, updated }.Select(read => string.Join(' ', read.Select(incident => incident.Id)))));
        Assert.AreEqual("jordan.blake@contoso.example", anyone.Single(incident => incident.Id == "4118").AssignedTo);
        Assert.AreEqual("lt-con-0142.contoso.example|morgan.lee@contoso.example", $"{anyone[0].Devices.Single()}|{anyone[0].Users.Single()}");
    }

    [TestMethod]
    public async Task One_incident_is_read_whole_and_one_not_there_is_not_found()
    {
        Incident one = await Reader.ReadAsync("4124", CancellationToken.None);

        Assert.AreEqual(("Suspicious inbox forwarding rule", "BEC", "riley.chen@contoso.example"), (one.Title, one.CustomTags.Single(), one.Users.Single()));
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => Reader.ReadAsync("1", CancellationToken.None));
    }

    [TestMethod]
    public async Task A_change_keeps_only_the_fields_graph_takes_and_a_comment_is_added_after_the_rest()
    {
        using HttpResponseMessage patched = await Send(HttpMethod.Patch, "4121", """{"status":"resolved","customTags":["Drill"]}""");
        using HttpResponseMessage commented = await Send(HttpMethod.Post, "4121/comments", """{"@odata.type":"microsoft.graph.security.alertComment","comment":"Done."}""");
        using HttpResponseMessage unknown = await Send(HttpMethod.Patch, "4121", """{"displayName":"New"}""");
        using HttpResponseMessage empty = await Send(HttpMethod.Patch, "4121", "{}");
        using HttpResponseMessage bare = await Send(HttpMethod.Post, "4121/comments", """{"comment":"No type."}""");
        using HttpResponseMessage missing = await Send(HttpMethod.Patch, "1", """{"status":"active"}""");
        using HttpResponseMessage nowhere = await Send(HttpMethod.Post, "1/comments", """{"@odata.type":"microsoft.graph.security.alertComment","comment":"x"}""");

        Incident read = await Reader.ReadAsync("4121", CancellationToken.None);
        Assert.AreEqual("200 200 400 400 400 404 404", string.Join(' ', new[] { patched, commented, unknown, empty, bare, missing, nowhere }.Select(answer => (int)answer.StatusCode)));
        Assert.AreEqual(("resolved", "Drill", "Done."), (read.Status, read.CustomTags.Single(), read.Comments.Single()));
        Assert.AreEqual("""4121 {"status":"resolved","customTags":["Drill"]}|4121 comment Done.""", string.Join('|', network.Incidents.Changes));
        Assert.Contains("\"comment\":\"Done.\"", await commented.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task It_says_who_is_signed_in_and_can_refuse_reads_and_changes_as_graph_does_without_the_permission()
    {
        using HttpRequestMessage me = new(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me");
        using HttpResponseMessage who = await network.GetInvoker().SendAsync(me, CancellationToken.None);
        network.Incidents.RefusesChanges = true;
        using HttpResponseMessage change = await Send(HttpMethod.Patch, "4121", """{"status":"resolved"}""");
        network.Incidents.RefusesReads = true;

        Assert.Contains("avery.quinn@contoso.example", await who.Content.ReadAsStringAsync());
        Assert.AreEqual(HttpStatusCode.Forbidden, change.StatusCode);
        await Assert.ThrowsExactlyAsync<ApiException>(() => Reader.ReadAsync("4121", CancellationToken.None));
        Assert.IsEmpty(network.Incidents.Changes);
    }

    // Every service's alerts: each incident's in its incident's status, and two more of the password
    // spray's from Entra ID Protection and Defender for Identity; the window, the status and the
    // severity the reader asks for are honoured, and a read can be refused.
    [TestMethod]
    public async Task Every_services_alerts_honour_the_window_the_status_and_the_severity_the_reader_asks_for()
    {
        SecurityAlertReader alerts = sessions.For(DemoTenant.Profile).SecurityAlerts;

        SecurityAlertList week = await alerts.ReadAsync(TimeSpan.FromDays(7), null, openOnly: false, CancellationToken.None);
        SecurityAlertList open = await alerts.ReadAsync(TimeSpan.FromDays(7), null, openOnly: true, CancellationToken.None);
        SecurityAlertList day = await alerts.ReadAsync(TimeSpan.FromDays(1), "medium", openOnly: true, CancellationToken.None);

        Assert.AreEqual((11, 9, false), (week.Alerts.Count, open.Alerts.Count, week.Capped));
        Assert.AreEqual(
            "da4127-2 da4127-1 ia4126-2 ra4126-3 sa4126-1 fa4124-1 ca4121-1",
            string.Join(' ', day.Alerts.Select(alert => alert.Alert.Id)));
        SecurityAlert identity = day.Alerts.Single(alert => alert.Alert.Id == "ra4126-3");
        Assert.AreEqual(("Identity", "CredentialAccess", "4126", "dc-con-01.contoso.example"), (identity.Alert.SourceName, identity.Category, identity.IncidentId, identity.Alert.Devices.Single()));
        Assert.AreEqual(("inProgress", "resolved"), (day.Alerts.Single(alert => alert.Alert.Id == "fa4124-1").Alert.Status, week.Alerts.Single(alert => alert.Alert.Id == "da4109-1").Alert.Status));
        Assert.AreEqual("Entra ID Protection", day.Alerts.Single(alert => alert.Alert.Id == "ia4126-2").Alert.SourceName);

        network.Incidents.RefusesReads = true;
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => alerts.ReadAsync(TimeSpan.FromDays(1), null, openOnly: true, CancellationToken.None));
        Assert.AreEqual(403, refused.Status);
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string body)
    {
        using HttpRequestMessage request = new(method, $"https://graph.microsoft.com/v1.0/security/incidents/{path}") { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
        return await network.GetInvoker().SendAsync(request, CancellationToken.None);
    }

    [TestMethod]
    [DataRow("displayName%20eq%20'x'")]
    [DataRow("assignedTo%20eq%20'o'brien'")]
    public async Task A_filter_the_app_never_writes_is_refused_as_graph_refuses_one_it_cannot_read(string filter)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"https://graph.microsoft.com/v1.0/security/incidents?$filter={filter}");

        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("Invalid filter clause", await answer.Content.ReadAsStringAsync(CancellationToken.None));
    }
}
