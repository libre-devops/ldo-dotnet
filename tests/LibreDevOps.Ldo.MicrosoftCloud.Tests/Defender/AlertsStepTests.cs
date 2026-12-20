using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class AlertsStepTests : IDisposable
{
    private const string Three = """
        {"value": [
          {"id": "da1", "title": "Credential dumping", "severity": "High", "status": "New", "category": "CredentialAccess",
           "computerDnsName": "web01", "incidentId": "41", "alertCreationTime": "2026-12-16T08:00:00Z"},
          {"id": "da2", "title": "Odd script", "severity": "Medium", "status": "InProgress", "category": "Execution",
           "computerDnsName": "web02", "alertCreationTime": "2026-12-16T07:00:00Z"},
          {"id": "da3", "title": "Old news", "severity": "High", "status": "Resolved", "category": "Execution",
           "computerDnsName": "web03", "alertCreationTime": "2026-12-16T06:00:00Z"}]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly AlertReader reader;

    public AlertsStepTests() =>
        reader = new AlertReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public", clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_reads_the_window_and_gives_each_alert_not_resolved_from_a_severity_up_as_a_row()
    {
        network.Answer(HttpStatusCode.OK, Three);
        AlertsStep step = Step(HuntWindow.LastDay, "medium", openOnly: true, HuntExpect.Anything);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.Contains("$filter=alertCreationTime ge 2026-12-15T09:30:00Z", Uri.UnescapeDataString(network.Sent.Single().Url.Query));
        Assert.AreEqual(("2 alerts.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Id Severity Status Title Device Category Incident Created", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("da1|high|New|Credential dumping|web01|CredentialAccess|41|2026-12-16T08:00:00Z", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("da2", outcome.Table.Rows[1][0]);
        Assert.IsEmpty(outcome.Table.Links, "The app has no proven address for an alert's page, so its rows lead nowhere.");
        Assert.IsEmpty(outcome.Facts);
        Assert.AreEqual((StepKind.Query, "Q"), (step.Kind, step.Name.ToString()));
    }

    [TestMethod]
    public async Task Every_status_and_every_severity_reads_them_all_and_high_alone_leaves_out_the_rest()
    {
        network.Answer(HttpStatusCode.OK, Three);
        network.Answer(HttpStatusCode.OK, Three);

        StepOutcome all = await Step(HuntWindow.LastDay, null, openOnly: false, HuntExpect.Anything).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome high = await Step(HuntWindow.LastDay, "high", openOnly: true, HuntExpect.Anything).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("da1 da2 da3", string.Join(' ', all.Table!.Rows.Select(row => row[0])));
        Assert.AreEqual("da1", string.Join(' ', high.Table!.Rows.Select(row => row[0])));
    }

    [TestMethod]
    [DataRow("""{"value": []}""", HuntExpect.Anything, "No alerts.", false)]
    [DataRow("""{"value": []}""", HuntExpect.NoRows, "No alerts.", false)]
    [DataRow("""{"value": []}""", HuntExpect.SomeRows, "No alerts found, expected at least one.", true)]
    [DataRow("""{"value": [{"id": "1", "severity": "Low", "status": "New"}]}""", HuntExpect.Anything, "1 alert.", false)]
    [DataRow("""{"value": [{"id": "1", "severity": "Low", "status": "New"}]}""", HuntExpect.NoRows, "1 alert found, expected none.", true)]
    [DataRow(Three, HuntExpect.NoRows, "2 alerts found, expected none.", true)]
    public async Task What_it_found_is_weighed_against_what_it_expected(string answer, HuntExpect expect, string said, bool look)
    {
        network.Answer(HttpStatusCode.OK, answer);

        StepOutcome outcome = await Step(HuntWindow.LastDay, null, openOnly: true, expect).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((said, look), (outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    // A full read may have left some out: the step says so, rather than counting it as all, and the
    // read is incomplete, so it needs a look whatever was expected.
    [TestMethod]
    public async Task A_read_that_stopped_at_its_most_says_there_may_be_more()
    {
        StringBuilder items = new();
        for (int index = 0; index < AlertReader.Most; index++)
        {
            _ = items.Append(index == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"id": "{{index}}", "severity": "High", "status": "New", "alertCreationTime": "2026-12-16T09:00:00Z"}""");
        }

        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{items}}]}""");

        StepOutcome outcome = await Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.Anything).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        StepFact note = outcome.Facts.Single();
        Assert.AreEqual(("alert.step.capped.label", "Showing the newest 1000 alerts in the time range. There may be more: use a shorter time range to see them all."), (note.Label.Code, note.Value));
        Assert.AreEqual(("alert.step.capped.found", "1000 or more alerts.", true, true), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
    }

    // 1,001 alerts in the window, mostly informational, and the only open High one the oldest: the
    // step's own filter is applied before the newest 1,000 are kept, so the check finds it.
    [TestMethod]
    public async Task An_old_alert_among_many_newer_ones_is_found_and_needs_a_look()
    {
        network
            .Answer(HttpStatusCode.OK, Page(AlertReader.Most, "Informational", "2026-12-16T09:00:00Z", next: true))
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "old-high", "severity": "High", "status": "New", "alertCreationTime": "2026-12-10T09:00:00Z"}]}""");

        StepOutcome outcome = await Step(HuntWindow.LastWeek, "high", openOnly: true, HuntExpect.NoRows).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("alert.step.unexpected.one", true), (outcome.Summary.Code, outcome.NeedsAttention));
        Assert.AreEqual("old-high", outcome.Table!.Rows.Single()[0]);
        Assert.IsEmpty(outcome.Facts);
    }

    // More alerts than are kept, where none were expected: the summary says how many at least,
    // because a Jira record carries the summary and not the note.
    [TestMethod]
    public async Task More_alerts_than_are_kept_where_none_were_expected_says_how_many_at_least()
    {
        network
            .Answer(HttpStatusCode.OK, Page(AlertReader.Most, "High", "2026-12-16T09:00:00Z", next: true))
            .Answer(HttpStatusCode.OK, Page(1, "High", "2026-12-16T08:00:00Z", next: false));

        StepOutcome outcome = await Step(HuntWindow.LastDay, "high", openOnly: true, HuntExpect.NoRows).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("alert.step.capped.unexpected", true), (outcome.Summary.Code, outcome.NeedsAttention));
        Assert.AreEqual("1000 or more alerts found, expected none.", outcome.Summary.ToString());
        Assert.AreEqual(("alert.step.capped.label", AlertReader.Most), (outcome.Facts.Single().Label.Code, outcome.Table!.Rows.Count));
    }

    // A full page with no next one may be all Defender gave: finding none in it is not finding none.
    [TestMethod]
    [DataRow(HuntExpect.NoRows, true)]
    [DataRow(HuntExpect.SomeRows, true)]
    [DataRow(HuntExpect.Anything, true)]
    public async Task None_found_by_a_read_that_may_have_left_some_out_says_so(HuntExpect expect, bool look)
    {
        network.Answer(HttpStatusCode.OK, Page(AlertReader.Most, "Informational", "2026-12-16T09:00:00Z", next: false));

        StepOutcome outcome = await Step(HuntWindow.LastDay, "high", openOnly: true, expect).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("alert.step.capped.none", look), (outcome.Summary.Code, outcome.NeedsAttention));
        Assert.AreEqual("No alerts found in the first 1000. There may be more: use a shorter time range.", outcome.Summary.ToString());
        Assert.IsEmpty(outcome.Table!.Rows);
        Assert.IsFalse(new StepCondition("alerts", StepTest.FoundNone).MetBy(outcome), "No rows in what was read is not none found.");
    }

    [TestMethod]
    public void Its_plan_says_how_far_back_which_statuses_which_severities_and_what_it_expects()
    {
        Assert.AreEqual(
            "time range the last 7 days|status all|severity high and above|expected none (warning if any found)",
            string.Join('|', Step(HuntWindow.LastWeek, "high", openOnly: false, HuntExpect.NoRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "time range the last 24 hours|status unresolved (new or in progress)|severity all|expected at least one (warning if none found)",
            string.Join('|', Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.SomeRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        AlertsStep step = Step(HuntWindow.LastHour, "low", openOnly: true, HuntExpect.Anything);
        Assert.AreEqual((HuntWindow.LastHour, "low", true, HuntExpect.Anything), (step.Window, step.Severity, step.OpenOnly, step.Expect));
    }

    // Every service's alerts, read through Graph: Defender for Endpoint's reader is never asked, and
    // each row names the service, its devices a list a later step takes one at a time.
    [TestMethod]
    public async Task Every_services_alerts_are_read_through_graph_and_each_row_names_its_service()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "fa1", "title": "Forwarding rule", "severity": "medium", "status": "inProgress", "serviceSource": "microsoftDefenderForOffice365", "category": "Exfiltration",
               "incidentId": "4124", "createdDateTime": "2026-12-16T09:00:00Z",
               "evidence": [{"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"accountName": "riley.chen"}}]},
              {"id": "ra1", "title": "Brute force", "severity": "high", "status": "new", "serviceSource": "microsoftDefenderForIdentity", "category": "CredentialAccess",
               "incidentId": "4126", "createdDateTime": "2026-12-16T08:00:00Z",
               "evidence": [{"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "dc-con-01.contoso.example"},
                            {"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "lt-con-0142.contoso.example"}]}]}
            """);
        AlertsStep step = AllStep(HuntExpect.NoRows);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("/v1.0/security/alerts_v2", AlertSource.All), (network.Sent.Single().Url.AbsolutePath, step.Source));
        Assert.AreEqual(("2 alerts found, expected none.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Id Severity Status Source Title Device Category Incident Created", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("fa1|medium|inProgress|Office 365|Forwarding rule||Exfiltration|4124|2026-12-16T09:00:00Z", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("ra1|high|new|Identity|Brute force|dc-con-01.contoso.example, lt-con-0142.contoso.example|CredentialAccess|4126|2026-12-16T08:00:00Z", string.Join('|', outcome.Table.Rows[1]));
        Assert.AreEqual("dc-con-01.contoso.example lt-con-0142.contoso.example", string.Join(' ', outcome.Table.Values(5)));
        Assert.AreEqual(AlertSource.Endpoint, Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.Anything).Source);
    }

    // More than are kept: the newest are shown, and the summary says there are more.
    [TestMethod]
    public async Task Every_services_alerts_past_the_most_kept_say_there_may_be_more()
    {
        string many = string.Join(',', Enumerable.Range(0, AlertReader.Most + 1).Select(index =>
            $$"""{"id": "a{{index.ToString(CultureInfo.InvariantCulture)}}", "severity": "high", "status": "new", "createdDateTime": "2026-12-16T08:00:00Z"}"""));
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{many}}]}""");

        StepOutcome outcome = await AllStep(HuntExpect.Anything).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(($"{AlertReader.Most} or more alerts.", true, AlertReader.Most), (outcome.Summary.ToString(), outcome.Incomplete, outcome.Table!.Rows.Count));
        Assert.AreEqual("alert.step.capped.label", outcome.Facts.Single().Label.Code);
    }

    [TestMethod]
    public void Its_plan_says_it_reads_every_service_first()
    {
        Assert.AreEqual(
            "source all services (Defender XDR)|time range the last 24 hours|status unresolved (new or in progress)|severity all|expected none (warning if any found)",
            string.Join('|', AllStep(HuntExpect.NoRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    // A page of open alerts of one severity, raised at one time, and the address of the next page if there is one.
    private static string Page(int count, string severity, string created, bool next)
    {
        StringBuilder items = new();
        for (int index = 0; index < count; index++)
        {
            _ = items.Append(index == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"id": "{{severity}}-{{created}}-{{index}}", "severity": "{{severity}}", "status": "New", "alertCreationTime": "{{created}}"}""");
        }

        string link = next ? """, "@odata.nextLink": "https://api.securitycenter.microsoft.com/api/alerts?$skiptoken=page2" """ : string.Empty;
        return $$"""{"value": [{{items}}]{{link}}}""";
    }

    private AlertsStep Step(HuntWindow window, string? severity, bool openOnly, HuntExpect expect) =>
        new("alerts", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, [], window, severity, openOnly, expect);

    // A step of every service's alerts, read through Graph on the same network.
    private AlertsStep AllStep(HuntExpect expect) =>
        new(
            "alerts",
            CoreTexts.Written.With(new TextValue("text", "Q")),
            CoreTexts.Written.With(new TextValue("text", "P")),
            reader,
            [],
            HuntWindow.LastDay,
            null,
            openOnly: true,
            expect,
            new SecurityAlertReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), clock));
}
