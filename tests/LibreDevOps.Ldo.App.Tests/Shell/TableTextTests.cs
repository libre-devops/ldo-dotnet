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
}
