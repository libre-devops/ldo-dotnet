using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>
/// Writes a <c>where</c> line that keeps, or leaves out, the rows whose column holds a value seen in
/// a result. The value is written as a literal of the column's type: a number or a time only when
/// it reads as one, a string escaped as KQL's rules say, and anything else compared as text. Nothing
/// typed or read goes into the query unescaped: a value or a column name that cannot be written
/// safely gives no line at all.
/// </summary>
public static partial class KqlFilter
{
    // Words a column cannot be called bare, as KQL would read them as its own.
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "and", "or", "not", "by", "on", "in", "has", "contains", "between", "where", "project",
        "extend", "summarize", "true", "false", "null", "let", "with", "of", "to", "as",
    };

    // The schema's names for numbers, .NET's and KQL's.
    private static readonly HashSet<string> NumberTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Byte", "SByte", "Int16", "UInt16", "Int32", "UInt32", "Int64", "UInt64", "Int", "Long",
        "Single", "Double", "Real", "Decimal",
    };

    /// <summary>The line, starting with a pipe, or null when the column's name or the value cannot be written safely.</summary>
    /// <param name="column">The column's name, as the result gave it.</param>
    /// <param name="type">The column's type as the result's schema gave it, such as <c>String</c>, <c>Int64</c> or <c>DateTime</c>; null when not known.</param>
    /// <param name="value">The value, as text: empty for an empty cell.</param>
    /// <param name="keep">True to keep only the rows holding it, false to leave them out.</param>
    /// <returns>The line, or null.</returns>
    public static string? Where(string column, string? type, string value, bool keep)
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentNullException.ThrowIfNull(value);
        if (Name(column) is not { } name)
        {
            return null;
        }

        if (value.Length == 0)
        {
            return $"| where {(keep ? "isempty" : "isnotempty")}({name})";
        }

        string? test = Test(name, type ?? string.Empty, value);
        return test is null ? null : $"| where {test} {(keep ? "==" : "!=")} {Right(type ?? string.Empty, value)}";
    }

    /// <summary>A string literal in double quotes, escaped as KQL's rules say, or null when it holds a control character that has no escape.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The literal, or null.</returns>
    public static string? Quoted(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        StringBuilder text = new("\"", value.Length + 2);
        foreach (char each in value)
        {
            string? escaped = each switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => null,
            };
            if (escaped is not null)
            {
                text.Append(escaped);
            }
            else if (char.IsControl(each))
            {
                return null;
            }
            else
            {
                text.Append(each);
            }
        }

        return text.Append('"').ToString();
    }

    // A plain name as it is; one with spaces, dots or dashes in brackets; anything else (a quote,
    // a bracket) is not written, since KQL gives no escape for it inside the brackets.
    private static string? Name(string column)
    {
        if (PlainName().IsMatch(column) && !Reserved.Contains(column))
        {
            return column;
        }

        return BracketableName().IsMatch(column) ? $"['{column}']" : null;
    }

    // What the value is compared with: the column itself when the value can be written in its
    // type, else the column as text.
    private static string? Test(string name, string type, string value)
    {
        if (Quoted(value) is null)
        {
            return null;
        }

        return Typed(type, value) is null && !type.Equals("String", StringComparison.OrdinalIgnoreCase) ? $"tostring({name})" : name;
    }

    private static string Right(string type, string value) => Typed(type, value) ?? Quoted(value)!;

    // A literal of the column's own type, or null when the type is not one of these or the value
    // does not read as one: then it is compared as text.
    private static string? Typed(string type, string value)
    {
        if (NumberTypes.Contains(type))
        {
            return PlainNumber().IsMatch(value) ? value : null;
        }

        if (type.Equals("DateTime", StringComparison.OrdinalIgnoreCase))
        {
            return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset at)
                ? $"datetime({at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture)})"
                : null;
        }

        if (type.Equals("Boolean", StringComparison.OrdinalIgnoreCase) || type.Equals("Bool", StringComparison.OrdinalIgnoreCase))
        {
            return bool.TryParse(value, out bool flag) ? (flag ? "true" : "false") : null;
        }

        return null;
    }

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex PlainName();

    [GeneratedRegex(@"\A[A-Za-z0-9_][A-Za-z0-9_ .\-]{0,1023}\z")]
    private static partial Regex BracketableName();

    [GeneratedRegex(@"\A-?[0-9]{1,30}(\.[0-9]{1,30})?\z")]
    private static partial Regex PlainNumber();
}
