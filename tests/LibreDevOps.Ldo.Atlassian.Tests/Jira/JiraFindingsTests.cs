using System.Text;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraFindingsTests
{
    [TestMethod]
    public void The_record_is_a_heading_a_check_named_in_bold_its_rows_as_a_table_and_the_totals()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("events", "Recent events"), new Check("quiet", "Stale devices")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = new StepOutcome(Words("2 rows"), [], new StepTable(["DeviceName", "Missing"], [["pc-01", "3"], ["pc-02", string.Empty]])),
            ["events"] = new StepOutcome(Words("No rows"), [], null),
            ["quiet"] = new StepOutcome(Words("No rows"), [], new StepTable(["DeviceName"], [])),
        };

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Look into a device", "2026-12-17", checks, earlier);

        Assert.AreEqual((2, 3), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Look into a device, 2026-12-17",
                "paragraph: **Missing fixes**: 2 rows",
                "table: [DeviceName | Missing] / pc-01 | 3 / pc-02 | (empty)",
                "paragraph: **Recent events**: No rows",
                "paragraph: **Stale devices**: No rows",
                "paragraph: Checks: 3. Findings: 2."),
            Documents.Shape(document));
        Assert.AreEqual(
            "Look into a device, 2026-12-17\nMissing fixes: 2 rows\nDeviceName\nMissing\npc-01\n3\npc-02\nRecent events: No rows\nStale devices: No rows\nChecks: 3. Findings: 2.",
            document.Text);
    }

    [TestMethod]
    public void A_check_that_did_not_run_is_named_in_its_place_and_only_the_checks_that_ran_are_counted()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("stale", "Stale devices"), new Check("events", "Recent events")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = new StepOutcome(Words("2 rows"), [], new StepTable(["DeviceName", "Missing"], [["pc-01", "3"], ["pc-02", "1"]])),
            ["events"] = new StepOutcome(Words("No rows"), [], null),
        };

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Look into a device", "2026-12-17", checks, earlier);

        Assert.AreEqual((2, 2), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Look into a device, 2026-12-17",
                "paragraph: **Missing fixes**: 2 rows",
                "table: [DeviceName | Missing] / pc-01 | 3 / pc-02 | 1",
                "paragraph: **Stale devices**: not run.",
                "paragraph: **Recent events**: No rows",
                "paragraph: Checks: 2 of 3. Findings: 2."),
            Documents.Shape(document));
    }

    // A paragraph a check, in order, for what became of each. A failure is told in the app's own words
    // for it, on one line: never an exception's own text. Only the checks that succeeded are counted,
    // and the rows of one that read only in part are listed under a line that says so. A check that
    // didn't succeed has no table, even when it gave rows before it ended.
    [TestMethod]
    public void Each_check_says_what_became_of_it_and_only_those_that_succeeded_have_a_table()
    {
        RunbookStep[] checks =
        [
            new Check("fixes", "Missing fixes"), new Check("partial", "Sign-ins"), new Check("broken", "Process events"), new Check("refused", "Alerts"),
            new Check("stopped", "Incidents"), new Check("skipped", "Devices"), new Check("off", "Expiry"), new Check("quiet", "Approvals"), new Check("missing", "Posture"),
        ];
        StepOutcome gave = new(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-09"]]));
        Dictionary<string, StepReport> ended = new()
        {
            ["fixes"] = Ended("fixes", StepState.Succeeded, new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-01"]]))),
            ["partial"] = Ended("partial", StepState.Succeeded, new StepOutcome(Words("2 rows"), [], new StepTable(["User"], [["avery"], ["sam"]]), Incomplete: true)),
            ["broken"] = Ended("broken", StepState.Failed, gave, new InvalidOperationException("secret-value\nat Some.Method()")),
            ["refused"] = Ended("refused", StepState.Failed, error: new ApiException(Words("The service refused\nthe request (403).")) { Api = "Jira" }),
            ["stopped"] = Ended("stopped", StepState.Stopped, gave),
            ["skipped"] = Ended("skipped", StepState.Skipped),
            ["off"] = Ended("off", StepState.TurnedOff),
            ["quiet"] = Ended("quiet", StepState.NotNeeded),
        };

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Daily checks", "2026-12-17", checks, ended);

        Assert.AreEqual((3, 2), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Daily checks, 2026-12-17",
                "paragraph: **Missing fixes**: 1 row",
                "table: [DeviceName] / pc-01",
                "paragraph: **Sign-ins**: partial results. 2 rows",
                "table: [User] / avery / sam",
                "paragraph: **Process events**: failed. Unexpected error (InvalidOperationException).",
                "paragraph: **Alerts**: failed. The service refused the request (403).",
                "paragraph: **Incidents**: cancelled.",
                "paragraph: **Devices**: skipped because an earlier step didn't succeed.",
                "paragraph: **Expiry**: disabled on this device.",
                "paragraph: **Approvals**: condition not met.",
                "paragraph: **Posture**: not run.",
                "paragraph: Checks: 2 of 9. Findings: 3."),
            Documents.Shape(document));
        Assert.DoesNotContain("secret-value", Json(document));
        Assert.DoesNotContain("pc-09", Json(document));
    }

    // A manual check's line is the person's answer, and their note goes under it as plain text, a
    // paragraph a line: never a link or markup, whatever it holds. Found something is a finding; a
    // check skipped didn't run.
    [TestMethod]
    public void A_manual_checks_line_is_the_answer_with_the_note_under_it_as_plain_text()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), Manual("mailbox", "Phishing mailbox"), Manual("log", "Shift log"), Manual("queue", "Case queue"), Manual("tidy", "Tidy desk")];
        Dictionary<string, StepReport> ended = new()
        {
            ["fixes"] = Ended("fixes", StepState.Succeeded, new StepOutcome(Words("No rows"), [], new StepTable(["DeviceName"], []))),
            ["mailbox"] = Ended("mailbox", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Found, "Report from *the CFO*: see https://contoso.example/x\n\n  [OPS-123](https://evil.example) @avery  \n"))),
            ["log"] = Ended("log", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done, "Read, nothing open."))),
            ["queue"] = Ended("queue", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done))),
            ["tidy"] = Ended("tidy", StepState.NotNeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Skipped, "Not today."))),
        };

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Handover", "2026-12-18", checks, ended);

        Assert.AreEqual((1, 4), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Handover, 2026-12-18",
                "paragraph: **Missing fixes**: No rows",
                "paragraph: **Phishing mailbox**: found something.",
                "paragraph: Report from *the CFO*: see https://contoso.example/x",
                "paragraph: [OPS-123](https://evil.example) @avery",
                "paragraph: **Shift log**: done.",
                "paragraph: Read, nothing open.",
                "paragraph: **Case queue**: done.",
                "paragraph: **Tidy desk**: skipped.",
                "paragraph: Checks: 4 of 5. Findings: 1."),
            Documents.Shape(document));
        string json = Json(document);
        Assert.DoesNotContain("\"link\"", json);
        Assert.DoesNotContain("\"mention\"", json);
        Assert.DoesNotContain("\"inlineCard\"", json);
        Assert.DoesNotContain("Not today.", json, "A check skipped keeps no note.");
    }

    // A preview asks a manual check nothing, so the record it shows says the answer is given at run
    // time: not done, and no finding.
    [TestMethod]
    public void A_previewed_records_line_for_a_manual_check_says_the_answer_is_given_at_run_time()
    {
        RunbookStep[] checks = [Manual("mailbox", "Phishing mailbox")];
        Dictionary<string, StepReport> ended = new()
        {
            ["mailbox"] = Ended("mailbox", StepState.Succeeded, new StepOutcome(Words("Not asked in a preview."), []) { Planned = true }),
        };

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Handover", "2026-12-18", checks, ended);

        Assert.AreEqual((0, 1), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Handover, 2026-12-18",
                "paragraph: **Phishing mailbox**: the answer given at run time.",
                "paragraph: Checks: 1. Findings: 0."),
            Documents.Shape(document));
    }

    // Notes too long to fit together are cut to an even share of half the room, and the record stays
    // within what Jira takes, every check's line whole.
    [TestMethod]
    public void Notes_too_long_to_fit_together_are_cut_to_a_share_and_the_record_stays_within_what_jira_takes()
    {
        RunbookStep[] checks = [.. Enumerable.Range(1, 40).Select(index => Manual($"check{index}", $"Check {index}"))];
        Dictionary<string, StepReport> ended = checks.ToDictionary(
            check => check.Id,
            check => Ended(check.Id, StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Found, string.Join('\n', Enumerable.Repeat(new string('n', 99), 20))))));

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Daily", "2026-12-17", checks, ended);

        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, document.Text.Length);
        Assert.AreEqual((40, 40), (findings, ran));
        string[] lines = document.Text.Split('\n');
        Assert.AreEqual(40, lines.Count(line => line.EndsWith(": found something.", StringComparison.Ordinal)));
        Assert.AreEqual(40, lines.Count(line => line.EndsWith("...", StringComparison.Ordinal)), "Each note is cut once, at its end.");
        Assert.IsGreaterThan(JiraFindings.Longest / 4, lines.Where(line => line.StartsWith('n')).Sum(line => line.Length + 1), "Half the room goes to the notes.");
    }

    // What the checks gave, as reports of each that succeeded: the record says the same either way.
    [TestMethod]
    public void What_the_checks_gave_is_what_became_of_those_that_succeeded()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("events", "Recent events")];
        Dictionary<string, StepOutcome> earlier = new() { ["fixes"] = new StepOutcome(Words("No rows"), [], null) };

        IReadOnlyDictionary<string, StepReport> ended = JiraFindings.Succeeded(earlier);

        Assert.AreEqual("fixes:Succeeded", string.Join(' ', ended.Values.Select(report => $"{report.StepId}:{report.State}")));
        Assert.AreSame(earlier["fixes"], ended["fixes"].Outcome);
        Assert.AreEqual(Json(JiraFindings.Of("Daily", "2026-12-17", checks, earlier).Document), Json(JiraFindings.Of("Daily", "2026-12-17", checks, ended).Document));
    }

    // A comment that says it already is found by its text: the same checks and results give the same
    // document, to the byte.
    [TestMethod]
    public void The_same_checks_and_results_always_give_the_same_document()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("events", "Recent events")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = Long(25),
            ["events"] = new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName", "Owner"], [["pc-01", string.Empty]])),
        };

        AdfDocument first = JiraFindings.Of("Daily", "2026-12-17", checks, earlier).Document;
        AdfDocument second = JiraFindings.Of("Daily", "2026-12-17", checks, earlier).Document;

        Assert.AreEqual(Json(first), Json(second));
        Assert.AreEqual(first.Text, second.Text);
    }

    [TestMethod]
    public void A_record_of_long_values_stays_within_what_jira_takes_and_counts_the_rows_it_could_not_list()
    {
        string[] names = ["Process events", "Network events", "File events"];
        RunbookStep[] checks = [.. names.Select((name, index) => new Check($"check{index}", name))];
        Dictionary<string, StepOutcome> earlier = checks.ToDictionary(check => check.Id, _ => Long(20));

        (AdfDocument document, int findings, int ran) = JiraFindings.Of("Encoded commands", "2026-12-17", checks, earlier);

        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, document.Text.Length);
        Assert.AreEqual((60, 3), (findings, ran));
        Assert.AreEqual("Checks: 3. Findings: 60.", ((AdfParagraph)document.Blocks[^1]).Text);
        Assert.AreSame(document, JiraComments.Checked(document));
        int[] listed = [.. names.Select(name => Listed(document, name))];
        Assert.AreEqual(20, listed[0]);
        Assert.IsTrue(listed[1] is > 0 and < 20, $"{listed[1]} rows of the second check");
        Assert.AreEqual(0, listed[2]);
        Assert.AreEqual($"|and {20 - listed[1]} more|and 20 more", string.Join('|', names.Select(name => More(document, name))));

        // Each value is cut to the longest a record keeps, ending "...".
        AdfTable table = Under(document, "Process events").OfType<AdfTable>().Single();
        Assert.AreEqual(("ProcessCommandLine", JiraRows.LongestValue), (table.Columns[0], table.Rows[0][0].Length));
        Assert.EndsWith("...", table.Rows[0][0]);
    }

    [TestMethod]
    public void Rows_past_twenty_and_rows_with_no_room_are_counted_in_the_one_line()
    {
        RunbookStep[] checks = [new Check("first", "Process events"), new Check("second", "Network events")];
        Dictionary<string, StepOutcome> earlier = new() { ["first"] = Long(20), ["second"] = Long(25) };

        AdfDocument document = JiraFindings.Of("Encoded commands", "2026-12-17", checks, earlier).Document;

        int listed = Listed(document, "Network events");
        Assert.IsTrue(listed is > 0 and < 20, $"{listed} rows of the second check");
        Assert.AreEqual($"and {25 - listed} more", More(document, "Network events"));
    }

    // The text is counted as it reads back: the heading, a line a paragraph, and a line for each cell
    // with something in it. Here the header and the first row take 17 characters, each row after 6,
    // so in 110 there is room for five rows and the text is exactly 110 long; in 109, four.
    [TestMethod]
    [DataRow(110, 5)]
    [DataRow(109, 4)]
    public void Rows_are_listed_while_they_fit_and_the_text_is_never_longer_than_the_room_given(int longest, int rows)
    {
        RunbookStep[] checks = [new Check("fixes", "Fixes")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = new StepOutcome(Words("20 rows"), [], new StepTable(["DeviceName"], [.. Enumerable.Range(0, 20).Select(index => new[] { $"pc-{index:00}" })])),
        };

        AdfDocument document = JiraFindings.Of("Daily", "2026-12-17", checks, earlier, longest).Document;

        Assert.AreEqual(rows, Listed(document, "Fixes"));
        Assert.AreEqual($"and {20 - rows} more", More(document, "Fixes"));
        Assert.AreEqual(rows == 5 ? 110 : 104, document.Text.Length);
    }

    // A row with fewer values than columns is drawn with empty cells, and one with more with its
    // first; a table with no columns can't be drawn, and its rows are counted.
    [TestMethod]
    public void A_row_short_of_values_has_empty_cells_and_rows_with_no_columns_are_counted_not_listed()
    {
        RunbookStep[] checks = [new Check("ragged", "Ragged"), new Check("bare", "Bare")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["ragged"] = new StepOutcome(Words("2 rows"), [], new StepTable(["DeviceName", "Owner"], [["pc-01"], ["pc-02", "Avery Quinn", "extra"]])),
            ["bare"] = new StepOutcome(Words("1 row"), [], new StepTable([], [["pc-03"]])),
        };

        AdfDocument document = JiraFindings.Of("Daily", "2026-12-17", checks, earlier).Document;

        Assert.AreEqual(
            string.Join(
                '\n',
                "heading 3: Daily, 2026-12-17",
                "paragraph: **Ragged**: 2 rows",
                "table: [DeviceName | Owner] / pc-01 | (empty) / pc-02 | Avery Quinn",
                "paragraph: **Bare**: 1 row",
                "paragraph: and 1 more",
                "paragraph: Checks: 2. Findings: 3."),
            Documents.Shape(document));
    }

    // A tenant's value is only ever text: markup in it is not a link, a mention or a table of its own,
    // and its line breaks and control characters are spaces, on one line in one cell.
    [TestMethod]
    public void A_value_is_only_ever_plain_text_in_its_own_cell()
    {
        RunbookStep[] checks = [new Check("odd", "Odd values")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["odd"] = new StepOutcome(Words("1 row"), [], new StepTable(["Value", "Next"], [["[link|https://contoso.example] @Avery\r\n|| h1. *x*\u0007\t{code}", "<b>&amp;</b>"]])),
        };

        AdfDocument document = JiraFindings.Of("Daily", "2026-12-17", checks, earlier).Document;

        Assert.AreEqual(
            "table: [Value | Next] / [link|https://contoso.example] @Avery || h1. *x* {code} | <b>&amp;</b>",
            Documents.Shape(document).Split('\n')[2]);
        Assert.AreSame(document, JiraComments.Checked(document));
    }

    [TestMethod]
    public void A_checks_line_and_the_headings_title_are_cut_and_the_day_stays()
    {
        RunbookStep[] checks = [new Check("wordy", "Wordy check")];
        Dictionary<string, StepOutcome> earlier = new() { ["wordy"] = new StepOutcome(Words(new string('s', 600)), [], null) };

        IReadOnlyList<AdfBlock> blocks = JiraFindings.Of(new string('t', 600), "2026-12-17", checks, earlier).Document.Blocks;

        Assert.AreEqual(new string('t', JiraFindings.LongestLine - 3) + "..., 2026-12-17", ((AdfHeading)blocks[0]).Text);
        AdfParagraph line = (AdfParagraph)blocks[1];
        Assert.HasCount(JiraFindings.LongestLine, line.Text);
        Assert.AreEqual(("Wordy check: " + new string('s', JiraFindings.LongestLine - "Wordy check: ".Length - 3) + "...", "Wordy check".Length), (line.Text, line.Bold));
    }

    // A name longer than a line keeps is cut with it, and as much of it as is kept is bold.
    [TestMethod]
    public void A_name_cut_with_its_line_is_bold_as_far_as_it_goes()
    {
        string name = new('n', 600);
        RunbookStep[] checks = [new Check("wordy", name)];

        AdfParagraph line = (AdfParagraph)JiraFindings.Of("Daily", "2026-12-17", checks, new Dictionary<string, StepOutcome>()).Document.Blocks[1];

        Assert.AreEqual((new string('n', JiraFindings.LongestLine - 3) + "...", JiraFindings.LongestLine - 3), (line.Text, line.Bold));
    }

    [TestMethod]
    public void A_line_of_exactly_the_longest_is_not_cut()
    {
        RunbookStep[] checks = [new Check("wordy", "Wordy check")];
        string summary = new('s', JiraFindings.LongestLine - "Wordy check: ".Length);

        IReadOnlyList<AdfBlock> blocks = JiraFindings.Of("Daily", "2026-12-17", checks, new Dictionary<string, StepOutcome> { ["wordy"] = new StepOutcome(Words(summary), [], null) }).Document.Blocks;

        Assert.AreEqual("Wordy check: " + summary, ((AdfParagraph)blocks[1]).Text);
    }

    [TestMethod]
    public void So_many_checks_that_their_lines_alone_would_not_fit_have_their_lines_cut_to_a_share()
    {
        RunbookStep[] checks = [.. Enumerable.Range(1, 100).Select(index => new Check($"check{index}", $"Check {index}"))];
        Dictionary<string, StepOutcome> earlier = checks.ToDictionary(check => check.Id, _ => new StepOutcome(Words(new string('s', 1000)), [], null));

        (AdfDocument document, _, int ran) = JiraFindings.Of("Daily", "2026-12-17", checks, earlier);

        string[] lines = document.Text.Split('\n');
        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, document.Text.Length);
        Assert.AreEqual(100, ran);
        Assert.HasCount(102, lines);
        Assert.IsTrue(lines[1..^1].All(line => line.EndsWith("...", StringComparison.Ordinal) && line.Length < JiraFindings.LongestLine));
        Assert.AreEqual("Checks: 100. Findings: 0.", lines[^1]);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of(null!, "d", [], new Dictionary<string, StepOutcome>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", null!, new Dictionary<string, StepOutcome>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", [], (IReadOnlyDictionary<string, StepOutcome>)null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", [], (IReadOnlyDictionary<string, StepReport>)null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of(null!, "d", [], new Dictionary<string, StepReport>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", null!, new Dictionary<string, StepReport>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Succeeded(null!));
    }

    // A check's results: rows of three columns, each value far longer than a record keeps.
    private static StepOutcome Long(int rows) => new(
        Words($"{rows} rows"),
        [],
        new StepTable(["ProcessCommandLine", "InitiatingProcessCommandLine", "AdditionalFields"], [.. Enumerable.Range(0, rows).Select(index => new[] { new string((char)('a' + index), 5000), new string('b', 5000), new string('c', 5000) })]));

    // The blocks under a check's line, up to the next check's or the totals: its table, when it lists
    // rows, and the line counting those it doesn't.
    private static AdfBlock[] Under(AdfDocument document, string name)
    {
        AdfBlock[] blocks = [.. document.Blocks];
        int at = Array.FindIndex(blocks, block => block is AdfParagraph { Bold: > 0 } line && line.Text.StartsWith(name + ":", StringComparison.Ordinal));
        Assert.IsGreaterThan(0, at, $"No line for {name}.");
        return [.. blocks.Skip(at + 1).TakeWhile(block => block is AdfTable || (block is AdfParagraph { Bold: 0 } more && more.Text.StartsWith("and ", StringComparison.Ordinal)))];
    }

    // How many rows a check lists.
    private static int Listed(AdfDocument document, string name) => Under(document, name).OfType<AdfTable>().Sum(table => table.Rows.Count);

    // The line counting the rows a check doesn't list; null when it lists them all.
    private static string? More(AdfDocument document, string name) => Under(document, name).OfType<AdfParagraph>().SingleOrDefault()?.Text;

    private static string Json(AdfDocument document) => Encoding.UTF8.GetString(document.Json().Span);

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private static StepReport Ended(string id, StepState state, StepOutcome? outcome = null, Exception? error = null) => new(id, state, outcome, error, TimeSpan.Zero);

    private static ManualStep Manual(string id, string name) => new(id, Words(name), Words("A manual check."), [], "Open the SOC mailbox.");

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
