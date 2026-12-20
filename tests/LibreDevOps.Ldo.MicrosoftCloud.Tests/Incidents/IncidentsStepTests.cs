using System.Net;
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
          {"id": "41", "displayName": "Spray", "severity": "high", "status": "active", "createdDateTime": "2026-12-16T07:00:00Z",
           "alerts": [{"id": "a", "serviceSource": "microsoftSentinel"}]},
          {"id": "42", "displayName": "Cradle", "severity": "medium", "status": "inProgress", "assignedTo": "avery.quinn@contoso.example", "createdDateTime": "2026-12-16T08:00:00Z", "alerts": []}]}
        """;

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
        Assert.AreEqual("Id Severity Status Title Owner Sources Created", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("41|high|active|Spray||Sentinel|2026-12-16T07:00:00Z", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual((StepKind.Query, "Q"), (step.Kind, step.Name.ToString()));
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

    private IncidentsStep Step(HuntWindow window, string? severity, bool openOnly, HuntExpect expect) =>
        new("queue", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, clock, [], window, severity, openOnly, expect);
}
