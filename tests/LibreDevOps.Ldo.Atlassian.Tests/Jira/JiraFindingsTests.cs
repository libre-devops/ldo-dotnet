using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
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

    // A line a check, in order, for what became of each. A failure is told in the app's own words for
    // it, on one line: never an exception's own text. Only the checks that succeeded are counted,
    // and the rows of one that read only in part are listed under a line that says so.
    [TestMethod]
    public void Each_check_says_what_became_of_it_and_only_those_that_succeeded_are_counted()
    {
        RunbookStep[] checks =
        [
            new Check("fixes", "Missing fixes"), new Check("partial", "Sign-ins"), new Check("broken", "Process events"), new Check("refused", "Alerts"),
            new Check("stopped", "Incidents"), new Check("skipped", "Devices"), new Check("off", "Expiry"), new Check("quiet", "Approvals"), new Check("missing", "Posture"),
        ];
        Dictionary<string, StepReport> ended = new()
        {
            ["fixes"] = Ended("fixes", StepState.Succeeded, new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-01"]]))),
            ["partial"] = Ended("partial", StepState.Succeeded, new StepOutcome(Words("2 rows"), [], new StepTable(["User"], [["avery"], ["sam"]]), Incomplete: true)),
            ["broken"] = Ended("broken", StepState.Failed, error: new InvalidOperationException("secret-value\nat Some.Method()")),
            ["refused"] = Ended("refused", StepState.Failed, error: new ApiException(Words("The service refused\nthe request (403).")) { Api = "Jira" }),
            ["stopped"] = Ended("stopped", StepState.Stopped),
            ["skipped"] = Ended("skipped", StepState.Skipped),
            ["off"] = Ended("off", StepState.TurnedOff),
            ["quiet"] = Ended("quiet", StepState.NotNeeded),
        };

        (string text, int findings, int ran) = JiraFindings.Of("Daily checks", "2026-12-17", checks, ended);

        Assert.AreEqual((3, 2), (findings, ran));
        Assert.AreEqual(
            string.Join(
                '\n',
                "Daily checks, 2026-12-17",
                "Missing fixes: 1 row",
                "- DeviceName: pc-01",
                "Sign-ins: partial results. 2 rows",
                "- User: avery",
                "- User: sam",
                "Process events: failed. Unexpected error (InvalidOperationException).",
                "Alerts: failed. The service refused the request (403).",
                "Incidents: cancelled.",
                "Devices: skipped because an earlier step didn't succeed.",
                "Expiry: disabled on this device.",
                "Approvals: condition not met.",
                "Posture: not run.",
                "Checks: 2 of 9. Findings: 3."),
            text);
        Assert.DoesNotContain("secret-value", text);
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
        Assert.AreEqual(JiraFindings.Of("Daily", "2026-12-17", checks, earlier), JiraFindings.Of("Daily", "2026-12-17", checks, ended));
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

    // How many rows a check lists: the lines after its own that start with a dash.
    private static int Listed(string[] lines, string name) =>
        lines.Skip(Array.FindIndex(lines, line => line.StartsWith(name + ":", StringComparison.Ordinal)) + 1).TakeWhile(line => line.StartsWith("- ", StringComparison.Ordinal)).Count();

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private static StepReport Ended(string id, StepState state, StepOutcome? outcome = null, Exception? error = null) => new(id, state, outcome, error, TimeSpan.Zero);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
