using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraIssueStepTests : IDisposable
{
    private const string Project = /*lang=json,strict*/ """{"key":"SOC","issueTypes":[{"id":"1","name":"Task"}]}""";
    private const string NoneRaised = /*lang=json,strict*/ """{"issues":[],"isLast":true}""";

    private static readonly Check Fixes = new("fixes", "Missing fixes");
    private static readonly Check Events = new("events", "Recent events");

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void It_waits_for_the_checks_it_tells_of_and_says_where_the_issue_goes()
    {
        JiraIssueStep step = Step();

        Assert.AreEqual((StepKind.Record, "fixes events", "SOC", true), (step.Kind, string.Join(' ', step.DependsOn), step.Project, step.Changes));
        Assert.AreEqual(
            "site=contoso.atlassian.net project=SOC adds=a new Task of what was found, once a day",
            string.Join(' ', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    [TestMethod]
    public void A_project_that_is_not_a_key_is_refused_when_the_step_is_made() =>
        Assert.AreEqual("jira.project.key.bad", Assert.ThrowsExactly<InputException>(() => Step(project: "not a key")).Code);

    [TestMethod]
    public void The_summary_is_the_title_and_the_day_and_what_was_given_at_run_when_anything_was()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);
        JiraIssueStep step = Step(inputs: inputs);

        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });
        string given = step.SummaryFor("2026-12-16");
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01", ["ip"] = "203.0.113.7" });
        string both = step.SummaryFor("2026-12-16");

        Assert.AreEqual("Look into a device, 2026-12-16", Step().SummaryFor("2026-12-16"));
        Assert.AreEqual("Look into a device (pc-01), 2026-12-16", given);
        Assert.AreEqual("Look into a device (pc-01, 203.0.113.7), 2026-12-16", both);
    }

    [TestMethod]
    public async Task The_issue_is_raised_once_and_a_second_run_the_same_day_finds_it_and_sends_nothing()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");
        StepOutcome first = await Step().RunAsync(Earlier(), CancellationToken.None);
        string summary = Sent("summary");
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, $$$"""{"issues":[{"key":"SOC-1052","fields":{"summary":"{{{summary}}}"}}],"isLast":true}""");

        StepOutcome second = await Step().RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Raised SOC-1052 in SOC. Checks: 2. Findings: 1.", first.Summary.ToString());
        Assert.AreEqual("issue=SOC-1052 link=https://contoso.atlassian.net/browse/SOC-1052", string.Join(' ', first.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual(("step.jira.raised.already", "SOC-1052"), (second.Summary.Code, second.Facts[0].Value));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
        Assert.AreEqual("Look into a device, 2026-12-16", summary);
        Assert.AreEqual("Look into a device, 2026-12-16\nMissing fixes: 1 row\n- DeviceName: pc-01\nRecent events: No rows\nChecks: 2. Findings: 1.", Description());
    }

    [TestMethod]
    public async Task An_issue_the_site_refuses_fails_the_step_with_its_reason()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to create issues in this project."]}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step().RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("step.jira.raise.refused", "Jira", 403), (refused.Code, refused.Api, refused.Status));
        Assert.Contains("You do not have permission to create issues in this project.", refused.Message);
    }

    [TestMethod]
    public async Task An_answer_with_no_key_fails_the_step_as_not_taken()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, "{}");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step().RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("step.jira.raise.refused", null), (refused.Code, refused.Status));
    }

    [TestMethod]
    public async Task A_stopped_run_sends_nothing()
    {
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => Step().RunAsync(Earlier(), stop.Token));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task It_takes_no_nulls()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), null!, session, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), Raise("SOC"), null!, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), Raise("SOC"), session, null!));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => Step().RunAsync(null!, CancellationToken.None));
    }

    private JiraIssueStep Step(string project = "soc", RunInputs? inputs = null) =>
        new("raise", Words("Raise a Jira issue"), Words("Raises."), Raise(project), Sites.Session(network, Sites.WithToken()), clock, inputs);

    private static JiraRaise Raise(string project) => new(project, "Task", "Look into a device", [], [Fixes, Events]);

    private static Dictionary<string, StepOutcome> Earlier() => new()
    {
        ["fixes"] = new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-01"]])),
        ["events"] = new StepOutcome(Words("No rows"), [], null),
    };

    private string Sent(string field)
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return sent.RootElement.GetProperty("fields").GetProperty(field).GetString()!;
    }

    private string Description()
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return AdfText.Text(sent.RootElement.GetProperty("fields").GetProperty("description"));
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
