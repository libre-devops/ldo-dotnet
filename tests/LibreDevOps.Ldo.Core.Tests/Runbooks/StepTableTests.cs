using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Tests.Runbooks;

[TestClass]
public sealed class StepTableTests
{
    private static readonly TextEntry Portal = new("test.table.portal", "Defender", kind: TextKind.Label);
    private static readonly Uri Incident = new("https://security.microsoft.com/incidents/7");

    // A row's page is the step's own, one for each row or none, and only an address a browser may
    // be given safely.
    [TestMethod]
    public void A_table_leads_each_row_to_a_page_or_none_and_refuses_any_other_count_or_an_unsafe_address()
    {
        StepTable table = new(["Id"], [["7"], ["8"]]) { Links = [Incident, null], LinksTo = Portal.With() };

        Assert.AreEqual((Incident, null), (table.Links[0], table.Links[1]));
        Assert.AreEqual("Defender", table.LinksTo?.ToString());
        Assert.IsEmpty(new StepTable(["Id"], [["7"]]).Links);
        Assert.IsEmpty(new StepTable(["Id"], [["7"]]) { Links = [] }.Links);
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Id"], [["7"], ["8"]]) { Links = [Incident] });
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Id"], [["7"]]) { Links = [new Uri("http://security.microsoft.com/incidents/7")] });
        Assert.ThrowsExactly<ArgumentNullException>(() => new StepTable(["Id"], [["7"]]) { Links = null! });
    }

    // A column may hold a list in each cell, such as an incident's devices: the cell is what is
    // shown, and the items, kept apart, are what a later step is given, so one with a comma in it
    // stays whole. Any other column gives its cells.
    [TestMethod]
    public void A_list_column_gives_each_item_apart_and_any_other_column_its_cells()
    {
        StepTable table = new(["Id", "Devices"], [["7", "web01, web02"], ["8", ""], ["9", "Quinn, Avery"], ["10"]])
        {
            Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["Devices"] = [["web01", "web02"], [], ["Quinn, Avery", ""], []] },
        };
        StepTable plain = new(["Id", "Devices"], [["7", "web01, web02"], ["8", ""], ["9"]]);

        Assert.AreEqual("web01|web02|Quinn, Avery", string.Join('|', table.Values(1)));
        Assert.AreEqual("7|8|9|10", string.Join('|', table.Values(0)));
        Assert.AreEqual("web01, web02", string.Join('|', plain.Values(1)));
        Assert.AreEqual(", ", StepTable.ListSeparator);
        Assert.IsEmpty(plain.Lists);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => table.Values(2));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => table.Values(-1));
    }

    [TestMethod]
    public void A_list_is_one_of_the_tables_columns_with_a_list_for_each_row()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Id"], [["7"]]) { Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["Devices"] = [[]] } });
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Devices"], [["a"], ["b"]]) { Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["Devices"] = [["a"]] } });
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Devices"], [["a"]]) { Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["Devices"] = [null!] } });
        Assert.ThrowsExactly<ArgumentException>(() => new StepTable(["Devices"], [["a"]]) { Lists = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["devices"] = [["a"]] } });
        Assert.ThrowsExactly<ArgumentNullException>(() => new StepTable(["Id"], [["7"]]) { Lists = null! });
    }
}
