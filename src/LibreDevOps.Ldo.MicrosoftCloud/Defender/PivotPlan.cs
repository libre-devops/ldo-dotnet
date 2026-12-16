using System.Globalization;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>One table a pivot searches: its column of time (null when it has none), the columns holding one value each, and those holding several as text.</summary>
/// <param name="Table">The table.</param>
/// <param name="Time">Its column of time, or null.</param>
/// <param name="Columns">The columns holding one value each.</param>
/// <param name="Lists">The columns holding several as text.</param>
public sealed record PivotSearch(string Table, string? Time, IReadOnlyList<string> Columns, IReadOnlyList<string> Lists);

/// <summary>
/// What a pivot looks for and where, and the KQL that does it, as <c>ldo xdr pivot</c> writes it.
/// Tenants differ, and one name the service does not know fails a whole query, so the query is
/// written to survive that: each table is its own part of a <c>union isfuzzy=true</c>, which drops a
/// part whose table is missing; each column is read through <c>column_ifexists</c>; and each table
/// also answers with the columns it really has (<c>getschema</c>), so "not seen" can be told from
/// "not searched". The query is fixed text around values checked first; table and column names come
/// from the schema, and are checked as names.
/// </summary>
/// <param name="Kind">What the indicators are.</param>
/// <param name="Indicators">The indicators.</param>
/// <param name="Searches">The tables to search.</param>
/// <param name="Since">The start of the window.</param>
public sealed partial record PivotPlan(PivotKind Kind, IReadOnlyList<PivotIndicator> Indicators, IReadOnlyList<PivotSearch> Searches, DateTimeOffset Since)
{
    private const string Answer = "datatable(Indicator:string, Table:string, Column:string, Events:long, FirstSeen:datetime, LastSeen:datetime, Found:string)[]";
    private const string Summary = "summarize Events = count(), FirstSeen = min(At), LastSeen = max(At)";

    /// <summary>The search for some values of a kind from a time on, over every table with a column for it.</summary>
    /// <param name="kind">What they are.</param>
    /// <param name="values">The values as given.</param>
    /// <param name="tables">The tables to choose from.</param>
    /// <param name="since">The start of the window.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="Core.Errors.InputException">A value is not of the kind, or there are none or too many.</exception>
    public static PivotPlan For(PivotKind kind, IEnumerable<string> values, IReadOnlyList<HuntingTable> tables, DateTimeOffset since)
    {
        IReadOnlyList<PivotIndicator> indicators = PivotIndicators.Read(kind, values);
        string[] families = [.. indicators.Select(indicator => indicator.Family).Distinct(StringComparer.Ordinal)];
        return new PivotPlan(kind, indicators, Find(families, tables), since);
    }

    /// <summary>
    /// Each table with a column for one of the families, in the tables' order, with those columns.
    /// A column holding one value must be text; one holding several is read as text whatever its type.
    /// </summary>
    /// <param name="families">The families: ip, sha256, sha1, md5, user.</param>
    /// <param name="tables">The tables.</param>
    /// <returns>The searches.</returns>
    public static IReadOnlyList<PivotSearch> Find(IReadOnlyCollection<string> families, IReadOnlyList<HuntingTable> tables)
    {
        ArgumentNullException.ThrowIfNull(families);
        ArgumentNullException.ThrowIfNull(tables);
        List<PivotSearch> found = [];
        foreach (HuntingTable table in tables)
        {
            string[] single = [.. table.Columns.Where(column => column.Type == "string" && families.Any(family => Holds(family, column.Name))).Select(column => column.Name)];
            string[] several = [.. table.Columns.Where(column => families.Any(family => HoldsSeveral(family, column.Name))).Select(column => column.Name)];
            if (single.Length + several.Length > 0)
            {
                RequireNames([table.Name, .. single, .. several]);
                found.Add(new PivotSearch(table.Name, TimeColumn(table), single, several));
            }
        }

        return found;
    }

    /// <summary>The column a table's events are dated by: Timestamp, else its first datetime.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The column, or null.</returns>
    public static string? TimeColumn(HuntingTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return table.Has("Timestamp") ? "Timestamp" : table.Columns.FirstOrDefault(column => column.Type == "datetime")?.Name;
    }

    /// <summary>The KQL that finds the indicators, and says what each table has: each table answers once with the columns it has, and once with a row for each indicator and column it was seen in.</summary>
    public string Query
    {
        get
        {
            string[] spellings = [.. Indicators.SelectMany(indicator => indicator.Searched)];
            List<string> lines = [$"let indicators = dynamic({List(spellings)});"];
            if (Searches.Any(search => search.Lists.Count > 0))
            {
                // Text holding several values is searched by word, which finds an address however
                // it is written, so each indicator's first spelling is enough there.
                lines.Add($"let terms = dynamic({List([.. Indicators.Select(indicator => indicator.Searched[0])])});");
            }

            List<string> parts = [$"({Answer})"];
            foreach (PivotSearch search in Searches)
            {
                parts.Add(SchemaPart(search.Table));
                if (search.Columns.Count > 0)
                {
                    parts.Add(ColumnsPart(search));
                }

                parts.AddRange(search.Lists.Select(column => ListPart(search, column)));
            }

            lines.Add("union isfuzzy=true");
            lines.Add(string.Join(",\n", parts.Select(part => "    " + part)));
            return string.Join('\n', lines);
        }
    }

    private static bool Holds(string family, string column) => family switch
    {
        "ip" => IpColumn().IsMatch(column),
        "sha256" => Sha256Column().IsMatch(column),
        "sha1" => Sha1Column().IsMatch(column),
        "md5" => Md5Column().IsMatch(column),
        "user" => UserColumn().IsMatch(column),
        _ => false,
    };

    private static bool HoldsSeveral(string family, string column) => family == "ip" && IpListColumn().IsMatch(column);

    // Table and column names go into the query as they are, so each must be a name.
    private static void RequireNames(IEnumerable<string> names)
    {
        string? bad = names.FirstOrDefault(name => !NameText().IsMatch(name));
        if (bad is not null)
        {
            throw new ArgumentException($"{bad} is not a table or column name.", nameof(names));
        }
    }

    // Each value has been checked as an address, a hash or a user principal name, none of which
    // can hold a quote or a backslash, so a plain quoted list is the JSON one.
    private static string List(IEnumerable<string> values) => "[" + string.Join(", ", values.Select(value => $"\"{value}\"")) + "]";

    private static string SchemaPart(string table) =>
        $"({table} | getschema | summarize Found = strcat_array(make_list(ColumnName), \",\") | project Table = \"{table}\", Found)";

    private static string Read(string column) => $"column_ifexists(\"{column}\", \"\")";

    // The lines giving each row its time as At, and keeping the window's rows.
    private List<string> Dated(PivotSearch search, string more = "") =>
        search.Time is null
            ? [$"| extend At = datetime(null){more}"]
            : [$"| extend At = column_ifexists(\"{search.Time}\", datetime(null)){more}", $"| where At >= {KqlTime(Since)}"];

    // One table's rows with an indicator in a column that holds one value: a row for each
    // indicator and column. The table is read once, however many columns it has.
    private string ColumnsPart(PivotSearch search)
    {
        List<string> lines = [search.Table, .. Dated(search)];
        lines.Add("| where " + string.Join("\n            or ", search.Columns.Select(column => $"{Read(column)} in~ (indicators)")));
        if (search.Columns.Count == 1)
        {
            string column = search.Columns[0];
            lines.Add($"| {Summary} by Indicator = tolower({Read(column)}), Table = \"{search.Table}\", Column = \"{column}\"");
            return Part(lines);
        }

        lines.Add("| mv-expand Hit = pack_array(\n            " + string.Join(",\n            ", search.Columns.Select(column => $"pack_array(\"{column}\", {Read(column)})")) + ")");
        lines.Add("| extend Column = tostring(Hit[0]), Indicator = tolower(tostring(Hit[1]))");
        lines.Add("| where Indicator in (indicators)");
        lines.Add($"| {Summary} by Indicator, Table = \"{search.Table}\", Column");
        return Part(lines);
    }

    // One table's rows with an indicator among the several values a column holds as text: found
    // by word, so 10.0.0.5 is not found in 10.0.0.50.
    private string ListPart(PivotSearch search, string column)
    {
        List<string> lines = [search.Table, .. Dated(search, $", Text = tostring({Read(column)})")];
        lines.Add("| where Text has_any (terms)");
        lines.Add("| mv-apply Indicator = terms to typeof(string) on (where Text has Indicator)");
        lines.Add($"| {Summary} by Indicator, Table = \"{search.Table}\", Column = \"{column}\"");
        return Part(lines);
    }

    private static string Part(List<string> lines) => "(" + string.Join("\n        ", lines) + ")";

    private static string KqlTime(DateTimeOffset moment) =>
        "datetime(" + moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) + ")";

    [GeneratedRegex(@"\A\w*(?:IP|IPv4|IPv6|I[Pp]Address)\z")]
    private static partial Regex IpColumn();

    [GeneratedRegex(@"\A\w*IPAddresses\z")]
    private static partial Regex IpListColumn();

    [GeneratedRegex(@"\A\w*SHA256\z")]
    private static partial Regex Sha256Column();

    [GeneratedRegex(@"\A\w*SHA1\z")]
    private static partial Regex Sha1Column();

    [GeneratedRegex(@"\A\w*MD5\z")]
    private static partial Regex Md5Column();

    [GeneratedRegex(@"\A\w*(?:Upn|UPN)\z")]
    private static partial Regex UserColumn();

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex NameText();
}
