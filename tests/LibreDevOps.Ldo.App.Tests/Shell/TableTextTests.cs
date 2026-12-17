using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class TableTextTests
{
    private static readonly string[] Columns = ["DeviceName", "ProcessCommandLine"];

    [TestMethod]
    public void Tab_separated_text_has_the_column_names_first_and_keeps_each_cell_on_its_line()
    {
        string[][] rows = [["web01", "cmd.exe /c\twhoami\r\nnext"], ["web02", string.Empty]];

        Assert.AreEqual("DeviceName\tProcessCommandLine\nweb01\tcmd.exe /c whoami  next\nweb02\t".ReplaceLineEndings(), TableText.Tsv(Columns, rows));
    }

    [TestMethod]
    [DataRow("plain", "plain")]
    [DataRow("a,b", "\"a,b\"")]
    [DataRow("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [DataRow("two\nlines", "\"two\nlines\"")]
    [DataRow("=HYPERLINK(\"http://x\")", "\"'=HYPERLINK(\"\"http://x\"\")\"")]
    [DataRow("+1", "'+1")]
    [DataRow("-cmd", "'-cmd")]
    [DataRow("@SUM(A1)", "'@SUM(A1)")]
    [DataRow("\tx", "'\tx")]
    [DataRow("a=b", "a=b")]
    [DataRow("", "")]
    public void A_csv_cell_is_quoted_when_it_must_be_and_never_read_as_a_formula(string cell, string written) =>
        Assert.AreEqual($"Value\r\n{written}\r\n", TableText.Csv(["Value"], [[cell]]));

    [TestMethod]
    public void Csv_has_the_column_names_first_and_ends_every_line_with_cr_lf()
    {
        string[][] rows = [["web01", "a"], ["web02", "b"]];

        Assert.AreEqual("DeviceName,ProcessCommandLine\r\nweb01,a\r\nweb02,b\r\n", TableText.Csv(Columns, rows));
        Assert.AreEqual("DeviceName,ProcessCommandLine\r\n", TableText.Csv(Columns, []));
    }

    [TestMethod]
    public void A_markdown_table_has_the_column_names_a_line_under_them_and_a_line_for_each_row()
    {
        IReadOnlyList<string>[] rows = [["web01", "a | b"], ["web02", "two\nlines"]];

        Assert.AreEqual(
            "| DeviceName | ProcessCommandLine |\n| --- | --- |\n| web01 | a \\| b |\n| web02 | two lines |\n",
            TableText.Markdown(Columns, rows).ReplaceLineEndings("\n"));
        Assert.AreEqual("| DeviceName | ProcessCommandLine |\n| --- | --- |\n", TableText.Markdown(Columns, []).ReplaceLineEndings("\n"));
    }

    // A value from a tenant reads as itself: never a link, HTML, emphasis or a new cell, nor a
    // heading or a list where it starts a line.
    [TestMethod]
    [DataRow("web01.contoso.com", "web01.contoso.com")]
    [DataRow("<img src=x>", "\\<img src=x\\>")]
    [DataRow("[click](https://example.com)", "\\[click\\](https://example.com)")]
    [DataRow("a_b *c* `d` ~e~ & | \\", "a\\_b \\*c\\* \\`d\\` \\~e\\~ \\& \\| \\\\")]
    [DataRow("# heading", "\\# heading")]
    [DataRow("- item - not", "\\- item - not")]
    [DataRow("+ item", "\\+ item")]
    [DataRow("== rule", "\\== rule")]
    [DataRow("12. item 3.", "12\\. item 3.")]
    [DataRow("1) item", "1\\) item")]
    [DataRow("2026 started", "2026 started")]
    [DataRow("line\r\nbreak\ttab", "line  break tab")]
    public void Markdown_safe_text_escapes_what_markdown_would_act_on(string text, string safe) =>
        Assert.AreEqual(safe, TableText.MarkdownSafe(text));
}
