using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentReadStepTests : IDisposable
{
    // An open incident with three alerts, least severe first, from two services.
    private const string Open = """
        {"id": "4127", "displayName": "Multi-stage incident", "severity": "high", "status": "active", "assignedTo": "avery.quinn@contoso.example",
         "classification": "unknown", "determination": "unknown",
         "incidentWebUrl": "https://security.microsoft.com/incidents/4127?tid=00000000-0000-0000-0000-000000000001",
         "alerts": [
           {"id": "da-3", "title": "Unwanted software", "severity": "low", "status": "resolved", "serviceSource": "microsoftDefenderForEndpoint", "createdDateTime": "2026-12-16T08:00:00Z",
            "alertWebUrl": "https://security.microsoft.com/alerts/da-3?tid=00000000-0000-0000-0000-000000000001",
            "evidence": [{"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "ws-con-0019.contoso.example"}]},
           {"id": "da-1", "title": "Download cradle", "severity": "high", "status": "new", "serviceSource": "microsoftDefenderForEndpoint", "createdDateTime": "2026-12-16T08:52:00Z",
            "alertWebUrl": "https://security.microsoft.com.evil.example/alerts/da-1",
            "evidence": [
              {"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "lt-con-0142.contoso.example"},
              {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"userPrincipalName": "morgan.lee@contoso.example"}},
              {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"accountName": "Quinn, Avery"}}]},
           {"id": "sa-2", "title": "Password spray", "severity": "medium", "status": "inProgress", "serviceSource": "microsoftSentinel", "createdDateTime": "2026-12-16T08:54:00Z",
            "evidence": [{"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"userPrincipalName": "morgan.lee@contoso.example"}}]}]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_reads_the_incident_entered_at_run_with_its_alerts_most_severe_first()
    {
        network.Answer(HttpStatusCode.OK, Open);
        IncidentReadStep step = Step("4127");

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("/v1.0/security/incidents/4127?$expand=alerts", Uri.UnescapeDataString(network.Sent.Single().Url.PathAndQuery));
        Assert.AreEqual(("Incident 4127 is open, with 3 alerts.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Alert Title Severity Status Source Devices Users Created", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "da-1|Download cradle|high|new|Endpoint|lt-con-0142.contoso.example|morgan.lee@contoso.example, Quinn, Avery|2026-12-16T08:52:00Z",
            string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("da-1 sa-2 da-3", string.Join(' ', outcome.Table.Rows.Select(row => row[0])));
        Assert.AreEqual(
            "title Multi-stage incident|severity high|status active|owner avery.quinn@contoso.example|classification not set|determination not set",
            string.Join('|', outcome.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual((StepKind.Query, "incident {case_id}", true), (step.Kind, string.Join('|', step.Plan.Select(fact => $"{fact.Label} {fact.Value}")), step.Plan[0].IsCode));
    }

    // Its devices and users are shown joined, and kept apart as lists, as the incidents check's
    // are, so a hunt after it is given each one as a value of its own.
    [TestMethod]
    public async Task Its_devices_and_users_are_lists_a_hunt_after_it_is_given_one_by_one()
    {
        network.Answer(HttpStatusCode.OK, Open);

        StepTable table = (await Step("4127").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None)).Table!;

        Assert.AreEqual("lt-con-0142.contoso.example|ws-con-0019.contoso.example", string.Join('|', table.Values(5)));
        Assert.AreEqual("morgan.lee@contoso.example|Quinn, Avery|morgan.lee@contoso.example", string.Join('|', table.Values(6)));
        Assert.AreEqual("Devices Users", string.Join(' ', table.Lists.Keys.Order(StringComparer.Ordinal)));
        Assert.AreEqual((IncidentReadStep.Columns[5], IncidentReadStep.Columns[6]), ("Devices", "Users"));
    }

    // Each alert leads to its page in the Defender portal where Graph gave one there, and nowhere
    // else; the incident's own page is a fact of its own.
    [TestMethod]
    public async Task Each_alert_leads_to_its_page_in_the_defender_portal_and_the_incidents_page_is_a_fact()
    {
        network.Answer(HttpStatusCode.OK, Open);

        StepOutcome outcome = await Step("4127", Cloud.Public).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((null, null), (outcome.Table!.Links[0], outcome.Table.Links[1]));
        Assert.AreEqual(new Uri("https://security.microsoft.com/alerts/da-3?tid=00000000-0000-0000-0000-000000000001"), outcome.Table.Links[2]);
        Assert.AreEqual("Defender", outcome.Table.LinksTo?.ToString());
        StepFact page = outcome.Facts[^1];
        Assert.AreEqual(("incident.read.link", "incident 4127"), (page.Label.Code, page.LinkName));
        Assert.AreEqual(new Uri("https://security.microsoft.com/incidents/4127?tid=00000000-0000-0000-0000-000000000001"), page.Link);
        Assert.IsFalse(outcome.Table.Rows.SelectMany(row => row).Any(cell => cell.Contains("security.microsoft.com", StringComparison.Ordinal)), "The address is the row's link, not a cell.");
    }

    // Open is active, in progress or awaiting action. Anything but resolved needs a look: a merged
    // incident is worked on as the one it was merged into.
    [TestMethod]
    [DataRow("active", "", "Incident 7 is open, with 1 alert.", true)]
    [DataRow("awaitingAction", "", "Incident 7 is open, with 1 alert.", true)]
    [DataRow("resolved", "", "Incident 7 is resolved, with 1 alert.", false)]
    [DataRow("redirected", "9", "Incident 7 was merged into 9, with 1 alert.", true)]
    [DataRow("unknownFutureValue", "", "Incident 7 has status unknownFutureValue, with 1 alert.", true)]
    [DataRow("", "", "Incident 7 has status unknown, with 1 alert.", true)]
    public async Task What_it_says_and_whether_it_needs_a_look_follow_the_incidents_status(string status, string into, string said, bool look)
    {
        network.Answer(HttpStatusCode.OK, $$"""{"id": "7", "status": "{{status}}", "redirectIncidentId": "{{into}}", "classification": "truePositive", "determination": "malware", "alerts": [{"id": "a"}]}""");

        StepOutcome outcome = await Step("7").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((said, look), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("truePositive malware", string.Join(' ', outcome.Facts.Where(fact => fact.Label.Code is "incident.read.classification" or "incident.read.determination").Select(fact => fact.Value)));
        Assert.AreEqual(into.Length > 0 ? "9" : "-", outcome.Facts.SingleOrDefault(fact => fact.Label.Code == "incident.read.merged.into")?.Value ?? "-");
        Assert.AreEqual("unassigned", outcome.Facts.Single(fact => fact.Label.Code == "incident.step.owner").Value);
    }

    // The ID goes into the request's path: written one way, so 0041 is 41, and the reply's own ID is said.
    [TestMethod]
    public async Task An_id_with_leading_zeros_is_read_as_the_incident_it_names()
    {
        network.Answer(HttpStatusCode.OK, """{"id": "41", "status": "resolved", "alerts": []}""");

        StepOutcome outcome = await Step("0041").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("/v1.0/security/incidents/41", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual("Incident 41 is resolved, with 0 alerts.", outcome.Summary.ToString());
        Assert.IsEmpty(outcome.Table!.Rows);
    }

    // An Incident input that may be left empty, left empty: there is nothing to read, and the step is skipped.
    [TestMethod]
    public async Task An_optional_input_left_empty_reads_nothing_and_the_step_is_skipped()
    {
        RunInputs inputs = new([new RunInput("case_id", RunInputKind.Incident, Optional: true)]);
        inputs.Give(new Dictionary<string, string> { ["case_id"] = " " });
        IncidentReadStep step = new("case", Words("C"), Words("P"), Reader(), [], "case_id", inputs);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("incident.read.no.id", true, false), (outcome.Summary.Code, outcome.NotNeeded, outcome.NeedsAttention));
        Assert.IsNull(outcome.Table);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task An_incident_that_isnt_there_fails_saying_so_and_what_to_check()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "Incident not found."}}""");

        NotFoundException missing = await Assert.ThrowsExactlyAsync<NotFoundException>(() => Step("4199").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("incident.not.found", "incident.read.not.found.hint"), (missing.Code, missing.Hint?.Code));
        Assert.Contains("4199", missing.Message);
    }

    // As the incidents check says it: what the sign-in needs.
    [TestMethod]
    public async Task A_refusal_says_what_the_sign_in_needs_as_the_incidents_check_does()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step("4127").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("incident.hint.scope", 403), (refused.Hint?.Code, refused.Status));
    }

    // An incident of more alerts than it lists: all are counted, the most severe listed, and it says so.
    [TestMethod]
    public async Task More_alerts_than_it_lists_are_counted_and_the_most_severe_are_listed()
    {
        StringBuilder alerts = new();
        for (int place = 0; place <= IncidentReadStep.MostRows; place++)
        {
            alerts.Append(place == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"id": "a{{place}}", "severity": "{{(place == IncidentReadStep.MostRows ? "high" : "low")}}"}""");
        }

        network.Answer(HttpStatusCode.OK, $$"""{"id": "8", "status": "active", "alerts": [{{alerts}}]}""");

        StepOutcome outcome = await Step("8").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("Incident 8 is open, with 501 alerts.", outcome.Summary.ToString());
        Assert.HasCount(IncidentReadStep.MostRows, outcome.Table!.Rows);
        Assert.AreEqual(IncidentReadStep.MostRows, outcome.Table.Lists["Devices"].Count);
        Assert.AreEqual("a500", outcome.Table.Rows[0][0]);
        Assert.AreEqual("showing first 500 of 501 alerts, most severe first", $"{outcome.Facts[^1].Label} {outcome.Facts[^1].Value}");
    }

    // The step reads the incident the runbook asks for at Run, so it is built only on one of the
    // runbook's Incident inputs.
    [TestMethod]
    public void It_is_built_only_on_one_of_the_runbooks_incident_inputs()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("case_id", RunInputKind.Incident)]);

        Assert.AreEqual("input", Assert.ThrowsExactly<ArgumentException>(() => new IncidentReadStep("case", Words("C"), Words("P"), Reader(), [], "device", inputs)).ParamName);
        Assert.AreEqual("input", Assert.ThrowsExactly<ArgumentException>(() => new IncidentReadStep("case", Words("C"), Words("P"), Reader(), [], "nope", inputs)).ParamName);
        Assert.ThrowsExactly<ArgumentNullException>(() => new IncidentReadStep("case", Words("C"), Words("P"), Reader(), [], "case_id", null!));
        Assert.AreEqual("case_id", new IncidentReadStep("case", Words("C"), Words("P"), Reader(), [], "case_id", inputs).Input.Name);
    }

    private IncidentReadStep Step(string given, Cloud? cloud = null)
    {
        RunInputs inputs = new([new RunInput("case_id", RunInputKind.Incident)]);
        inputs.Give(new Dictionary<string, string> { ["case_id"] = given });
        return new IncidentReadStep("case", Words("Q"), Words("P"), Reader(cloud), [], "case_id", inputs);
    }

    private IncidentReader Reader(Cloud? cloud = null) =>
        new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), cloud: cloud);

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));
}
