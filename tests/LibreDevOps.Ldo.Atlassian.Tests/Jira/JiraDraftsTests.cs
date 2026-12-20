using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraDraftsTests
{
    // A heading and a paragraph are a line each, a check's name without its bold, and a table is a
    // line for each row, each value named by its column, the way the Hunting page's comment lists rows.
    [TestMethod]
    public void A_document_is_a_line_for_each_heading_paragraph_and_row()
    {
        AdfDocument document = new(
        [
            new AdfHeading("Look into a device, 2026-12-16", 3),
            new AdfParagraph("Missing fixes: 2 rows", bold: "Missing fixes".Length),
            new AdfTable(["DeviceName", "KB"], [["pc-01", "KB5034441"], ["pc-02", string.Empty]]),
            new AdfParagraph("Checks: 1. Findings: 2."),
        ]);

        Assert.AreEqual(
            "Look into a device, 2026-12-16\nMissing fixes: 2 rows\n- DeviceName: pc-01; KB: KB5034441\n- DeviceName: pc-02; KB: \nChecks: 1. Findings: 2.",
            JiraDrafts.Text(document));
    }

    // A value with line breaks in it stays on its row's line, as it is in the table's cell.
    [TestMethod]
    public void A_value_with_line_breaks_stays_on_its_rows_line() =>
        Assert.AreEqual("- Command: whoami /all", JiraDrafts.Text(new AdfDocument([new AdfTable(["Command"], [["whoami\r\n/all"]])])));

    [TestMethod]
    public void A_document_with_nothing_in_it_is_empty() => Assert.AreEqual(string.Empty, JiraDrafts.Text(AdfDocument.Empty));

    [TestMethod]
    public void It_takes_no_null() => Assert.ThrowsExactly<ArgumentNullException>(() => JiraDrafts.Text(null!));
}
