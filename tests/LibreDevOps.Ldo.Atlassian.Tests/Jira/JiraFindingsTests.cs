using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraFindingsTests
{
    [TestMethod]
    public void The_text_has_a_heading_a_line_a_check_that_ran_its_rows_and_the_totals()
    {
        RunbookStep[] checks = [new Check("fixes", "Missing fixes"), new Check("events", "Recent events"), new Check("skipped", "Not run")];
        Dictionary<string, StepOutcome> earlier = new()
        {
            ["fixes"] = new StepOutcome(Words("2 rows"), [], new StepTable(["DeviceName", "Missing"], [["pc-01", "3"], ["pc-02", "1"]])),
            ["events"] = new StepOutcome(Words("No rows"), [], null),
        };

        (string text, int findings) = JiraFindings.Of("Look into a device", "2026-12-17", checks, earlier);

        Assert.AreEqual(2, findings);
        Assert.AreEqual(
            "Look into a device, 2026-12-17\nMissing fixes: 2 rows\n- DeviceName: pc-01; Missing: 3\n- DeviceName: pc-02; Missing: 1\nRecent events: No rows\nChecks: 3. Findings: 2.",
            text);
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", null!, new Dictionary<string, StepOutcome>()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraFindings.Of("t", "d", [], null!));
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
