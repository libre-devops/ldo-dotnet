using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>
/// The made-up tenant's answer to a pivot query: where incident 4127's address, payload and user
/// were seen, and a few others. It answers with each table's columns, as a real tenant does, except
/// CloudAppEvents: the made-up tenant has no Defender for Cloud Apps, so that table is not there to
/// search. Every address is from the ranges kept for documentation.
/// </summary>
internal static partial class DemoPivot
{
    private const string Payload = "5b2a7f3c9d1e4b8a6c0f2e7d9b3a1c5e8f0d2b4a6c8e0f1a3b5c7d9e1f2a4b6c";
    private const string Morgan = "morgan.lee@contoso.example";
    private const string Absent = "CloudAppEvents";

    private static readonly string[] Columns = ["Indicator", "Table", "Column", "Events", "FirstSeen", "LastSeen", "Found"];

    // Each sighting: the spelling, the table and column, how many, and the first and last, in minutes ago.
    private static readonly (string Spelling, string Table, string Column, int Events, double First, double Last)[] Sightings =
    [
        ("203.0.113.66", "DeviceNetworkEvents", "RemoteIP", 3, 38, 37),
        ("::ffff:203.0.113.66", "DeviceNetworkEvents", "RemoteIP", 2, 2880, 1440),
        ("203.0.113.66", "AlertEvidence", "RemoteIP", 1, 38, 38),
        ("198.51.100.23", "DeviceNetworkEvents", "RemoteIP", 1, 41, 41),
        ("192.0.2.44", "DeviceLogonEvents", "RemoteIP", 1, 4320, 4320),
        ("192.0.2.44", "IdentityLogonEvents", "IPAddress", 4, 4330, 1500),
        (Payload, "DeviceFileEvents", "SHA256", 1, 37, 37),
        (Payload, "DeviceProcessEvents", "SHA256", 1, 36.5, 36.5),
        (Payload, "DeviceEvents", "SHA256", 1, 34, 34),
        (Payload, "AlertEvidence", "SHA256", 2, 38, 36),
        (Morgan, "DeviceProcessEvents", "InitiatingProcessAccountUpn", 42, 8640, 34),
        (Morgan, "EntraIdSignInEvents", "AccountUpn", 11, 9960, 60),
        (Morgan, "IdentityLogonEvents", "AccountUpn", 6, 8600, 180),
        (Morgan, "AlertEvidence", "AccountUpn", 3, 130, 36),
        (Morgan, "UrlClickEvents", "AccountUpn", 1, 41, 41),
        ("riley.chen@contoso.example", "EntraIdSignInEvents", "AccountUpn", 5, 7000, 300),
        ("riley.chen@contoso.example", "IdentityLogonEvents", "AccountUpn", 2, 3000, 2000),
    ];

    /// <summary>Whether a query is the pivot query.</summary>
    /// <param name="query">The query.</param>
    /// <returns>Whether it is.</returns>
    public static bool Asks(string query) =>
        query.StartsWith("let indicators = dynamic(", StringComparison.Ordinal) && query.Contains("union isfuzzy=true", StringComparison.Ordinal);

    /// <summary>The answer as Graph would send it.</summary>
    /// <param name="query">The query.</param>
    /// <param name="now">When it is asked.</param>
    /// <returns>The answer's body.</returns>
    public static JsonObject Answer(string query, DateTimeOffset now)
    {
        HashSet<string> asked = [.. ListPattern().Match(query).Groups[1].Value.Split(',').Select(value => value.Trim().Trim('"'))];
        HashSet<string> tables = [.. TablePattern().Matches(query).Select(match => match.Groups[1].Value)];
        Match since = SincePattern().Match(query);
        DateTimeOffset from = since.Success ? DateTimeOffset.Parse(since.Groups[1].Value, CultureInfo.InvariantCulture) : DateTimeOffset.MinValue;

        JsonArray schema = [];
        foreach (string column in Columns)
        {
            schema.Add(new JsonObject { ["name"] = column, ["type"] = column switch { "Events" => "Int64", "FirstSeen" or "LastSeen" => "DateTime", _ => "String" } });
        }

        JsonArray results = [];
        foreach (HuntingTable table in DefenderTables.All.Where(table => tables.Contains(table.Name) && table.Name != Absent))
        {
            results.Add(Row(string.Empty, table.Name, string.Empty, null, null, null, string.Join(',', table.Columns.Select(column => column.Name))));
        }

        foreach ((string spelling, string table, string column, int events, double first, double last) in Sightings)
        {
            DateTimeOffset firstSeen = now.AddMinutes(-first);
            DateTimeOffset lastSeen = now.AddMinutes(-last);
            if (asked.Contains(spelling) && tables.Contains(table) && lastSeen >= from)
            {
                results.Add(Row(spelling, table, column, events, firstSeen < from ? from : firstSeen, lastSeen, string.Empty));
            }
        }

        return new JsonObject { ["schema"] = schema, ["results"] = results };
    }

    private static JsonObject Row(string indicator, string table, string column, int? events, DateTimeOffset? first, DateTimeOffset? last, string found) => new()
    {
        ["Indicator"] = indicator,
        ["Table"] = table,
        ["Column"] = column,
        ["Events"] = events,
        ["FirstSeen"] = Time(first),
        ["LastSeen"] = Time(last),
        ["Found"] = found,
    };

    private static string? Time(DateTimeOffset? time) => time?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\Alet indicators = dynamic\(\[([^\]]*)\]\);")]
    private static partial Regex ListPattern();

    [GeneratedRegex(@"\(([A-Za-z_][A-Za-z0-9_]*) \| getschema \|")]
    private static partial Regex TablePattern();

    [GeneratedRegex(@"At >= datetime\(([^)]+)\)")]
    private static partial Regex SincePattern();
}
