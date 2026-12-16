using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class IngestionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(30.0 * 24, "ago(720h)")]
    [DataRow(1.5, "ago(1h)")]
    [DataRow(730.0 * 24, "ago(17520h)")]
    public void The_query_reads_usage_over_the_window_in_whole_hours(double hours, string looks)
    {
        string query = Ingestion.Query(TimeSpan.FromHours(hours));

        Assert.StartsWith("Usage\n| where TimeGenerated > " + looks + "\n", query.ReplaceLineEndings("\n"));
        Assert.Contains("by DataType", query);
    }

    [TestMethod]
    [DataRow(0.5)]
    [DataRow(731.0 * 24)]
    public void A_window_under_an_hour_or_over_two_years_is_the_callers_mistake(double hours) =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Ingestion.Query(TimeSpan.FromHours(hours)));

    [TestMethod]
    public void The_tables_are_read_by_column_name_and_a_row_without_a_table_is_left_out()
    {
        HuntResult result = new(
            ["solutions", "DataType", "Megabytes", "BillableMegabytes", "LastData"],
            [
                ["Security, SecurityCenterFree", "SecurityEvent", "4126", "4000", "2026-12-16T08:00:00Z"],
                ["", "Heartbeat", "not a number", "", "not a time"],
                ["LogManagement", "", "5", "5", "2026-12-16T08:00:00Z"],
                ["LogManagement", "Syslog"],
            ],
            TimeSpan.Zero);

        IReadOnlyList<TableIngestion> tables = Ingestion.Read(result);

        Assert.AreEqual("SecurityEvent Heartbeat Syslog", string.Join(' ', tables.Select(table => table.Table)));
        Assert.AreEqual((4.126, 4.0), (tables[0].Gigabytes, tables[0].BillableGigabytes));
        Assert.AreEqual("Security|SecurityCenterFree", string.Join('|', tables[0].Solutions));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 16, 8, 0, 0, TimeSpan.Zero), tables[0].LastData);
        Assert.AreEqual((null, 0.0, 0.0, 0), (tables[1].LastData, tables[1].Gigabytes, tables[1].BillableGigabytes, tables[1].Solutions.Count));
        Assert.IsNull(tables[2].LastData);
    }

    [TestMethod]
    public void A_result_without_the_columns_gives_no_tables() =>
        Assert.IsEmpty(Ingestion.Read(new HuntResult(["Other"], [["x"]], TimeSpan.Zero)));

    [TestMethod]
    public void Quiet_tables_come_first_the_longest_quiet_first_then_the_rest_largest_first()
    {
        TableIngestion[] tables =
        [
            Table("Small", Now.AddHours(-1), 1),
            Table("QuietLately", Now.AddHours(-30), 50),
            Table("Unknown", null, 2),
            Table("QuietLongest", Now.AddDays(-5), 3),
            Table("Large", Now.AddHours(-2), 900),
        ];

        IReadOnlyList<TableIngestion> ordered = Ingestion.ByQuietest(tables, Now, TimeSpan.FromHours(24));

        Assert.AreEqual("QuietLongest QuietLately Large Unknown Small", string.Join(' ', ordered.Select(table => table.Table)));
    }

    [TestMethod]
    public void A_table_is_quiet_only_past_the_time_given_and_data_from_the_future_is_no_silence()
    {
        TableIngestion exactly = Table("Exactly", Now.AddHours(-24), 1);
        TableIngestion ahead = Table("Ahead", Now.AddMinutes(5), 1);
        TableIngestion unknown = Table("Unknown", null, 1);

        Assert.AreEqual((TimeSpan.FromHours(24), false), (exactly.QuietFor(Now), exactly.Quiet(Now, TimeSpan.FromHours(24))));
        Assert.AreEqual(TimeSpan.Zero, ahead.QuietFor(Now));
        Assert.AreEqual((null, false), (unknown.QuietFor(Now), unknown.Quiet(Now, TimeSpan.Zero)));
    }

    private static TableIngestion Table(string name, DateTimeOffset? lastData, double gigabytes) => new(name, lastData, gigabytes, gigabytes, []);
}
