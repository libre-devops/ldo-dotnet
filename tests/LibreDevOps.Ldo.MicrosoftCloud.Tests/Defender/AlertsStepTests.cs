using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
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
    [DataRow("""{"value": []}""", HuntExpect.SomeRows, "No alerts, where some were expected.", true)]
    [DataRow("""{"value": [{"id": "1", "severity": "Low", "status": "New"}]}""", HuntExpect.Anything, "1 alert.", false)]
    [DataRow("""{"value": [{"id": "1", "severity": "Low", "status": "New"}]}""", HuntExpect.NoRows, "1 alert, where none was expected.", true)]
    [DataRow(Three, HuntExpect.NoRows, "2 alerts, where none were expected.", true)]
    public async Task What_it_found_is_weighed_against_what_it_expected(string answer, HuntExpect expect, string said, bool look)
    {
        network.Answer(HttpStatusCode.OK, answer);

        StepOutcome outcome = await Step(HuntWindow.LastDay, null, openOnly: true, expect).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((said, look), (outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    // A full read may have left some out: the step says so, rather than counting it as all.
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
        Assert.AreEqual(("alert.step.capped.label", "Read the newest 1000 alerts in the window; there may be more. A shorter window reads them all."), (note.Label.Code, note.Value));
    }

    [TestMethod]
    public void Its_plan_says_how_far_back_which_statuses_which_severities_and_what_it_expects()
    {
        Assert.AreEqual(
            "looks back over the last 7 days|status any status|severity high and above|expects none: any alert needs a look",
            string.Join('|', Step(HuntWindow.LastWeek, "high", openOnly: false, HuntExpect.NoRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "looks back over the last 24 hours|status not resolved: new or in progress|severity every severity|expects at least one: none needs a look",
            string.Join('|', Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.SomeRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        AlertsStep step = Step(HuntWindow.LastHour, "low", openOnly: true, HuntExpect.Anything);
        Assert.AreEqual((HuntWindow.LastHour, "low", true, HuntExpect.Anything), (step.Window, step.Severity, step.OpenOnly, step.Expect));
    }

    private AlertsStep Step(HuntWindow window, string? severity, bool openOnly, HuntExpect expect) =>
        new("alerts", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, [], window, severity, openOnly, expect);
}
