using System.Globalization;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>
/// The made-up tenant's answers to hunting queries, in the shape Microsoft Graph's
/// runHuntingQuery gives them. The answer goes by the table the query starts with; a query on any
/// other table gets the sign-ins table. Its times are counted back from the moment it is asked.
/// </summary>
internal static class DemoHunts
{
    /// <summary>A query to start the editor with. The answer's columns are the ones it asks for.</summary>
    public const string SampleQuery = """
        // Who signed in to the most devices in the last day?
        DeviceLogonEvents
        | where Timestamp > ago(1d)
        | where ActionType == "LogonSuccess"
        | summarize Logons = count(), Devices = dcount(DeviceName), LastSeen = max(Timestamp) by AccountName
        | top 10 by Logons desc
        """;

    private static readonly Column[] LogonColumns = [new("AccountName", "String"), new("Logons", "Int64"), new("Devices", "Int64"), new("LastSeen", "DateTime")];

    /// <summary>The answer as Graph would send it: the columns and their types, then the rows.</summary>
    /// <param name="query">The query.</param>
    /// <param name="now">When it is asked.</param>
    /// <returns>The answer's body.</returns>
    public static JsonObject Answer(string query, DateTimeOffset now)
    {
        (Column[] columns, object[][] rows) = Table(FirstName(query), now);
        JsonArray schema = [];
        foreach (Column column in columns)
        {
            schema.Add(new JsonObject { ["name"] = column.Name, ["type"] = column.Type });
        }

        JsonArray results = [];
        foreach (object[] row in rows)
        {
            JsonObject item = [];
            for (int index = 0; index < columns.Length; index++)
            {
                item[columns[index].Name] = Value(row[index]);
            }

            results.Add(item);
        }

        return new JsonObject { ["schema"] = schema, ["results"] = results };
    }

    private static string FirstName(string query)
    {
        foreach (KqlToken token in KqlTokenizer.Tokenize(query).Where(token => token.Kind == KqlTokenKind.Identifier))
        {
            // The first name in a query is its table.
            return query.Substring(token.Start, token.Length);
        }

        return string.Empty;
    }

    private static (Column[] Columns, object[][] Rows) Table(string table, DateTimeOffset now) => table switch
    {
        "DeviceTvmSoftwareVulnerabilities" => (
            [new("DeviceName", "String"), new("Missing", "Int64")],
            [["LT-CON-0142", 41], ["LT-CON-0087", 33], ["WS-CON-0019", 27]]),
        "DeviceTvmSecureConfigurationAssessment" => ([new("DeviceName", "String")], []),
        "AlertInfo" => ([new("Timestamp", "DateTime")], [[now.AddHours(-2).AddMinutes(-41)]]),
        "DeviceEvents" => (
            [new("Timestamp", "DateTime"), new("DeviceName", "String"), new("AccountName", "String")],
            [[now.AddHours(-7).AddMinutes(-13), "LT-CON-0142", "t.nakamura"]]),
        _ => (LogonColumns,
            [
                ["a.fraser", 41, 3, now.AddMinutes(-16)],
                ["j.okafor", 17, 2, now.AddMinutes(-38)],
                ["svc-backup", 9, 9, now.AddHours(-6).AddMinutes(-30)],
                ["m.lindqvist", 4, 1, now.AddHours(-11).AddMinutes(-59)],
            ]),
    };

    private static JsonValue Value(object value) => value switch
    {
        int number => JsonValue.Create(number),
        DateTimeOffset moment => JsonValue.Create(Stamp(moment)),
        _ => JsonValue.Create(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty),
    };

    private static string Stamp(DateTimeOffset moment) => moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private sealed record Column(string Name, string Type);
}
