using System.Text;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class AdfTableTests
{
    // An empty value is a cell holding a paragraph with nothing in it: Jira refuses an empty text
    // node, and a cell with no paragraph.
    [TestMethod]
    public void A_table_is_a_header_row_of_its_columns_over_a_row_each_and_an_empty_value_is_an_empty_paragraph()
    {
        AdfDocument document = new([new AdfTable(["DeviceName", "Owner"], [["pc-01", string.Empty]])]);

        Assert.AreEqual(
            string.Concat(
                """{"type":"doc","version":1,"content":[{"type":"table","attrs":{"isNumberColumnEnabled":false,"layout":"default"},"content":[""",
                """{"type":"tableRow","content":[{"type":"tableHeader","content":[{"type":"paragraph","content":[{"type":"text","text":"DeviceName"}]}]},{"type":"tableHeader","content":[{"type":"paragraph","content":[{"type":"text","text":"Owner"}]}]}]},""",
                """{"type":"tableRow","content":[{"type":"tableCell","content":[{"type":"paragraph","content":[{"type":"text","text":"pc-01"}]}]},{"type":"tableCell","content":[{"type":"paragraph","content":[]}]}]}""",
                """]}]}"""),
            Encoding.UTF8.GetString(document.Json().Span));
        Assert.AreEqual("DeviceName\nOwner\npc-01", document.Text);
    }

    [TestMethod]
    public void A_table_with_no_rows_is_its_header_row()
    {
        AdfDocument document = new([new AdfTable(["DeviceName"], [])]);

        Assert.AreEqual("table: [DeviceName]", Documents.Shape(document));
    }

    // The rows are copied when it is made: a list changed afterwards changes nothing sent.
    [TestMethod]
    public void It_keeps_its_own_copy_of_the_columns_and_rows()
    {
        List<string> columns = ["DeviceName"];
        string[] row = ["pc-01"];
        List<IReadOnlyList<string>> rows = [row];
        AdfTable table = new(columns, rows);

        columns[0] = "Changed";
        row[0] = "changed";
        rows.Clear();

        Assert.AreEqual(("DeviceName", 1, "pc-01"), (table.Columns[0], table.Rows.Count, table.Rows[0][0]));
    }

    [TestMethod]
    public void A_table_without_a_column_or_with_a_row_that_has_not_one_value_a_column_is_refused()
    {
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable([], []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable([null!], []));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable(["A", "B"], [["only one"]]));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable(["A"], [["one", "two"]]));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable(["A"], [[null!]]));
        _ = Assert.ThrowsExactly<ArgumentException>(() => new AdfTable(["A"], [null!]));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new AdfTable(null!, []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new AdfTable(["A"], null!));
    }
}
