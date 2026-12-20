using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>How a comment that records findings lists a table's rows: a line each, for the first few.</summary>
public static partial class JiraRows
{
    /// <summary>How many rows a record lists: past this many they are counted, not listed, since the comment is a record, not the data.</summary>
    public const int Listed = 20;

    /// <summary>The most characters a value has in a row's line: a longer one is cut, ending "...", so that a few long values (an encoded command line, say) can't fill the comment.</summary>
    public const int LongestValue = 300;

    /// <summary>A row as a comment's line: each column's name and value, a value's line breaks and control characters made spaces, and a value longer than <see cref="LongestValue" /> cut.</summary>
    /// <param name="columns">The column names.</param>
    /// <param name="row">The row's values, one a column.</param>
    /// <returns>The line, starting with a dash.</returns>
    public static string Line(IReadOnlyList<string> columns, IReadOnlyList<string> row)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(row);
        return "- " + string.Join("; ", columns.Zip(row, (column, value) => $"{column}: {Shorten.To(Unbroken().Replace(value, " ").Trim(), LongestValue)}"));
    }

    [GeneratedRegex(@"[\p{Cc}\s]+")]
    private static partial Regex Unbroken();
}
