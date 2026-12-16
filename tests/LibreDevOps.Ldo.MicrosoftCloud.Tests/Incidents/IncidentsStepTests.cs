using System.Net;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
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

    [TestMethod]
    [DataRow("""{"value": []}""", HuntExpect.Anything, "No incidents.", false)]
    [DataRow("""{"value": []}""", HuntExpect.NoRows, "No incidents.", false)]
    [DataRow("""{"value": []}""", HuntExpect.SomeRows, "No incidents, where some were expected.", true)]
    [DataRow("""{"value": [{"id": "1", "alerts": []}]}""", HuntExpect.Anything, "1 incident.", false)]
    [DataRow("""{"value": [{"id": "1", "alerts": []}]}""", HuntExpect.NoRows, "1 incident, where none was expected.", true)]
    [DataRow(Two, HuntExpect.NoRows, "2 incidents, where none were expected.", true)]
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
            "looks back over the last 7 days|status any status|severity high and above|expects none: any incident needs a look",
            string.Join('|', Step(HuntWindow.LastWeek, "high", openOnly: false, HuntExpect.NoRows).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "looks back over the last 24 hours|status open only: active, in progress or awaiting action|severity every severity",
            string.Join('|', Step(HuntWindow.LastDay, null, openOnly: true, HuntExpect.Anything).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    private IncidentsStep Step(HuntWindow window, string? severity, bool openOnly, HuntExpect expect) =>
        new("queue", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, clock, [], window, severity, openOnly, expect);
}
