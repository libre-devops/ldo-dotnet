using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntTableViewModelTests
{
    private static readonly HuntResult Logons = new(
        ["AccountName", "Logons", "LastSeen"],
        [
            ["a.fraser", "41", "2026-12-16T08:44:00Z"],
            ["j.okafor", "9", "2026-12-16T08:22:00Z"],
            ["svc-backup", "", "2026-12-16T02:30:00Z"],
            ["m.lindqvist", "100", "2026-12-15T21:01:00Z"],
        ],
        TimeSpan.Zero);

    [TestMethod]
    public void A_column_of_numbers_sorts_as_numbers_and_a_second_click_turns_it_round()
    {
        HuntTableViewModel table = new(Logons);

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
        HuntTableViewModel table = new(Logons);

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
        HuntTableViewModel table = new(Logons);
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
        HuntResult wide = new(["A", "Command"], [["x", new string('c', 300)]], TimeSpan.Zero);
        HuntTableViewModel table = new(wide);

        Assert.AreEqual((72, 420), (table.Columns[0].Width, table.Columns[1].Width));
        Assert.AreEqual(72 + 420 + 36, table.TotalWidth);
        Assert.AreEqual(new HuntCell("x", 72, 0), table.Rows[0][0]);
        Assert.AreEqual("A Command", string.Join(' ', table.ColumnNames));
        Assert.AreEqual(1, table.Columns[1].Index);
        Assert.AreEqual(74.8, new HuntTableViewModel(Logons).Columns[1].Width, 0.001);
    }

    // Drawn in the zone chosen for times; a filter, a copy and a save take the time as the service gave it.
    [TestMethod]
    public void A_time_is_drawn_in_the_zone_chosen_while_a_filter_or_a_copy_takes_it_as_the_service_gave_it()
    {
        HuntTableViewModel table = new(Logons, TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        HuntCell seen = table.Rows[0][2];

        Assert.AreEqual(("2026-12-16T08:44:00Z", "2026-12-16 10:44:00", "2026-12-16 10:44:00"), (seen.Text, seen.Shown, seen.ToString()));
        Assert.AreEqual("a.fraser", table.Rows[0][0].Shown);
        StringAssert.Contains(table.FilterLine(seen, keep: true), "2026-12-16T08:44:00Z", StringComparison.Ordinal);
        Assert.AreEqual("2026-12-16T08:44:00Z", table.ShownRows[0][2]);
        Assert.AreEqual("2026-12-16 08:44:00", new HuntTableViewModel(Logons).Rows[0][2].Shown, "In UTC when no zone is given.");
    }

    private static string Names(HuntTableViewModel table) => string.Join(' ', table.ShownRows.Select(row => row[0]));

    private static string Ways(HuntTableViewModel table) => string.Join(' ', table.Columns.Select(column => column.Sort));
}
