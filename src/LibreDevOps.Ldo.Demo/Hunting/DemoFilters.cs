using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Demo.Hunting;

/// <summary>
/// The made-up tenant's reading of the where lines the app writes from a result's cell: a column
/// equal to a value, not equal to it, empty or not empty, and of a column in a list a runbook's hunt
/// is given (<c>let name = dynamic([...]);</c> before the query), or equal to a value it is given
/// (<c>let name = "...";</c>, then <c>== name</c> or <c>=~ name</c>). Every other line is ignored,
/// since the made-up tenant runs no KQL.
/// </summary>
internal static partial class DemoFilters
{
    /// <summary>The rows the query's where lines keep.</summary>
    /// <param name="query">The query.</param>
    /// <param name="names">The columns' names, in order.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>The rows kept.</returns>
    public static object[][] Apply(string query, IReadOnlyList<string> names, object[][] rows)
    {
        Dictionary<string, HashSet<string>> lists = Lists(query);
        List<Func<object[], bool>> filters = [.. query.Split('\n').Select(line => Read(line.Trim(), names, lists)).OfType<Func<object[], bool>>()];
        return [.. rows.Where(row => filters.TrueForAll(filter => filter(row)))];
    }

    /// <summary>The query without the lists given before it, whose first name is then its table.</summary>
    /// <param name="query">The query.</param>
    /// <returns>The query from its first line that is not a list.</returns>
    public static string WithoutLists(string query) =>
        string.Join('\n', query.Split('\n').SkipWhile(line => List().IsMatch(line.Trim())));

    // The lists and values given before the query, by name, each value unescaped: a value is a list
    // of one, or of none when it is empty.
    private static Dictionary<string, HashSet<string>> Lists(string query)
    {
        Dictionary<string, HashSet<string>> lists = new(StringComparer.Ordinal);
        foreach (Match list in query.Split('\n').Select(line => List().Match(line.Trim())).TakeWhile(match => match.Success))
        {
            lists[list.Groups["name"].Value] = new HashSet<string>(
                Quoted().Matches(list.Groups["values"].Value).Select(value => Unescaped(value.Value[1..^1])).Where(value => value.Length > 0),
                StringComparer.Ordinal);
        }

        return lists;
    }

    /// <summary>
    /// The rows within a time span counted back from now, as Graph's <c>Timespan</c> says: the made-up
    /// tenant goes by an answer's Timestamp column, and keeps every row of an answer without one.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="names">The columns' names, in order.</param>
    /// <param name="now">The moment the span counts back from.</param>
    /// <param name="timespan">An ISO 8601 duration, or null for every row.</param>
    /// <returns>The rows kept.</returns>
    public static object[][] Within(object[][] rows, IReadOnlyList<string> names, DateTimeOffset now, string? timespan)
    {
        if (timespan is null || Index(names, "Timestamp") is not int column)
        {
            return rows;
        }

        DateTimeOffset since = now - System.Xml.XmlConvert.ToTimeSpan(timespan);
        return [.. rows.Where(row => row[column] is not DateTimeOffset moment || moment >= since)];
    }

    // A test on a row, or null for a line that is not one of the app's.
    private static Func<object[], bool>? Read(string line, IReadOnlyList<string> names, Dictionary<string, HashSet<string>> lists)
    {
        if (InList().Match(line) is { Success: true } within && Index(names, within.Groups["column"].Value) is int place
            && lists.TryGetValue(within.Groups["list"].Value, out HashSet<string>? values))
        {
            return row => values.Contains(Text(row[place]));
        }

        if (Emptiness().Match(line) is { Success: true } empty && Index(names, empty.Groups["column"].Value) is int column)
        {
            bool wanted = empty.Groups["test"].Value == "isempty";
            return row => Text(row[column]).Length == 0 == wanted;
        }

        if (Comparison().Match(line) is { Success: true } compare && Index(names, compare.Groups["column"].Value) is int at)
        {
            string op = compare.Groups["op"].Value;
            if (lists.TryGetValue(compare.Groups["value"].Value, out HashSet<string>? given))
            {
                StringComparer comparer = op == "=~" ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
                return row => given.Contains(Text(row[at]), comparer) == (op != "!=");
            }

            if (op != "=~" && Literal(compare.Groups["value"].Value) is { } value)
            {
                bool equal = op == "==";
                return row => Same(row[at], value) == equal;
            }
        }

        return null;
    }

    private static int? Index(IReadOnlyList<string> names, string name)
    {
        for (int index = 0; index < names.Count; index++)
        {
            if (names[index] == name)
            {
                return index;
            }
        }

        return null;
    }

    private static bool Same(object cell, object value) => (cell, value) switch
    {
        (DateTimeOffset moment, DateTimeOffset wanted) => moment == wanted,
        _ => Text(cell) == Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    private static string Text(object cell) => cell is DateTimeOffset moment
        ? moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)
        : Convert.ToString(cell, CultureInfo.InvariantCulture) ?? string.Empty;

    // A string in double quotes with KQL's escapes, a datetime(...), or a bare number or flag.
    private static object? Literal(string text)
    {
        if (text.StartsWith("datetime(", StringComparison.Ordinal) && text.EndsWith(')'))
        {
            return DateTimeOffset.TryParse(text["datetime(".Length..^1], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset at) ? at : null;
        }

        if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
        {
            return Unescaped(text[1..^1]);
        }

        return text;
    }

    private static string Unescaped(string text)
    {
        StringBuilder plain = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            char each = text[index];
            if (each == '\\' && index + 1 < text.Length)
            {
                index++;
                plain.Append(text[index] switch { 'n' => '\n', 'r' => '\r', 't' => '\t', char other => other });
            }
            else
            {
                plain.Append(each);
            }
        }

        return plain.ToString();
    }

    [GeneratedRegex(@"\Alet\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?:dynamic\(\[(?<values>.*)\]\)|(?<values>""(?:[^""\\]|\\.)*""));\z")]
    private static partial Regex List();

    [GeneratedRegex(@"""(?:[^""\\]|\\.)*""")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\A\|\s*where\s+(?<column>[A-Za-z_][A-Za-z0-9_]*)\s+in\s*\(\s*(?<list>[A-Za-z_][A-Za-z0-9_]*)\s*\)\z")]
    private static partial Regex InList();

    [GeneratedRegex(@"\A\|\s*where\s+(?<test>isempty|isnotempty)\((?<column>[A-Za-z_][A-Za-z0-9_]*)\)\z")]
    private static partial Regex Emptiness();

    [GeneratedRegex(@"\A\|\s*where\s+(?:tostring\()?(?<column>[A-Za-z_][A-Za-z0-9_]*)\)?\s*(?<op>==|!=|=~)\s*(?<value>.+)\z")]
    private static partial Regex Comparison();
}
