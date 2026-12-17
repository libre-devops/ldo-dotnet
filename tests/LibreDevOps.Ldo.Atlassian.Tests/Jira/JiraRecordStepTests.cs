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
public sealed class JiraRecordStepTests : IDisposable
{
    private static readonly Check Updates = new("updates", "Devices behind on updates");
    private static readonly Check Admins = new("admins", "New local administrators");

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void It_waits_for_the_checks_it_records_and_says_where_the_record_goes()
    {
        JiraRecordStep step = Step("ops-7");

        Assert.AreEqual((StepKind.Record, "updates admins", true), (step.Kind, string.Join(' ', step.DependsOn), step.Changes));
        Assert.AreEqual(
            "site=contoso.atlassian.net issue=OPS-7 action=add comment with results (skipped if already added)",
            string.Join(' ', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    [TestMethod]
    public void An_issue_key_that_is_not_one_is_refused_when_the_step_is_made() =>
        Assert.AreEqual("jira.issue.key.bad", Assert.ThrowsExactly<InputException>(() => Step("not a key")).Code);

    [TestMethod]
    public void The_record_lists_each_checks_rows_flattened_and_counts_past_twenty()
    {
        List<IReadOnlyList<string>> rows = [.. Enumerable.Range(1, 22).Select(index => new[] { $"pc-{index:00}", "31" })];
        rows[0] = ["pc-01\r\nwith\ta break", "31"];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["updates"] = Found("22 rows", new StepTable(["DeviceName", "Missing"], rows)),
            ["admins"] = Found("No rows", null),
        };

        (string text, int findings) = Step("OPS-7").Record(earlier);

        string[] lines = text.Split('\n');
        Assert.AreEqual(22, findings);
        Assert.AreEqual("Windows 11 daily checks, 2026-12-16", lines[0]);
        Assert.AreEqual("Devices behind on updates: 22 rows", lines[1]);
        Assert.AreEqual("- DeviceName: pc-01 with a break; Missing: 31", lines[2]);
        Assert.AreEqual("- DeviceName: pc-20; Missing: 31", lines[21]);
        Assert.AreEqual("and 2 more", lines[22]);
        Assert.AreEqual("New local administrators: No rows", lines[23]);
        Assert.AreEqual("Checks: 2. Findings: 22.", lines[^1]);
        Assert.AreEqual(text, JiraComments.Clean(text));
    }

    [TestMethod]
    public void A_check_with_nothing_to_give_is_left_out_of_the_record()
    {
        (string text, int findings) = Step("OPS-7").Record(new Dictionary<string, StepOutcome> { ["admins"] = Found("No rows", null) });

        Assert.AreEqual(("Windows 11 daily checks, 2026-12-16\nNew local administrators: No rows\nChecks: 2. Findings: 0.", 0), (text, findings));
    }

    [TestMethod]
    public async Task The_record_is_added_once_and_a_second_run_the_same_day_leaves_it_alone()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        StepOutcome first = await Step("OPS-7").RunAsync(Earlier(), CancellationToken.None);
        string written = Written();
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""");

        StepOutcome second = await Step("OPS-7").RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Added comment to OPS-7. Checks: 2. Findings: 1.", first.Summary.ToString());
        Assert.AreEqual("step.jira.already", second.Summary.Code);
        Assert.AreEqual("issue=OPS-7 link=https://contoso.atlassian.net/browse/OPS-7", string.Join(' ', second.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task A_comment_the_site_refuses_fails_the_step_with_its_reason()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to comment on this issue."]}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step("OPS-7").RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("step.jira.refused", "Jira", 403), (refused.Code, refused.Api, refused.Status));
        Assert.Contains("You do not have permission to comment on this issue.", refused.Message);
    }

    [TestMethod]
    public async Task A_stopped_run_sends_nothing()
    {
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => Step("OPS-7").RunAsync(Earlier(), stop.Token));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), null!, Sites.Session(network, Sites.WithToken()), clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), null!, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), Sites.Session(network, Sites.WithToken()), null!));
    }

    private JiraRecordStep Step(string issue) => new("jira", Words("Add Jira comment"), Words("Records."), Record(issue), Sites.Session(network, Sites.WithToken()), clock);

    private static JiraRecord Record(string issue) => new(issue, "Windows 11 daily checks", [Updates, Admins]);

    private static Dictionary<string, StepOutcome> Earlier() => new()
    {
        ["updates"] = Found("1 row", new StepTable(["DeviceName"], [["pc-01"]])),
        ["admins"] = Found("No rows", null),
    };

    private static StepOutcome Found(string summary, StepTable? table) => new(Words(summary), [], table);

    private string Written()
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return sent.RootElement.GetProperty("body").GetRawText();
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
