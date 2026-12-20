using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentsStepTests : IDisposable
{
    private const string Two = """
        {"value": [
          {"id": "41", "displayName": "Spray", "severity": "high", "status": "active", "createdDateTime": "2026-12-16T07:00:00Z", "lastUpdateDateTime": "2026-12-16T09:00:00Z",
           "alerts": [{"id": "a", "serviceSource": "microsoftSentinel", "evidence": [
             {"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "web01.contoso.example"},
             {"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "lt-con-0142.contoso.example"},
             {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"userPrincipalName": "avery.quinn@contoso.example"}},
             {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"accountName": "Quinn, Avery"}}]}]},
          {"id": "42", "displayName": "Cradle", "severity": "medium", "status": "inProgress", "assignedTo": "avery.quinn@contoso.example", "createdDateTime": "2026-12-16T08:00:00Z", "alerts": []}]}
        """;

    private const string Avery = """{"userPrincipalName": "avery.quinn@contoso.example"}""";

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly IncidentReader reader;

    public IncidentsStepTests() =>
        reader = new IncidentReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_reads_the_window_from_now_with_its_severities_and_gives_each_incident_as_a_row()
    {
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = Step(HuntWindow.LastDay, "medium", openOnly: true, HuntExpect.Anything);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.Contains("$filter=createdDateTime ge 2026-12-15T09:30:00Z and (status eq 'active' or status eq 'inProgress' or status eq 'awaitingAction') and (severity eq 'high' or severity eq 'medium')", Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.AreEqual(("2 incidents.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Id Severity Status Title Owner Sources Devices Users Created Updated", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "41|high|active|Spray||Sentinel|web01.contoso.example, lt-con-0142.contoso.example|avery.quinn@contoso.example, Quinn, Avery|2026-12-16T07:00:00Z|2026-12-16T09:00:00Z",
            string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("42|medium|inProgress|Cradle|avery.quinn@contoso.example||||2026-12-16T08:00:00Z|", string.Join('|', outcome.Table.Rows[1]));
        Assert.AreEqual((StepKind.Query, "Q"), (step.Kind, step.Name.ToString()));
        Assert.IsEmpty(outcome.Facts);
    }

    // Its devices and users are shown joined, and kept apart as lists, so a hunt after it is given
    // each device or user as a value of its own: a user named with a comma stays one.
    [TestMethod]
    public async Task Its_devices_and_users_are_lists_a_hunt_after_it_is_given_one_by_one()
    {
        network.Answer(HttpStatusCode.OK, Two);

        StepTable table = (await Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.Anything).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None)).Table!;

        Assert.AreEqual("web01.contoso.example|lt-con-0142.contoso.example", string.Join('|', table.Values(6)));
        Assert.AreEqual("avery.quinn@contoso.example|Quinn, Avery", string.Join('|', table.Values(7)));
        Assert.AreEqual("Devices Users", string.Join(' ', table.Lists.Keys.Order(StringComparer.Ordinal)));
        Assert.IsEmpty(table.Lists["Users"][1]);
    }

    // Each row leads to its incident's page in the Defender portal where Graph gave one there, and
    // nowhere else: not an address on another host, nor one that is not https.
    [TestMethod]
    public async Task Each_row_leads_to_its_incidents_page_in_the_defender_portal_and_nowhere_else()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "41", "severity": "high", "incidentWebUrl": "https://security.microsoft.com/incidents/41?tid=00000000-0000-0000-0000-000000000001", "alerts": []},
              {"id": "42", "severity": "high", "incidentWebUrl": "https://security.microsoft.com.evil.example/incidents/42", "alerts": []},
              {"id": "43", "severity": "high", "incidentWebUrl": "http://security.microsoft.com/incidents/43", "alerts": []}]}
            """);
        IncidentReader told = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud: Cloud.Public);
        IncidentsStep step = new("queue", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), told, clock, []);

        StepTable table = (await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None)).Table!;

        Assert.AreEqual(new Uri("https://security.microsoft.com/incidents/41?tid=00000000-0000-0000-0000-000000000001"), table.Links[0]);
        Assert.AreEqual((null, null), (table.Links[1], table.Links[2]));
        Assert.AreEqual("Defender", table.LinksTo?.ToString());
        Assert.IsFalse(table.Rows.SelectMany(row => row).Any(cell => cell.Contains("security.microsoft.com", StringComparison.Ordinal)), "The address is the row's link, not a cell.");
    }

    [TestMethod]
    [DataRow("""{"value": []}""", HuntExpect.Anything, "No incidents.", false)]
    [DataRow("""{"value": []}""", HuntExpect.NoRows, "No incidents.", false)]
    [DataRow("""{"value": []}""", HuntExpect.SomeRows, "No incidents found, expected at least one.", true)]
    [DataRow("""{"value": [{"id": "1", "alerts": []}]}""", HuntExpect.Anything, "1 incident.", false)]
    [DataRow("""{"value": [{"id": "1", "alerts": []}]}""", HuntExpect.NoRows, "1 incident found, expected none.", true)]
    [DataRow(Two, HuntExpect.NoRows, "2 incidents found, expected none.", true)]
    public async Task What_it_found_is_weighed_against_what_it_expected(string answer, HuntExpect expect, string said, bool look)
    {
        network.Answer(HttpStatusCode.OK, answer);

        StepOutcome outcome = await Step(HuntWindow.LastDay, null, openOnly: true, expect).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((said, look), (outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    [TestMethod]
    public void Its_plan_says_how_far_back_which_statuses_which_severities_and_what_it_expects()
    {
        Assert.AreEqual(
            "time range the last 7 days|status all|severity high and above|expected none (warning if any found)",
            string.Join('|', Step(HuntWindow.LastWeek, "high", openOnly: false, HuntExpect.NoRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "time range the last 24 hours|status open (active, in progress or awaiting action)|severity all",
            string.Join('|', Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.Anything).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    // Open incidents at any time: Graph is sent no window at all, only the statuses.
    [TestMethod]
    public async Task Open_incidents_at_any_time_are_read_with_no_window_and_its_plan_says_so()
    {
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = With(anyTime: true);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(
            "?$expand=alerts&$top=50&$filter=(status eq 'active' or status eq 'inProgress' or status eq 'awaitingAction')",
            Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.HasCount(2, outcome.Table!.Rows);
        Assert.AreEqual("time range any time|status open (active, in progress or awaiting action)|severity all", Planned(step));
        Assert.IsTrue(step.AnyTime);
    }

    // Any time is for the open queue: every incident ever raised is not a check.
    [TestMethod]
    public void Only_open_incidents_are_read_at_any_time()
    {
        ArgumentException refused = Assert.ThrowsExactly<ArgumentException>(() => With(anyTime: true, openOnly: false));

        Assert.AreEqual("anyTime", refused.ParamName);
    }

    [TestMethod]
    public async Task A_window_on_the_last_update_filters_on_it_and_its_plan_says_so()
    {
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = With(byUpdated: true);

        await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.Contains("$filter=lastUpdateDateTime ge 2026-12-15T09:30:00Z and (status eq", Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.AreEqual("time range last updated in the last 24 hours|status open (active, in progress or awaiting action)|severity all", Planned(step));
    }

    // Graph's filter takes no "no owner", so those are picked from what it gives.
    [TestMethod]
    public async Task Unassigned_reads_the_incidents_with_no_owner_and_its_plan_says_so()
    {
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = With(owner: IncidentOwner.Unassigned);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("41", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
        Assert.DoesNotContain("assignedTo", Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.AreEqual("1 incident.", outcome.Summary.ToString());
        Assert.AreEqual("time range the last 24 hours|status open (active, in progress or awaiting action)|severity all|owner unassigned", Planned(step));
    }

    // Me is the user the profile signs in as, read from Graph as the incidents page's Assign to me
    // reads them, and Graph filters on them; the result says who that was.
    [TestMethod]
    public async Task Me_is_the_signed_in_user_graph_filters_on_and_the_result_says_who()
    {
        network.Answer(HttpStatusCode.OK, Avery);
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = With(owner: IncidentOwner.Me);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("/v1.0/me?$select=userPrincipalName", Uri.UnescapeDataString(network.Sent[0].Url.PathAndQuery));
        Assert.EndsWith(" and assignedTo eq 'avery.quinn@contoso.example'", Uri.UnescapeDataString(network.Sent[1].Url.Query));
        Assert.AreEqual("42", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("owner avery.quinn@contoso.example", string.Join('|', outcome.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("time range the last 24 hours|status open (active, in progress or awaiting action)|severity all|owner me (the signed-in user)", Planned(step));
    }

    // A profile that signs in as an app is no user: the step says so, and what to do, and reads no incidents.
    [TestMethod]
    [DataRow(HttpStatusCode.BadRequest, """{"error": {"code": "BadRequest", "message": "/me request is only valid with delegated authentication flow."}}""")]
    [DataRow(HttpStatusCode.OK, "{}")]
    public async Task Me_on_a_profile_that_signs_in_as_an_app_is_said_with_what_to_do_and_reads_nothing(HttpStatusCode status, string body)
    {
        network.Answer(status, body);

        ConfigException refused = await Assert.ThrowsExactlyAsync<ConfigException>(() => With(owner: IncidentOwner.Me).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("incident.step.no.me", "incident.step.no.me.hint"), (refused.What.Code, refused.Hint?.Code));
        Assert.HasCount(1, network.Sent);
    }

    // Graph's filter takes no service either: an incident is read when one of its alerts came from a
    // service asked for.
    [TestMethod]
    public async Task Service_sources_read_the_incidents_with_an_alert_from_one_of_them_and_its_plan_names_them()
    {
        network.Answer(HttpStatusCode.OK, Two);
        IncidentsStep step = With(sources: ["microsoftSentinel", "microsoftDefenderForEndpoint"]);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("41", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("time range the last 24 hours|status open (active, in progress or awaiting action)|severity all|service sources Sentinel, Endpoint", Planned(step));
        Assert.AreEqual("microsoftSentinel microsoftDefenderForEndpoint", string.Join(' ', step.Sources));
        Assert.IsEmpty(With().Sources);
    }

    private IncidentsStep Step(HuntWindow window, string? severity, bool openOnly, HuntExpect expect) =>
        new("queue", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, clock, [], window, severity, openOnly, expect);

    private IncidentsStep With(IncidentOwner owner = IncidentOwner.Anyone, bool anyTime = false, bool byUpdated = false, IReadOnlyList<string>? sources = null, bool openOnly = true) =>
        new("queue", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, clock, [], openOnly: openOnly, owner: owner, anyTime: anyTime, byUpdated: byUpdated, sources: sources);

    private static string Planned(IncidentsStep step) => string.Join('|', step.Plan.Select(fact => $"{fact.Label} {fact.Value}"));
}
