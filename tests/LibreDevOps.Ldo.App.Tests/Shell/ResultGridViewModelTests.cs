using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class ResultGridViewModelTests
{
    private static readonly string[] Columns = ["AccountName", "Logons", "LastSeen"];

    private static readonly string[][] Logons =
    [
        ["a.fraser", "41", "2026-12-16T08:44:00Z"],
        ["j.okafor", "9", "2026-12-16T08:22:00Z"],
        ["svc-backup", "", "2026-12-16T02:30:00Z"],
        ["m.lindqvist", "100", "2026-12-15T21:01:00Z"],
    ];

    private static readonly Uri[] Pages = [.. Enumerable.Range(1, 4).Select(id => new Uri($"https://security.microsoft.com/incidents/{id}"))];

    [TestMethod]
    public void A_column_of_numbers_sorts_as_numbers_and_a_second_click_turns_it_round()
    {
        ResultGridViewModel table = new(Columns, Logons);

        table.SortByCommand.Execute(table.Columns[1]);
        Assert.AreEqual("svc-backup j.okafor a.fraser m.lindqvist", Names(table));
        Assert.AreEqual("None Up None", Ways(table));

        table.SortByCommand.Execute(table.Columns[1]);
        Assert.AreEqual("m.lindqvist a.fraser j.okafor svc-backup", Names(table));
        Assert.AreEqual("None Down None", Ways(table));
        SpokenLines.AssertEachSaysWhatItIs(table);
    }

    [TestMethod]
    public void A_column_of_text_sorts_ignoring_case_and_sorting_another_column_clears_the_first()
    {
        ResultGridViewModel table = new(Columns, Logons);

        table.SortByCommand.Execute(table.Columns[1]);
        table.SortByCommand.Execute(table.Columns[2]);
        Assert.AreEqual("m.lindqvist svc-backup j.okafor a.fraser", Names(table));
        Assert.AreEqual("None None Up", Ways(table));

        table.SortByCommand.Execute(null);
        table.SortByCommand.Execute(table.Columns[0]);
        Assert.AreEqual("a.fraser j.okafor m.lindqvist svc-backup", Names(table));
    }

    [TestMethod]
    public void Find_keeps_the_rows_holding_every_word_in_any_cell_and_says_how_many()
    {
        ResultGridViewModel table = new(Columns, Logons);
        Assert.AreEqual((4, string.Empty), (table.Rows.Count, table.ShownText));

        table.Find = "2026-12-16 A";
        Assert.AreEqual(("a.fraser j.okafor svc-backup", "3 of 4 rows shown"), (Names(table), table.ShownText));

        table.SortByCommand.Execute(table.Columns[0]);
        table.Find = "FRASER";
        Assert.AreEqual(("a.fraser", "1 of 4 rows shown"), (Names(table), table.ShownText));

        table.Find = "nobody";
        Assert.AreEqual((0, "0 of 4 rows shown"), (table.Rows.Count, table.ShownText));
    }

    [TestMethod]
    public void Each_column_is_as_wide_as_its_longest_text_within_bounds_and_each_cell_carries_its_width()
    {
        ResultGridViewModel table = new(["A", "Command"], [["x", new string('c', 300)]]);

        Assert.AreEqual((72, 420), (table.Columns[0].Width, table.Columns[1].Width));
        Assert.AreEqual(72 + 420 + 36, table.TotalWidth);
        ResultCell cell = table.Rows[0].Cells[0];
        Assert.AreEqual(("x", 72.0, 0, "x", "A: x", null), (cell.Text, cell.Width, cell.Column, cell.Shown, cell.Spoken, cell.Link));
        Assert.AreEqual("A Command", string.Join(' ', table.ColumnNames));
        Assert.AreEqual(1, table.Columns[1].Index);
        Assert.AreEqual(74.8, new ResultGridViewModel(Columns, Logons).Columns[1].Width, 0.001);
    }

    // A step may give a row short of a value: it is drawn empty, and sorts as nothing.
    [TestMethod]
    public void A_row_short_of_a_value_is_drawn_with_an_empty_cell()
    {
        ResultGridViewModel table = new(["Device", "Seen"], [["web01"], ["web02", "today"]]);

        table.SortByCommand.Execute(table.Columns[1]);

        Assert.AreEqual("web01 web02", Names(table));
        Assert.AreEqual(("Seen: ", 2), (table.Rows[0].Cells[1].Spoken, table.Rows[0].Cells.Count));
    }

    // Drawn in the zone chosen for times; a copy or a save takes the time as the service gave it.
    [TestMethod]
    public void A_time_is_drawn_in_the_zone_chosen_while_a_copy_takes_it_as_the_service_gave_it()
    {
        ResultGridViewModel table = new(Columns, Logons, TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        ResultCell seen = table.Rows[0].Cells[2];

        Assert.AreEqual(("2026-12-16T08:44:00Z", "2026-12-16 10:44:00", "2026-12-16 10:44:00"), (seen.Text, seen.Shown, seen.ToString()));
        Assert.AreEqual("LastSeen: 2026-12-16 10:44:00", seen.Spoken);
        Assert.AreEqual("a.fraser", table.Rows[0].Cells[0].Shown);
        Assert.AreEqual("2026-12-16T08:44:00Z", table.ShownRows[0][2]);
        Assert.AreEqual("2026-12-16 08:44:00", new ResultGridViewModel(Columns, Logons).Rows[0].Cells[2].Shown, "In UTC when no zone is given.");
        Assert.AreEqual("AccountName: a.fraser, Logons: 41, LastSeen: 2026-12-16 10:44:00", table.Rows[0].ToString());
    }

    // A runbook's step draws its first rows; the find box and the sort work on every row, and a
    // copy or a save takes every row shown.
    [TestMethod]
    public void A_table_that_draws_only_its_first_rows_says_so_and_still_finds_and_sorts_every_row()
    {
        ResultGridViewModel table = new(Columns, Logons, mostDrawn: 2);

        Assert.AreEqual(("a.fraser j.okafor", 4), (Drawn(table), table.ShownRows.Count));
        Assert.AreEqual(AppTexts.ResultsFirst.Format(new TextValue("shown", 2), new TextValue("count", 4)), table.MoreRowsText);

        table.SortByCommand.Execute(table.Columns[1]);
        Assert.AreEqual("svc-backup j.okafor", Drawn(table));

        table.Find = "a.fraser";
        Assert.AreEqual(("a.fraser", string.Empty), (Drawn(table), table.MoreRowsText));
        Assert.IsEmpty(new ResultGridViewModel(Columns, Logons).MoreRowsText, "Every row is drawn when no limit is given.");
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ResultGridViewModel(Columns, Logons, mostDrawn: -1));
    }

    // A row's page is the step's, carried by each of its cells; the cell's text never becomes one.
    [TestMethod]
    public void Each_row_carries_the_page_the_step_built_for_it_through_sorting_and_finding()
    {
        ResultGridViewModel table = new(Columns, Logons, links: [Pages[0], null, Pages[2], Pages[3]]) { LinksTo = "Defender" };

        Assert.IsTrue(table.HasLinks);
        Assert.AreEqual(Pages[0], table.Rows[0].Link);
        Assert.AreEqual(Pages[0], table.Rows[0].Cells[1].Link);
        Assert.IsNull(table.Rows[1].Cells[0].Link);

        table.SortByCommand.Execute(table.Columns[1]);
        Assert.AreEqual(("svc-backup", Pages[2]), (table.Rows[0].Cells[0].Text, table.Rows[0].Cells[0].Link));
        table.Find = "lindqvist";
        Assert.AreEqual(Pages[3], table.Rows.Single().Link);

        Assert.AreEqual(("Open in Defender", "Open in Defender (opens in browser)"), (table.OpenText, table.OpenName));
        Assert.AreEqual(AppTexts.ResultsOpenRow.Format(), new ResultGridViewModel(Columns, Logons, links: Pages).OpenText);
    }

    [TestMethod]
    public void A_cells_text_is_never_a_link_and_an_address_that_is_not_https_is_left_out()
    {
        ResultGridViewModel table = new(["Url"], [["https://evil.example/"], ["https://contoso.example/"]], links: [new Uri("http://security.microsoft.com/incidents/1"), null]);

        Assert.IsFalse(table.HasLinks);
        Assert.IsTrue(table.Rows.All(row => row.Link is null && row.Cells.All(cell => cell.Link is null)));
        Assert.IsFalse(new ResultGridViewModel(Columns, Logons).HasLinks);
        Assert.IsFalse(new ResultGridViewModel(Columns, Logons, links: []).HasLinks);
        Assert.ThrowsExactly<ArgumentException>(() => new ResultGridViewModel(Columns, Logons, links: [Pages[0]]));
    }

    // A click on a cell, or the keyboard's focus on it, chooses its row: the one the button beside
    // the table opens. A new sort or find draws new rows, so none is chosen, and a table whose rows
    // lead nowhere, such as the Hunting page's, has none to choose.
    [TestMethod]
    public void Choosing_a_cell_chooses_its_row_and_a_new_sort_or_find_chooses_none()
    {
        ResultGridViewModel plain = new(Columns, Logons);
        plain.Choose(plain.Rows[0].Cells[0]);
        Assert.IsNull(plain.Chosen);
        Assert.IsFalse(plain.Rows.Any(row => row.IsChosen));

        ResultGridViewModel table = new(Columns, Logons, links: Pages);
        ResultCell cell = table.Rows[2].Cells[1];

        table.Choose(cell);
        Assert.AreSame(cell, table.Chosen);
        Assert.AreEqual("False False True False", string.Join(' ', table.Rows.Select(row => row.IsChosen)));

        table.Choose(new ResultCell("svc-backup", 72, 0));
        Assert.IsNull(table.Chosen, "A cell not drawn chooses nothing.");
        Assert.IsFalse(table.Rows.Any(row => row.IsChosen));

        table.Choose(cell);
        table.SortByCommand.Execute(table.Columns[0]);
        Assert.IsNull(table.Chosen);
        table.Choose(table.Rows[0].Cells[0]);
        table.Find = "o";
        Assert.IsNull(table.Chosen);
        table.Choose(null);
        Assert.IsNull(table.Chosen);
    }

    private static string Names(ResultGridViewModel table) => string.Join(' ', table.ShownRows.Select(row => row[0]));

    private static string Drawn(ResultGridViewModel table) => string.Join(' ', table.Rows.Select(row => row.Cells[0].Text));

    private static string Ways(ResultGridViewModel table) => string.Join(' ', table.Columns.Select(column => column.Sort));
}
