using System.Globalization;
using System.Text.Json.Nodes;

namespace LibreDevOps.Ldo.Demo.Network;

/// <summary>
/// The made-up Sentinel workspace's Usage table, as the ingestion query sums it: one row for each
/// table, the largest first. The firewall's CommonSecurityLog stopped arriving three days ago, so
/// a check for quiet tables has something to find.
/// </summary>
internal static class DemoIngestion
{
    private static readonly (string Table, int HoursAgo, double Megabytes, double Billable, string Solutions)[] Tables =
    [
        ("SecurityEvent", 1, 4126.4, 4126.4, "Security, SecurityCenterFree"),
        ("DeviceProcessEvents", 1, 2889.1, 2889.1, "SecurityInsights"),
        ("CommonSecurityLog", 76, 1513.7, 1513.7, "Security"),
        ("SigninLogs", 1, 962.3, 962.3, "LogManagement"),
        ("Syslog", 2, 227.9, 227.9, "LogManagement"),
        ("AuditLogs", 1, 81.6, 81.6, "LogManagement"),
        ("Heartbeat", 1, 52.4, 0, "LogManagement"),
        ("AzureActivity", 3, 34.2, 0, "LogManagement"),
    ];

    /// <summary>Whether a query is the ingestion query, which reads the Usage table.</summary>
    /// <param name="query">The KQL.</param>
    /// <returns>Whether it reads Usage.</returns>
    public static bool Asks(string query) => query.TrimStart().StartsWith("Usage", StringComparison.Ordinal);

    /// <summary>The answer, in the query API's shape, counted back from now to the hour as Usage is.</summary>
    /// <param name="now">The time now.</param>
    /// <returns>The answer.</returns>
    public static JsonObject Answer(DateTimeOffset now)
    {
        DateTimeOffset hour = new(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero);
        JsonArray rows = [];
        foreach ((string table, int hoursAgo, double megabytes, double billable, string solutions) in Tables)
        {
            string lastData = hour.AddHours(-hoursAgo).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            rows.Add(new JsonArray(table, lastData, megabytes, billable, solutions));
        }

        JsonArray columns = new(
            Column("DataType", "string"),
            Column("LastData", "datetime"),
            Column("Megabytes", "real"),
            Column("BillableMegabytes", "real"),
            Column("Solutions", "string"));
        return new JsonObject { ["tables"] = new JsonArray(new JsonObject { ["name"] = "PrimaryResult", ["columns"] = columns, ["rows"] = rows }) };
    }

    private static JsonObject Column(string name, string type) => new() { ["name"] = name, ["type"] = type };
}
