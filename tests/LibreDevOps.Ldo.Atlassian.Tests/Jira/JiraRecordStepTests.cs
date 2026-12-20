using System.Globalization;
using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using LibreDevOps.Ldo.Testing.Runbooks;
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
            "site=contoso.atlassian.net issue=OPS-7 action=add comment with results",
            string.Join(' ', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    // The plan shows the comment's first line as written, placeholders and all.
    [TestMethod]
    public void The_plan_shows_the_first_line_of_the_comment_and_whether_the_results_go_with_it()
    {
        JiraRecordStep step = Step(Record("OPS-7") with { Comment = "\n  Morning checks for {device}.  \nSecond line.", Results = false });
        JiraRecordStep blank = Step(Record("OPS-7") with { Comment = " \n " });

        Assert.AreEqual(
            "site=contoso.atlassian.net|issue=OPS-7|action=add comment|comment=Morning checks for {device}.",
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

        (AdfDocument document, int findings, int ran) = step.Record(Earlier());

        Assert.AreEqual(
            ("Checked pc-01 for Windows 11 daily checks on 2026-12-16.\nWindows 11 daily checks, 2026-12-16\nDevices behind on updates: 1 row\nDeviceName\npc-01\nNew local administrators: No rows\nChecks: 2. Findings: 1.", 1, 2),
            (document.Text, findings, ran));
    }

    // A note the run was given is the person's own words: a paragraph a line of plain text, with no
    // link made of an address in it and nothing in it read as markup.
    [TestMethod]
    public void A_note_goes_in_the_comment_a_line_a_paragraph_as_plain_text()
    {
        RunInputs inputs = new([new RunInput("handover", RunInputKind.Note)]);
        inputs.Give(new Dictionary<string, string> { ["handover"] = "Isolated, see https://contoso.example/kb\r\n*Waiting* on [OPS-123]" });
        JiraRecordStep step = new("jira", Words("Add Jira comment"), Words("Records."), Record("OPS-7") with { Comment = "Handover:\n{handover}" }, Sites.Session(network, Sites.WithToken()), clock, inputs);

        AdfDocument document = step.Record(Earlier()).Document;

        Assert.StartsWith("Handover:\nIsolated, see https://contoso.example/kb\n*Waiting* on [OPS-123]\nWindows 11 daily checks, 2026-12-16", document.Text);
        using JsonDocument sent = JsonDocument.Parse(document.Json());
        JsonElement[] noted = [.. sent.RootElement.GetProperty("content").EnumerateArray().Take(3).SelectMany(block => block.GetProperty("content").EnumerateArray())];
        Assert.IsTrue(noted.All(node => node.GetProperty("type").GetString() == "text" && !node.TryGetProperty("marks", out _)), sent.RootElement.ToString());
    }

    // The record is dated today where the person is, by the clock's time zone, its {date} too: east
    // of UTC a run just after midnight is not dated the day before, nor one west of it just before
    // midnight the day after.
    [TestMethod]
    [DataRow(10, "2026-12-16T14:30:00Z", "2026-12-17")]
    [DataRow(-8, "2026-12-17T07:30:00Z", "2026-12-16")]
    public void The_record_and_its_date_are_today_in_the_clocks_time_zone(int hours, string utc, string day)
    {
        FakeTimeProvider there = new(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));
        there.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("made-up", TimeSpan.FromHours(hours), "made-up", "made-up"));
        JiraRecordStep step = new("jira", Words("Add Jira comment"), Words("Records."), Record("OPS-7") with { Comment = "Checked on {date}." }, Sites.Session(network, Sites.WithToken()), there);

        AdfDocument document = step.Record(Earlier()).Document;

        Assert.AreEqual($"Checked on {day}.\nWindows 11 daily checks, {day}", string.Join('\n', document.Text.Split('\n')[..2]));
    }

    // Without the results it records no check: its summary counts none, and it waits for every
    // check as any step does, so a check that fails skips it.
    [TestMethod]
    public async Task Without_the_results_the_comment_is_what_was_written_and_its_summary_counts_nothing()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        JiraRecordStep step = Step(Record("OPS-7") with { Comment = "Handover done.", Results = false });

        StepOutcome outcome = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("Added comment to OPS-7.", false, false), (outcome.Summary.ToString(), outcome.NeedsAttention, step.Records));
        using JsonDocument sent = JsonDocument.Parse(Written());
        Assert.AreEqual("Handover done.", AdfText.Text(sent.RootElement));
        Assert.IsTrue(Step("OPS-7").Records);
    }

    [TestMethod]
    public async Task Without_the_results_a_comment_that_is_there_already_is_added_again()
    {
        network.Answer(HttpStatusCode.OK, """{"total":1,"comments":[{"id":"10042","body":{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"Handover done."}]}]}}]}""")
            .Answer(HttpStatusCode.Created, """{"id":"10043"}""");

        StepOutcome outcome = await Step(Record("OPS-7") with { Comment = "Handover done.", Results = false }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.recorded.only", "Added comment to OPS-7."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // One check fails: the other's findings still reach Jira, with a line for the one that failed
    // saying why in the app's own words, and the step ends with a warning that says how many.
    [TestMethod]
    public async Task A_check_that_failed_is_recorded_with_its_reason_and_the_step_ends_with_a_warning()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepReport report = await RunAsync(Step("OPS-7"), new Broken("admins", new InvalidOperationException("token-like-text")), CancellationToken.None);

        Assert.AreEqual((StepState.Succeeded, true), (report.State, report.Outcome!.NeedsAttention));
        Assert.AreEqual(("step.jira.not.succeeded.one", "Added comment to OPS-7. Checks: 1 of 2. Findings: 1. 1 check didn't succeed."), (report.Outcome.Summary.Code, report.Outcome.Summary.ToString()));
        using JsonDocument sent = JsonDocument.Parse(Written());
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Windows 11 daily checks, 2026-12-16",
                "paragraph: **Devices behind on updates**: 1 row",
                "table: [DeviceName] / pc-01",
                "paragraph: **New local administrators**: failed. Unexpected error (InvalidOperationException).",
                "paragraph: Checks: 1 of 2. Findings: 1."),
            Documents.Shape(sent.RootElement));
        Assert.DoesNotContain("token-like-text", Written());
    }

    // The comment as Jira takes it: a heading, a check's name in bold, its rows as a table with an
    // empty cell as a paragraph with nothing in it, a check that failed, and the totals. What is sent
    // reads back as exactly the text the plan compares.
    [TestMethod]
    public async Task The_comment_sent_is_the_record_laid_out_and_reads_back_as_its_text()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        StepReport[] waited =
        [
            new("updates", StepState.Succeeded, Found("1 row", new StepTable(["DeviceName", "Owner"], [["pc-01", string.Empty]])), null, TimeSpan.Zero),
            new("admins", StepState.Failed, null, new InvalidOperationException("token-like-text"), TimeSpan.Zero),
        ];
        JiraRecordStep step = Step("OPS-7");

        _ = await step.RecordAsync(waited, CancellationToken.None);

        string body = network.Sent.Single(sent => sent.Method == "POST").BodyText!;
        Assert.AreEqual(
            string.Concat(
                """{"body":{"type":"doc","version":1,"content":[""",
                """{"type":"heading","attrs":{"level":3},"content":[{"type":"text","text":"Windows 11 daily checks, 2026-12-16"}]},""",
                """{"type":"paragraph","content":[{"type":"text","text":"Devices behind on updates","marks":[{"type":"strong"}]},{"type":"text","text":": 1 row"}]},""",
                """{"type":"table","attrs":{"isNumberColumnEnabled":false,"layout":"default"},"content":[""",
                """{"type":"tableRow","content":[{"type":"tableHeader","content":[{"type":"paragraph","content":[{"type":"text","text":"DeviceName"}]}]},{"type":"tableHeader","content":[{"type":"paragraph","content":[{"type":"text","text":"Owner"}]}]}]},""",
                """{"type":"tableRow","content":[{"type":"tableCell","content":[{"type":"paragraph","content":[{"type":"text","text":"pc-01"}]}]},{"type":"tableCell","content":[{"type":"paragraph","content":[]}]}]}]},""",
                """{"type":"paragraph","content":[{"type":"text","text":"New local administrators","marks":[{"type":"strong"}]},{"type":"text","text":": failed. Unexpected error (InvalidOperationException)."}]},""",
                """{"type":"paragraph","content":[{"type":"text","text":"Checks: 1 of 2. Findings: 1."}]}]}}"""),
            body);
        using JsonDocument sent = JsonDocument.Parse(body);
        Assert.AreEqual(step.Record(waited.ToDictionary(report => report.StepId, StringComparer.Ordinal)).Document.Text, AdfText.Text(sent.RootElement.GetProperty("body")));
    }

    [TestMethod]
    public async Task Checks_that_did_not_succeed_are_counted_in_the_steps_summary()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        Check other = new("other", "Other check");
        JiraRecordStep step = Step(new JiraRecord("OPS-7", "Windows 11 daily checks", [Updates, Admins, other]));
        StepReport[] waited =
        [
            new("updates", StepState.Succeeded, Earlier()["updates"], null, TimeSpan.Zero),
            new("admins", StepState.Failed, null, new TimeoutException(), TimeSpan.Zero),
            new("other", StepState.Skipped, null, null, TimeSpan.Zero),
        ];

        StepOutcome outcome = await step.RecordAsync(waited, CancellationToken.None);

        Assert.AreEqual(("step.jira.not.succeeded.many", "Added comment to OPS-7. Checks: 1 of 3. Findings: 1. 2 checks didn't succeed.", true), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    // Turned off, or not needed by a condition of its own, a check is said in the record and isn't
    // counted, and leaves no warning.
    [TestMethod]
    public async Task A_check_turned_off_or_not_needed_is_said_and_leaves_no_warning()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        StepReport[] waited = [new("updates", StepState.TurnedOff, null, null, TimeSpan.Zero), new("admins", StepState.NotNeeded, null, null, TimeSpan.Zero)];

        StepOutcome outcome = await Step("OPS-7").RecordAsync(waited, CancellationToken.None);

        Assert.AreEqual(("Added comment to OPS-7. Checks: 0 of 2. Findings: 0.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        using JsonDocument sent = JsonDocument.Parse(Written());
        Assert.AreEqual("Windows 11 daily checks, 2026-12-16\nDevices behind on updates: disabled on this device.\nNew local administrators: condition not met.\nChecks: 0 of 2. Findings: 0.", AdfText.Text(sent.RootElement));
    }

    [TestMethod]
    public void An_issue_key_that_is_not_one_is_refused_when_the_step_is_made() =>
        Assert.AreEqual("jira.issue.key.bad", Assert.ThrowsExactly<InputException>(() => Step("not a key")).Code);

    [TestMethod]
    public void The_record_lists_the_first_twenty_rows_of_a_check_in_a_table_each_value_on_one_line_and_counts_the_rest()
    {
        List<IReadOnlyList<string>> rows = [.. Enumerable.Range(1, 22).Select(index => new[] { $"pc-{index:00}", "31" })];
        rows[0] = ["pc-01\r\nwith\ta break", "31"];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["updates"] = Found("22 rows", new StepTable(["DeviceName", "Missing"], rows)),
            ["admins"] = Found("No rows", null),
        };

        (AdfDocument document, int findings, int ran) = Step("OPS-7").Record(earlier);

        Assert.AreEqual((22, 2), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Windows 11 daily checks, 2026-12-16",
                "paragraph: **Devices behind on updates**: 22 rows",
                "table: [DeviceName | Missing] / pc-01 with a break | 31 / " + string.Join(" / ", Enumerable.Range(2, 19).Select(index => $"pc-{index:00} | 31")),
                "paragraph: and 2 more",
                "paragraph: **New local administrators**: No rows",
                "paragraph: Checks: 2. Findings: 22."),
            Documents.Shape(document));
        Assert.AreSame(document, JiraComments.Checked(document));
    }

    [TestMethod]
    public void A_check_that_did_not_run_is_named_in_the_record_and_not_counted()
    {
        (AdfDocument document, int findings, int ran) = Step("OPS-7").Record(new Dictionary<string, StepOutcome> { ["admins"] = Found("No rows", null) });

        Assert.AreEqual(
            ("Windows 11 daily checks, 2026-12-16\nDevices behind on updates: not run.\nNew local administrators: No rows\nChecks: 1 of 2. Findings: 0.", 0, 1),
            (document.Text, findings, ran));
    }

    [TestMethod]
    public async Task The_steps_summary_counts_only_the_checks_that_ran()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepOutcome outcome = await Step("OPS-7").RunAsync(new Dictionary<string, StepOutcome> { ["admins"] = Found("No rows", null) }, CancellationToken.None);

        Assert.AreEqual("Added comment to OPS-7. Checks: 1 of 2. Findings: 0.", outcome.Summary.ToString());
    }

    // Each run is an event of its own: a second run the same day, with the same findings, adds its
    // comment too, though the issue has one that says exactly the same.
    [TestMethod]
    public async Task Each_run_adds_its_comment_even_when_the_issue_has_the_same_one_already()
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        StepOutcome first = await step.RunAsync(Earlier(), CancellationToken.None);
        string written = Written();
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""").Answer(HttpStatusCode.Created, """{"id":"10043"}""");

        StepOutcome second = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Added comment to OPS-7. Checks: 2. Findings: 1.|Added comment to OPS-7. Checks: 2. Findings: 1.", $"{first.Summary}|{second.Summary}");
        Assert.AreEqual("issue=OPS-7 link=https://contoso.atlassian.net/browse/OPS-7", string.Join(' ', second.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        string[] posted = [.. network.Sent.Where(sent => sent.Method == "POST").Select(sent => sent.BodyText!)];
        Assert.AreEqual((2, posted[0]), (posted.Length, posted[1]));
    }

    // No answer, or a server error, leaves it unknown whether Jira took the comment. The re-run reads
    // the issue: one more comment that says it than before means Jira took it, so it isn't sent again.
    [TestMethod]
    [DataRow(false, DisplayName = "no answer")]
    [DataRow(true, DisplayName = "a server error")]
    public async Task A_comment_jira_took_without_a_clear_answer_is_not_sent_again_on_a_re_run(bool serverError)
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10040","body":{{Paragraph("Earlier note.")}}}]}""");
        Unanswered(serverError);
        ApiException first = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        string written = Written();
        network.Answer(HttpStatusCode.OK, $$"""{"total":2,"comments":[{"id":"10040","body":{{Paragraph("Earlier note.")}}},{"id":"10042","body":{{written}}}]}""");

        StepOutcome again = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.refused", serverError ? 500 : null), (first.Code, first.Status));
        Assert.AreEqual(("step.jira.recorded.earlier", "Added comment to OPS-7 on the previous attempt. Checks: 2. Findings: 1.", false), (again.Summary.Code, again.Summary.ToString(), again.NeedsAttention));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
        Assert.AreEqual(0, network.Left);
    }

    // Jira gives a comment back with attributes of its own (a table's local id, a cell's width): it
    // reads the same, so the re-run still finds the comment it took.
    [TestMethod]
    public async Task A_comment_jira_gives_back_with_attributes_of_its_own_is_still_found_on_a_re_run()
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        Unanswered(serverError: false);
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        string written = Written()
            .Replace("\"layout\":\"default\"", "\"layout\":\"default\",\"localId\":\"5f1c\",\"width\":760", StringComparison.Ordinal)
            .Replace("{\"type\":\"tableCell\",", "{\"type\":\"tableCell\",\"attrs\":{\"colwidth\":[120]},", StringComparison.Ordinal);
        StringAssert.Contains(written, "colwidth", StringComparison.Ordinal);
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""");

        StepOutcome again = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("step.jira.recorded.earlier", again.Summary.Code);
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // Jira Cloud gives an empty cell back as a paragraph with no content at all, and every cell an
    // empty attrs: the comment reads the same, so the re-run still finds the comment it took.
    [TestMethod]
    public async Task A_comment_jira_gives_back_with_its_empty_cells_bare_is_still_found_on_a_re_run()
    {
        JiraRecordStep step = Step("OPS-7");
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["updates"] = Found("1 row", new StepTable(["DeviceName", "Owner"], [["pc-01", ""]])),
            ["admins"] = Found("No rows", null),
        };
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        Unanswered(serverError: false);
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(earlier, CancellationToken.None));
        string written = Written()
            .Replace("{\"type\":\"paragraph\",\"content\":[]}", "{\"type\":\"paragraph\"}", StringComparison.Ordinal)
            .Replace("{\"type\":\"tableHeader\",", "{\"type\":\"tableHeader\",\"attrs\":{},", StringComparison.Ordinal)
            .Replace("{\"type\":\"tableCell\",", "{\"type\":\"tableCell\",\"attrs\":{},", StringComparison.Ordinal);
        StringAssert.Contains(written, "{\"type\":\"tableCell\",\"attrs\":{},\"content\":[{\"type\":\"paragraph\"}]}", StringComparison.Ordinal);
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""");

        StepOutcome again = await step.RunAsync(earlier, CancellationToken.None);

        Assert.AreEqual("step.jira.recorded.earlier", again.Summary.Code);
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // The issue reads as it did before the try that got no clear answer: Jira didn't take it, and it is sent.
    [TestMethod]
    [DataRow(false, DisplayName = "no answer")]
    [DataRow(true, DisplayName = "a server error")]
    public async Task A_comment_jira_did_not_take_without_a_clear_answer_is_sent_on_a_re_run(bool serverError)
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        Unanswered(serverError);
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepOutcome again = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.recorded", "Added comment to OPS-7. Checks: 2. Findings: 1."), (again.Summary.Code, again.Summary.ToString()));
        Assert.AreEqual(2, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // A clear refusal says Jira didn't take it: the next try sends, whatever the issue holds by then.
    [TestMethod]
    public async Task A_comment_jira_refused_is_sent_on_a_re_run()
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to comment on this issue."]}""");
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        string written = Written();
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10041","body":{{written}}}]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        StepOutcome again = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual((403, "step.jira.recorded"), (refused.Status, again.Summary.Code));
        Assert.AreEqual(2, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // Jira answered that it took the comment, but its answer couldn't be read: the comment was added.
    [TestMethod]
    public async Task A_comment_whose_answer_could_not_be_read_was_added_and_the_step_succeeds()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, "not json");

        StepReport report = await RunAsync(Step("OPS-7"), CancellationToken.None);

        Assert.AreEqual((StepState.Succeeded, "Added comment to OPS-7. Checks: 2. Findings: 1."), (report.State, report.Outcome?.Summary.ToString()));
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

        OperationCanceledException cancelled = Assert.ThrowsExactly<OperationCanceledException>(() => Step("OPS-7").Ended(new ChangeOutcome(ChangeResult.Stopped, null, null), new JiraSaid(true, [], new Dictionary<string, StepReport>(), 0, 0), stop.Token));

        Assert.AreEqual(stop.Token, cancelled.CancellationToken);
    }

    [TestMethod]
    public void A_comment_taken_whose_answer_was_lost_ends_the_step_as_added()
    {
        StepOutcome outcome = Step("OPS-7").Ended(new ChangeOutcome(ChangeResult.AcceptedAnswerUnread, null, null), new JiraSaid(true, [], new Dictionary<string, StepReport>(), 0, 0), CancellationToken.None);

        Assert.AreEqual(("step.jira.recorded", false), (outcome.Summary.Code, outcome.NeedsAttention));
    }

    [TestMethod]
    public void A_comment_not_attempted_fails_the_step()
    {
        ApiException refused = Assert.ThrowsExactly<ApiException>(() => Step("OPS-7").Ended(new ChangeOutcome(ChangeResult.NotAttempted, null, null), new JiraSaid(true, [], new Dictionary<string, StepReport>(), 0, 0), CancellationToken.None));

        Assert.AreEqual(("step.jira.refused", "Jira"), (refused.Code, refused.Api));
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), null!, Sites.Session(network, Sites.WithToken()), clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), null!, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraRecordStep("jira", Words("n"), Words("p"), Record("OPS-7"), Sites.Session(network, Sites.WithToken()), null!));
    }

    // A preview reads the issue's comments as a run does and adds nothing. It says what a run would
    // add, and shows the comment from the very document a run sends: its heading, each check, a line
    // for each row of a check's table, and the totals.
    [TestMethod]
    public async Task A_preview_reads_the_comments_adds_nothing_and_shows_the_comment_a_run_would_add()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        JiraRecordStep step = Step("OPS-7");

        StepOutcome preview = await step.PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.preview.comment", "Would add a comment to OPS-7. Checks: 2. Findings: 1.", true, false), (preview.Summary.Code, preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        Assert.AreEqual("issue=OPS-7 link=https://contoso.atlassian.net/browse/OPS-7", string.Join(' ', preview.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual("comment", preview.Draft!.Label.ToString());
        Assert.AreEqual("Windows 11 daily checks, 2026-12-16\nDevices behind on updates: 1 row\n- DeviceName: pc-01\nNew local administrators: No rows\nChecks: 2. Findings: 1.", preview.Draft.Text);
        Assert.AreEqual("GET /rest/api/3/issue/OPS-7/comment", string.Join(", ", network.Sent.Select(sent => $"{sent.Method} {sent.Url.AbsolutePath}")));
    }

    // The comment a preview shows is the one a run then sends, and the reads are the same.
    [TestMethod]
    public async Task The_comment_a_preview_shows_is_the_one_a_run_then_sends_after_the_same_read()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        JiraRecordStep step = Step(Record("OPS-7") with { Comment = "Morning checks." });
        StepOutcome preview = await step.PreviewAsync(Earlier(), CancellationToken.None);
        string[] previewed = [.. network.Sent.Select(sent => $"{sent.Method} {sent.Url}")];
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");

        _ = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(JiraDrafts.Text(step.Record(Ended(Earlier())).Document), preview.Draft!.Text);
        Assert.StartsWith("Morning checks.\nWindows 11 daily checks, 2026-12-16\n", preview.Draft.Text);
        using JsonDocument sent = JsonDocument.Parse(Written());
        Assert.AreEqual(step.Record(Ended(Earlier())).Document.Text, AdfText.Text(sent.RootElement));
        Assert.AreEqual(string.Join(", ", previewed), string.Join(", ", network.Sent.Skip(previewed.Length).Where(sent => sent.Method == "GET").Select(sent => $"{sent.Method} {sent.Url}")));
    }

    // Through the runner the preview is told what became of each check, as a record is: one that
    // failed is in the comment with its reason, and the step warns, sending nothing.
    [TestMethod]
    public async Task A_preview_of_the_record_says_which_checks_did_not_succeed_and_sends_nothing()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        JiraRecordStep step = Step("OPS-7");
        Runbook runbook = new("daily", Words("Daily checks"), Words("Checks devices."), [Passing("updates"), new Broken("admins", new InvalidOperationException("token-like-text")), step]);

        IReadOnlyList<StepReport> reports = await new RunbookRunner(clock).PreviewAsync(runbook, _ => { }, new HashSet<string>(), CancellationToken.None);

        StepOutcome preview = reports.Single(report => report.StepId == step.Id).Outcome!;
        Assert.AreEqual(("step.jira.not.succeeded.one", "Would add a comment to OPS-7. Checks: 1 of 2. Findings: 1. 1 check didn't succeed.", true, true), (preview.Summary.Code, preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        StringAssert.Contains(preview.Draft!.Text, "\nNew local administrators: failed. Unexpected error (InvalidOperationException).\n", StringComparison.Ordinal);
        Assert.DoesNotContain("token-like-text", preview.Draft.Text);
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    // With only the person's own text, the preview's summary counts nothing, as a run's does.
    [TestMethod]
    public async Task A_preview_without_the_results_says_only_where_the_comment_would_go()
    {
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");

        StepOutcome preview = await Step(Record("OPS-7") with { Comment = "Handover done.", Results = false }).PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("Would add a comment to OPS-7.", "Handover done."), (preview.Summary.ToString(), preview.Draft!.Text));
    }

    // A try Jira took without a clear answer: a run after it would find it and send nothing, so the
    // preview says that, and leaves it for the run to find too.
    [TestMethod]
    public async Task A_preview_after_a_comment_jira_took_without_a_clear_answer_says_so_and_the_run_still_finds_it()
    {
        JiraRecordStep step = Step("OPS-7");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""");
        Unanswered(serverError: false);
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => step.RunAsync(Earlier(), CancellationToken.None));
        string written = Written();
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""")
            .Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"10042","body":{{written}}}]}""");

        StepOutcome preview = await step.PreviewAsync(Earlier(), CancellationToken.None);
        StepOutcome again = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.recorded.earlier", true, null), (preview.Summary.Code, preview.Planned, preview.Draft));
        Assert.AreEqual("step.jira.recorded.earlier", again.Summary.Code);
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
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

    // Runs the step as a run does, with the updates check finished already and one that fails in the run.
    private async Task<StepReport> RunAsync(JiraRecordStep step, Broken failing, CancellationToken cancellationToken)
    {
        Runbook runbook = new("daily", Words("Daily checks"), Words("Checks devices."), [Updates, failing, step]);
        StepReport[] kept = [new("updates", StepState.Succeeded, Earlier()["updates"], null, TimeSpan.Zero)];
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

    // What a run's checks gave, as the record is told it.
    private static Dictionary<string, StepReport> Ended(Dictionary<string, StepOutcome> earlier) =>
        earlier.ToDictionary(check => check.Key, check => new StepReport(check.Key, StepState.Succeeded, check.Value, null, TimeSpan.Zero), StringComparer.Ordinal);

    // A check that finds the updates check's row when it runs.
    private static FakeStep Passing(string id) => new(id, [], (_, _) => Task.FromResult(Earlier()[id]));

    private string Written()
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return sent.RootElement.GetProperty("body").GetRawText();
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    // A comment's body as Jira gives it: one paragraph.
    private static string Paragraph(string text) =>
        $$"""{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"{{text}}"}]}]}""";

    // The comment is sent, and the answer is lost: no answer at all, or a server error.
    private void Unanswered(bool serverError) =>
        _ = serverError
            ? network.Answer(HttpStatusCode.InternalServerError, """{"errorMessages":["Internal server error"]}""")
            : network.Fail(HttpRequestError.ConnectionError);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    // A check that fails when it runs.
    private sealed class Broken(string id, Exception error) : RunbookStep(id, StepKind.Query, Words(id), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromException<StepOutcome>(error);
    }
}
