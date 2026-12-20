using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class PivotStepTests : IDisposable
{
    private static readonly HuntInput Addresses = new("alerts_IP", "alerts", "IP", "Alerts");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public PivotStepTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void The_plan_says_what_it_looks_for_where_from_and_how_far_back()
    {
        PivotStep step = Step(PivotKind.Ip, "ip", [Addresses], HuntWindow.LastDay);

        Assert.AreEqual(
            "indicator type: IP addresses|indicators: ip, entered at Run|uses: alerts_IP: IP column from Alerts|time range: the last 24 hours",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual((StepKind.Query, false), (step.Kind, step.Changes));
        Assert.AreEqual("file hashes (MD5, SHA-1 or SHA-256)|users (user principal names)", $"{PivotStep.Kinds(PivotKind.Hash)}|{PivotStep.Kinds(PivotKind.User)}");
        Assert.AreEqual("indicator type|time range", string.Join('|', Step(PivotKind.Hash, null, [], HuntWindow.LastWeek).Plan.Select(fact => fact.Label.ToString())));
    }

    [TestMethod]
    public async Task Each_sighting_is_a_row_and_any_sighting_is_a_warning()
    {
        PivotStep step = Step(PivotKind.Ip, "ip", [Addresses], HuntWindow.LastWeek, Given("ip", RunInputKind.Ip, "203.0.113.66"));

        StepOutcome outcome = await step.RunAsync(Earlier("198.51.100.23", "not-an-ip", "203.0.113.66", "192.0.2.200"), CancellationToken.None);

        Assert.AreEqual(("Sightings: 3. Indicators seen: 2 of 3.", true, false), (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
        Assert.AreEqual("Indicator Table Column Events First seen Last seen", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "203.0.113.66|DeviceNetworkEvents|RemoteIP|5|2026-12-14T09:30:00Z|2026-12-16T08:53:00Z;"
                + "203.0.113.66|AlertEvidence|RemoteIP|1|2026-12-16T08:52:00Z|2026-12-16T08:52:00Z;"
                + "198.51.100.23|DeviceNetworkEvents|RemoteIP|1|2026-12-16T08:49:00Z|2026-12-16T08:49:00Z",
            string.Join(';', outcome.Table.Rows.Select(row => string.Join('|', row))));
        Assert.AreEqual(
            "input: ip: 203.0.113.66|input: alerts_IP: 4 values from Alerts|skipped: 1 value from earlier steps isn't of this indicator type."
                + "|not seen: 192.0.2.200|tables not in this tenant: CloudAppEvents",
            string.Join('|', outcome.Facts.SkipLast(1).Select(fact => $"{fact.Label}: {fact.Value}")));
        StepFact searched = outcome.Facts[^1];
        Assert.AreEqual(("tables searched", false), (searched.Label.ToString(), searched.IsCode));
        Assert.IsGreaterThan(1, int.Parse(searched.Value, CultureInfo.InvariantCulture));
        Assert.IsTrue(new StepCondition("pivot", StepTest.FoundSome).MetBy(outcome));
    }

    [TestMethod]
    public async Task Indicators_seen_nowhere_are_not_a_warning_and_are_named()
    {
        PivotStep step = Step(PivotKind.Hash, "hash", [], HuntWindow.LastMonth, Given("hash", RunInputKind.Hash, "0123456789abcdef0123456789abcdef"));

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No sightings. Indicators searched: 1.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.IsEmpty(outcome.Table!.Rows);
        Assert.AreEqual("0123456789abcdef0123456789abcdef", outcome.Facts.Single(fact => fact.Label.Code == CloudTexts.PivotStepNotSeen.Id).Value);
        Assert.IsTrue(new StepCondition("pivot", StepTest.FoundNone).MetBy(outcome));
    }

    [TestMethod]
    public async Task Nothing_to_look_for_is_not_needed_and_asks_nothing()
    {
        PivotStep step = Step(PivotKind.Ip, "ip", [Addresses], HuntWindow.LastWeek, Given("ip", RunInputKind.Ip, string.Empty, optional: true));

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No indicators to search.", true), (outcome.Summary.ToString(), outcome.NotNeeded));
        Assert.AreEqual(
            "ip: empty (no value entered)|alerts_IP: empty list (Alerts didn't run)",
            string.Join('|', outcome.Facts.Select(fact => fact.Value)));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task What_is_given_at_run_is_checked_as_the_pivot_page_checks_it_before_any_query()
    {
        PivotStep step = Step(PivotKind.User, "user", [], HuntWindow.LastWeek, Given("user", RunInputKind.User, "morgan.lee"));

        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual((CloudTexts.PivotNotUser.Id, CloudTexts.PivotNotUserHint.Id), (error.What.Code, error.Hint?.Code));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task A_column_the_earlier_step_does_not_have_is_the_runbooks_mistake()
    {
        PivotStep step = Step(PivotKind.Ip, null, [Addresses with { Column = "Address" }], HuntWindow.LastWeek);

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => step.RunAsync(Earlier("203.0.113.66"), CancellationToken.None));

        Assert.AreEqual(CloudTexts.HuntingUsedNoColumn.Id, error.What.Code);
    }

    [TestMethod]
    public async Task No_table_to_search_is_incomplete_and_too_many_indicators_are_cut_to_the_first()
    {
        PivotStep step = new(
            "pivot", Words("Pivot"), Words("Pivot on indicators."), [], new PivotReader(new EmptyHunts(), clock), PivotKind.Ip, uses: [Addresses]);
        string[] many = [.. Enumerable.Range(0, PivotIndicators.Most + 1).Select(at => $"10.{at / 65536 % 256}.{at / 256 % 256}.{at % 256}")];

        StepOutcome outcome = await step.RunAsync(Earlier(many), CancellationToken.None);

        Assert.AreEqual(("pivot.step.no.tables", true), (outcome.Summary.Code, outcome.Incomplete));
        Assert.IsFalse(new StepCondition("pivot", StepTest.FoundNone).MetBy(outcome), "Nothing searched never found none.");
        Assert.AreEqual($"Searched the first {PivotIndicators.Most} of {PivotIndicators.Most + 1}.", outcome.Facts.Single(fact => fact.Label.Code == CloudTexts.PivotStepIndicators.Id).Value);
    }

    private PivotStep Step(PivotKind kind, string? input, IReadOnlyList<HuntInput> uses, HuntWindow window, RunInputs? inputs = null) =>
        new("pivot", Words("Pivot"), Words("Pivot on indicators."), [], sessions.For(DemoTenant.Profile).Pivots, kind, input, uses, window, inputs);

    private static RunInputs Given(string name, RunInputKind kind, string value, bool optional = false)
    {
        RunInputs inputs = new([new RunInput(name, kind, optional)]);
        inputs.Give(new Dictionary<string, string> { [name] = value });
        return inputs;
    }

    private static Dictionary<string, StepOutcome> Earlier(params string[] addresses) =>
        new() { ["alerts"] = new StepOutcome(Words("Alerts."), [], new StepTable(["IP"], [.. addresses.Select(address => (IReadOnlyList<string>)[address])])) };

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));

    private sealed class EmptyHunts : IHuntRunner
    {
        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromResult(new HuntResult(["Indicator", "Table", "Column", "Events", "FirstSeen", "LastSeen", "Found"], [], TimeSpan.Zero));
    }
}
