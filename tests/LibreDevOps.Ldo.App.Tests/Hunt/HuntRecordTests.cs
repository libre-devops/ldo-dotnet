using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntRecordTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 23, 59, 0, TimeSpan.FromHours(-5));

    [TestMethod]
    public void The_first_twenty_rows_shown_are_listed_and_the_rest_counted_with_the_window_and_the_query()
    {
        HuntResult result = new(["Device", "Note"], [.. Enumerable.Range(1, 25).Select(row => new[] { $"dev-{row:00}", "line\nbreak" })], TimeSpan.Zero);
        ResultGridViewModel table = new(result.Columns, result.Rows);

        string[] lines = HuntRecord.Text(Now, "Devices\n\n  | take 25  \n", HuntWindow.LastDay, table).Split('\n');

        // Dated the day where the person is, not the UTC day, which is already the 17th.
        Assert.AreEqual("Hunt results, 2026-12-16", lines[0]);
        Assert.AreEqual("Time range: the last 24 hours.", lines[1]);
        Assert.AreEqual("Devices|  | take 25|25 rows.", string.Join('|', lines[3..6]));
        Assert.AreEqual("- Device: dev-01; Note: line break", lines[6]);
        Assert.AreEqual(("- Device: dev-20; Note: line break", "and 5 more"), (lines[25], lines[26]));
        Assert.HasCount(27, lines);
    }

    [TestMethod]
    public void Rows_narrowed_by_the_find_box_say_so_and_follow_the_sort()
    {
        HuntResult result = new(["Device"], [["web01"], ["db01"], ["web02"]], TimeSpan.Zero);
        ResultGridViewModel table = new(result.Columns, result.Rows) { Find = " web " };
        table.SortByCommand.Execute(table.Columns[0]);
        table.SortByCommand.Execute(table.Columns[0]);

        string[] lines = HuntRecord.Text(Now, "Devices", HuntWindow.LastHour, table).Split('\n');

        Assert.AreEqual("Time range: the last hour.", lines[1]);
        Assert.AreEqual("2 rows matching \"web\".|- Device: web02|- Device: web01", string.Join('|', lines[4..]));
    }
}
