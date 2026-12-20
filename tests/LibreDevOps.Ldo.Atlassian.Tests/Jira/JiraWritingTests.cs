using System.Globalization;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraWritingTests
{
    private static readonly RunbookStep[] Checks = [new Check("fixes", "Missing fixes")];
    private static readonly IReadOnlyDictionary<string, StepReport> Earlier = JiraFindings.Succeeded(new Dictionary<string, StepOutcome> { ["fixes"] = new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-01"]])) });

    [TestMethod]
    [DataRow("Investigate pc-01", true)]
    [DataRow(" ", false)]
    [DataRow("", false)]
    [DataRow("two\nlines", false)]
    [DataRow("a\ttab", false)]
    public void A_summary_is_one_line_with_something_in_it(string summary, bool taken) =>
        Assert.AreEqual(taken, JiraWriting.IsSummary(summary));

    [TestMethod]
    public void A_summary_is_up_to_255_characters_and_null_is_none()
    {
        Assert.IsTrue(JiraWriting.IsSummary(new string('s', JiraNewIssues.LongestSummary)));
        Assert.IsFalse(JiraWriting.IsSummary(new string('s', JiraNewIssues.LongestSummary + 1)));
        Assert.IsFalse(JiraWriting.IsSummary(null));
    }

    [TestMethod]
    [DataRow("Line one\r\nLine two\n\tindented", true)]
    [DataRow("", true)]
    [DataRow("bell\u0007", false)]
    [DataRow("escape\u001b[31m", false)]
    public void Text_takes_lines_and_tabs_and_no_other_control_characters(string text, bool taken) =>
        Assert.AreEqual(taken, JiraWriting.IsText(text));

    [TestMethod]
    public void Text_is_up_to_10000_characters_and_null_is_none()
    {
        Assert.IsTrue(JiraWriting.IsText(new string('t', JiraWriting.LongestText)));
        Assert.IsFalse(JiraWriting.IsText(new string('t', JiraWriting.LongestText + 1)));
        Assert.IsFalse(JiraWriting.IsText(null));
    }

    [TestMethod]
    public void The_written_text_goes_above_the_check_results_a_paragraph_a_line()
    {
        (AdfDocument document, int findings, int ran) = JiraWriting.Compose("Review the results.\n\n  Then patch.  ", results: true, "Look into a device", "2026-12-16", Checks, Earlier);

        Assert.AreEqual(
            string.Join(
                '\n',
                "paragraph: Review the results.",
                "paragraph: Then patch.",
                "heading 3: Look into a device, 2026-12-16",
                "paragraph: **Missing fixes**: 1 row",
                "table: [DeviceName] / pc-01",
                "paragraph: Checks: 1. Findings: 1."),
            Documents.Shape(document));
        Assert.AreEqual("Review the results.\nThen patch.\nLook into a device, 2026-12-16\nMissing fixes: 1 row\nDeviceName\npc-01\nChecks: 1. Findings: 1.", document.Text);
        Assert.AreEqual((1, 1), (findings, ran));
    }

    [TestMethod]
    public void Without_the_results_the_text_is_what_was_written_and_the_counts_are_still_given()
    {
        (AdfDocument document, int findings, int ran) = JiraWriting.Compose("Review the results.", results: false, "Look into a device", "2026-12-16", Checks, Earlier);

        Assert.AreEqual(("paragraph: Review the results.", 1, 1), (Documents.Shape(document), findings, ran));
    }

    [TestMethod]
    public void With_nothing_written_the_text_is_the_results_alone()
    {
        (AdfDocument document, _, _) = JiraWriting.Compose(" \n ", results: true, "Look into a device", "2026-12-16", Checks, Earlier);

        Assert.AreEqual("Look into a device, 2026-12-16\nMissing fixes: 1 row\nDeviceName\npc-01\nChecks: 1. Findings: 1.", document.Text);
    }

    [TestMethod]
    public void With_nothing_written_and_no_results_there_is_nothing_to_send()
    {
        (AdfDocument document, _, _) = JiraWriting.Compose(string.Empty, results: false, "Look into a device", "2026-12-16", Checks, Earlier);

        Assert.AreEqual((string.Empty, 0), (document.Text, document.Blocks.Count));
    }

    // A value filled in at run can take the text past what Jira takes: it is cut, and the results still fit with it.
    [TestMethod]
    public void Long_written_text_is_cut_and_the_results_still_fit_after_it()
    {
        string own = new('w', JiraWriting.LongestText + 500);

        (AdfDocument document, _, _) = JiraWriting.Compose(own, results: true, "Look into a device", "2026-12-16", Checks, Earlier);

        Assert.StartsWith(new string('w', JiraWriting.LongestText - 3) + "...\n", document.Text);
        Assert.EndsWith("Checks: 1. Findings: 1.", document.Text);
        Assert.IsLessThanOrEqualTo(JiraFindings.Longest, document.Text.Length);
    }

    // Today where the person is, by the clock's time zone, around its midnight: east of UTC a run
    // just after midnight is dated that day, not the UTC day before; west of it, a run just before
    // midnight is dated that day, not the UTC day after.
    [TestMethod]
    [DataRow(10, "2026-12-16T14:30:00Z", "2026-12-17")]
    [DataRow(10, "2026-12-16T13:59:00Z", "2026-12-16")]
    [DataRow(-8, "2026-12-17T07:30:00Z", "2026-12-16")]
    [DataRow(-8, "2026-12-17T08:00:00Z", "2026-12-17")]
    public void The_day_is_today_in_the_clocks_time_zone(int hours, string utc, string day)
    {
        FakeTimeProvider clock = new(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("made-up", TimeSpan.FromHours(hours), "made-up", "made-up"));

        Assert.AreEqual(day, JiraWriting.Today(clock));
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraWriting.Compose(null!, true, "h", "2026-12-16", Checks, Earlier));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraWriting.Today(null!));
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
