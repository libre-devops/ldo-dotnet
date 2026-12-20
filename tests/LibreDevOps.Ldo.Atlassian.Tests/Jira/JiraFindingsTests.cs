using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraFindingsTests
{
    [TestMethod]
    public void The_text_has_a_heading_a_line_a_check_its_rows_and_the_totals_as_it_always_had()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("events", "Recent events")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = new StepOutcome(Words("2 rows"), [], new StepTable(["DeviceName", "Missing"], [["pc-01", "3"], ["pc-02", "1"]])),
            ["events"] = new StepOutcome(Words("No rows"), [], null),
        };

        (string text, int findings, int ran) = JiraFindings.Of("Look into a device", "2026-12-17", checks, earlier);

        Assert.AreEqual((2, 2), (findings, ran));
        Assert.AreEqual(
            "Look into a device, 2026-12-17\nMissing fixes: 2 rows\n- DeviceName: pc-01; Missing: 3\n- DeviceName: pc-02; Missing: 1\nRecent events: No rows\nChecks: 2. Findings: 2.",
            text);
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

        (string text, int findings, int ran) = JiraFindings.Of("Look into a device", "2026-12-17", checks, earlier);

        Assert.AreEqual((2, 2), (findings, ran));
        Assert.AreEqual(
            "Look into a device, 2026-12-17\nMissing fixes: 2 rows\n- DeviceName: pc-01; Missing: 3\n- DeviceName: pc-02; Missing: 1\nStale devices: not run.\nRecent events: No rows\nChecks: 2 of 3. Findings: 2.",
            text);
    }

    [TestMethod]
    public void A_record_of_long_values_stays_within_what_jira_takes_and_counts_the_rows_it_could_not_list()
    {
        string[] names = ["Process events", "Network events", "File events"];
        RunbookStep[] checks = [.. names.Select((name, index) => new Check($"check{index}", name))];
        Dictionary<string, StepOutcome> earlier = checks.ToDictionary(check => check.Id, _ => Long(20));

        (string text, int findings, int ran) = JiraFindings.Of("Encoded commands", "2026-12-17", checks, earlier);

        string[] lines = text.Split('\n');
        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, text.Length);
        Assert.AreEqual((60, 3), (findings, ran));
        Assert.AreEqual("Checks: 3. Findings: 60.", lines[^1]);
        Assert.AreEqual(text, JiraComments.Clean(text));
        int[] listed = [.. names.Select(name => Listed(lines, name))];
        Assert.AreEqual(20, listed[0]);
        Assert.IsTrue(listed[1] is > 0 and < 20, $"{listed[1]} rows of the second check");
        Assert.AreEqual(0, listed[2]);
        Assert.AreEqual($"and {20 - listed[1]} more", lines[Array.IndexOf(lines, "Network events: 20 rows") + listed[1] + 1]);
        Assert.AreEqual("and 20 more", lines[Array.IndexOf(lines, "File events: 20 rows") + 1]);
        Assert.AreEqual(text, JiraFindings.Of("Encoded commands", "2026-12-17", checks, earlier).Text);
    }

    [TestMethod]
    public void Rows_past_twenty_and_rows_with_no_room_are_counted_in_the_one_line()
    {
        RunbookStep[] checks = [new Check("first", "Process events"), new Check("second", "Network events")];
        Dictionary<string, StepOutcome> earlier = new() { ["first"] = Long(20), ["second"] = Long(25) };

        string[] lines = JiraFindings.Of("Encoded commands", "2026-12-17", checks, earlier).Text.Split('\n');

        int listed = Listed(lines, "Network events");
        Assert.IsTrue(listed is > 0 and < 20, $"{listed} rows of the second check");
        Assert.AreEqual($"and {25 - listed} more", lines[Array.IndexOf(lines, "Network events: 25 rows") + listed + 1]);
    }

    [TestMethod]
    public void A_checks_line_and_the_headings_title_are_cut_and_the_day_stays()
    {
        RunbookStep[] checks = [new Check("wordy", "Wordy check")];
        Dictionary<string, StepOutcome> earlier = new() { ["wordy"] = new StepOutcome(Words(new string('s', 600)), [], null) };

        string[] lines = JiraFindings.Of(new string('t', 600), "2026-12-17", checks, earlier).Text.Split('\n');

        Assert.AreEqual(new string('t', JiraFindings.LongestLine - 3) + "..., 2026-12-17", lines[0]);
        Assert.HasCount(JiraFindings.LongestLine, lines[1]);
        Assert.AreEqual("Wordy check: " + new string('s', JiraFindings.LongestLine - "Wordy check: ".Length - 3) + "...", lines[1]);
    }

    [TestMethod]
    public void A_line_of_exactly_the_longest_is_not_cut()
    {
        RunbookStep[] checks = [new Check("wordy", "Wordy check")];
        string summary = new('s', JiraFindings.LongestLine - "Wordy check: ".Length);

        string[] lines = JiraFindings.Of("Daily", "2026-12-17", checks, new Dictionary<string, StepOutcome> { ["wordy"] = new StepOutcome(Words(summary), [], null) }).Text.Split('\n');

        Assert.AreEqual("Wordy check: " + summary, lines[1]);
    }

    [TestMethod]
    public void So_many_checks_that_their_lines_alone_would_not_fit_have_their_lines_cut_to_a_share()
    {
        RunbookStep[] checks = [.. Enumerable.Range(1, 100).Select(index => new Check($"check{index}", $"Check {index}"))];
        Dictionary<string, StepOutcome> earlier = checks.ToDictionary(check => check.Id, _ => new StepOutcome(Words(new string('s', 1000)), [], null));

        (string text, _, int ran) = JiraFindings.Of("Daily", "2026-12-17", checks, earlier);

        string[] lines = text.Split('\n');
        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, text.Length);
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
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", [], null!));
    }

    // A check's results: rows of three columns, each value far longer than a record keeps.
    private static StepOutcome Long(int rows) => new(
        Words($"{rows} rows"),
        [],
        new StepTable(["ProcessCommandLine", "InitiatingProcessCommandLine", "AdditionalFields"], [.. Enumerable.Range(0, rows).Select(index => new[] { new string((char)('a' + index), 5000), new string('b', 5000), new string('c', 5000) })]));

    // How many rows a check lists: the lines after its own that start with a dash.
    private static int Listed(string[] lines, string name) =>
        lines.Skip(Array.FindIndex(lines, line => line.StartsWith(name + ":", StringComparison.Ordinal)) + 1).TakeWhile(line => line.StartsWith("- ", StringComparison.Ordinal)).Count();

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
