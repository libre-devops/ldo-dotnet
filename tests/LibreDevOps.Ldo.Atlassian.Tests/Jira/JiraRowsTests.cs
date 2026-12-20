using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraRowsTests
{
    [TestMethod]
    public void A_row_is_each_columns_name_and_value_on_one_line() =>
        Assert.AreEqual("- DeviceName: pc-01 with a break; Missing: 31", JiraRows.Line(["DeviceName", "Missing"], ["pc-01\r\nwith\ta break ", "31"]));

    [TestMethod]
    public void A_value_of_300_characters_is_kept_whole_and_one_of_301_is_cut()
    {
        Assert.AreEqual("- Command: " + new string('a', 300), JiraRows.Line(["Command"], [new string('a', 300)]));
        Assert.AreEqual("- Command: " + new string('a', 297) + "...; Id: 7", JiraRows.Line(["Command", "Id"], [new string('a', 301), "7"]));
    }

    [TestMethod]
    public void A_value_is_measured_once_its_line_breaks_are_made_spaces()
    {
        string half = new('a', 150);

        Assert.AreEqual($"- Command: {half} {half[1..]}", JiraRows.Line(["Command"], [$"{half}\r\n{half[1..]}"]));
    }

    // A table's cell holds a value as a row's line does: on one line, trimmed, cut past 300.
    [TestMethod]
    public void A_cell_is_a_value_on_one_line_trimmed_and_cut_as_in_a_line()
    {
        Assert.AreEqual("pc-01 with a break", JiraRows.Cell(" pc-01\r\nwith\ta break\u0007 "));
        Assert.AreEqual(new string('a', 300), JiraRows.Cell(new string('a', 300)));
        Assert.AreEqual(new string('a', 297) + "...", JiraRows.Cell(new string('a', 301)));
        Assert.AreEqual(string.Empty, JiraRows.Cell(" \r\n\t "));
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraRows.Line(null!, []));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraRows.Line([], null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraRows.Cell(null!));
    }
}
