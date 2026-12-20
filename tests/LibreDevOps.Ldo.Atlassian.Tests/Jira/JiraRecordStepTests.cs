using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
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

    // The plan shows the comment's first line as written, placeholders and all.
    [TestMethod]
    public void The_plan_shows_the_first_line_of_the_comment_and_whether_the_results_go_with_it()
    {
        JiraRecordStep step = Step(Record("OPS-7") with { Comment = "\n  Morning checks for {device}.  \nSecond line.", Results = false });
        JiraRecordStep blank = Step(Record("OPS-7") with { Comment = " \n " });

        Assert.AreEqual(
            "site=contoso.atlassian.net|issue=OPS-7|action=add comment (skipped if already added)|comment=Morning checks for {device}.",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.HasCount(3, blank.Plan);
    }

    [TestMethod]
    public void A_long_first_line_is_shortened_in_the_plan() =>
        Assert.AreEqual(new string('c', 77) + "...", Step(Record("OPS-7") with { Comment = new string('c', 200) }).Plan[^1].Value);

    // The comment's placeholders are filled from what the run was given, and it goes above the results.
    [TestMethod]
    public void The_comment_is_filled_in_and_goes_above_the_results()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });
        JiraRecordStep step = new("jira", Words("Add Jira comment"), Words("Records."), Record("OPS-7") with { Comment = "Checked {device} for {runbook} on {date}." }, Sites.Session(network, Sites.WithToken()), clock, inputs);

        (string text, int findings, int ran) = step.Record(Earlier());

        Assert.AreEqual(
            ("Checked pc-01 for Windows 11 daily checks on 2026-12-16.\nWindows 11 daily checks, 2026-12-16\nDevices behind on updates: 1 row\n- DeviceName: pc-01\nNew local administrators: No rows\nChecks: 2. Findings: 1.", 1, 2),
            (text, findings, ran));
    }

    [TestMethod]
    public async Task Without_the_results_the_comment_is_what_was_written_and_the_counts_are_still_given()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepOutcome outcome = await Step(Record("OPS-7") with { Comment = "Handover done.", Results = false }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Added comment to OPS-7. Checks: 2. Findings: 1.", outcome.Summary.ToString());
        using JsonDocument sent = JsonDocument.Parse(Written());
        Assert.AreEqual("Handover done.", AdfText.Text(sent.RootElement));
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

        (string text, int findings, int ran) = Step("OPS-7").Record(earlier);

        string[] lines = text.Split('\n');
        Assert.AreEqual((22, 2), (findings, ran));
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
    public void A_check_that_did_not_run_is_named_in_the_record_and_not_counted()
    {
        (string text, int findings, int ran) = Step("OPS-7").Record(new Dictionary<string, StepOutcome> { ["admins"] = Found("No rows", null) });

        Assert.AreEqual(
            ("Windows 11 daily checks, 2026-12-16\nDevices behind on updates: not run.\nNew local administrators: No rows\nChecks: 1 of 2. Findings: 0.", 0, 1),
            (text, findings, ran));
    }

    [TestMethod]
    public async Task The_steps_summary_counts_only_the_checks_that_ran()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepOutcome outcome = await Step("OPS-7").RunAsync(new Dictionary<string, StepOutcome> { ["admins"] = Found("No rows", null) }, CancellationToken.None);

        Assert.AreEqual("Added comment to OPS-7. Checks: 1. Findings: 0.", outcome.Summary.ToString());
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
    public async Task A_run_cancelled_while_the_comment_is_sent_keeps_it_and_the_step_succeeds()
    {
        using CancellationTokenSource stop = new();
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""", _ => stop.Cancel());

        StepReport report = await RunAsync(Step("OPS-7"), stop.Token);

        Assert.IsTrue(stop.IsCancellationRequested);
        Assert.AreEqual((StepState.Succeeded, "step.jira.recorded"), (report.State, report.Outcome?.Summary.Code));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task A_run_cancelled_before_the_comment_is_sent_sends_nothing_and_the_step_is_cancelled()
    {
        using CancellationTokenSource stop = new();
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""", _ => stop.Cancel());

        StepReport report = await RunAsync(Step("OPS-7"), stop.Token);

        Assert.AreEqual((StepState.Stopped, null), (report.State, report.Error));
        Assert.AreEqual(0, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task A_comment_the_change_runner_stopped_before_sending_ends_the_step_as_cancelled()
    {
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        OperationCanceledException cancelled = Assert.ThrowsExactly<OperationCanceledException>(() => Step("OPS-7").Ended(new ChangeOutcome(ChangeResult.Stopped, null, null), [], stop.Token));

        Assert.AreEqual(stop.Token, cancelled.CancellationToken);
    }

    [TestMethod]
    public void A_comment_whose_answer_was_lost_fails_the_step_as_it_did()
    {
        ApiException refused = Assert.ThrowsExactly<ApiException>(() => Step("OPS-7").Ended(new ChangeOutcome(ChangeResult.AcceptedAnswerUnread, null, null), [], CancellationToken.None));

        Assert.AreEqual(("step.jira.refused", "Jira"), (refused.Code, refused.Api));
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), null!, Sites.Session(network, Sites.WithToken()), clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), null!, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), Sites.Session(network, Sites.WithToken()), null!));
    }

    private JiraRecordStep Step(string issue) => Step(Record(issue));

    private JiraRecordStep Step(JiraRecord record) => new("jira", Words("Add Jira comment"), Words("Records."), record, Sites.Session(network, Sites.WithToken()), clock);

    // Runs the step as a run does, with the checks it records finished already.
    private async Task<StepReport> RunAsync(JiraRecordStep step, CancellationToken cancellationToken)
    {
        Runbook runbook = new("daily", Words("Daily checks"), Words("Checks devices."), [Updates, Admins, step]);
        StepReport[] kept = [.. Earlier().Select(check => new StepReport(check.Key, StepState.Succeeded, check.Value, null, TimeSpan.Zero))];
        IReadOnlyList<StepReport> reports = await new RunbookRunner(clock).RunAsync(runbook, kept, _ => { }, cancellationToken);
        return reports.Single(report => report.StepId == step.Id);
    }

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
