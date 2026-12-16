using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>
/// The made-up tenant's answers to hunting queries, in the shape Microsoft Graph's
/// runHuntingQuery gives them. The answer goes by the table the query starts with; a query on any
/// other table gets the sign-ins table. Its times are counted back from the moment it is asked.
/// </summary>
internal static class DemoHunts
{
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

    /// <summary>The answer as a table, its cells written as Graph's would be read.</summary>
    /// <param name="query">The query.</param>
    /// <param name="now">When it is asked.</param>
    /// <returns>The table.</returns>
    public static HuntResult Result(string query, DateTimeOffset now)
    {
        (Column[] columns, object[][] rows) = Table(FirstName(query), now);
        List<IReadOnlyList<string>> cells = [.. rows.Select(row => (IReadOnlyList<string>)[.. row.Select(Text)])];
        return new HuntResult([.. columns.Select(column => column.Name)], cells, TimeSpan.Zero);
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

    // As the Graph runner reads a cell: a string as it is, a number as it was written.
    private static string Text(object value)
    {
        JsonValue cell = Value(value);
        return cell.GetValueKind() == JsonValueKind.String ? cell.GetValue<string>() : cell.ToJsonString();
    }

    private static string Stamp(DateTimeOffset moment) => moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private sealed record Column(string Name, string Type);
}
