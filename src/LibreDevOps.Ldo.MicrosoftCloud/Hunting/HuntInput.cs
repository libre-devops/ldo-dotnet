using System.Text;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>
/// A column of an earlier step's table that a hunt is given, such as the devices an alerts check
/// found. The values go before the query as a <c>let</c> statement holding a list, each escaped as a
/// KQL string, so the query uses them by name (<c>where DeviceName in (alerts_Device)</c>) and
/// nothing read from a tenant is ever written into the query's own text.
/// </summary>
/// <param name="Name">What the query calls the list: a KQL name of letters, digits and underscores.</param>
/// <param name="StepId">The step whose table it is: one the hunt waits for.</param>
/// <param name="Column">The column of that table.</param>
/// <param name="StepName">That step's name, as the hunt's plan says it.</param>
public sealed partial record HuntInput(string Name, string StepId, string Column, string StepName)
{
    // Words a list cannot be called, as KQL would read them as its own.
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "and", "or", "not", "by", "on", "in", "has", "contains", "between", "where", "project",
        "extend", "summarize", "true", "false", "null", "let", "with", "of", "to", "as", "dynamic",
        "datetime", "timespan", "bool", "int", "long", "real", "string", "guid", "decimal",
    };

    /// <summary>The most values a list holds: the first this many, in the order the table has them.</summary>
    public const int Most = 1000;

    /// <summary>The statement that gives a query a list, on a line of its own.</summary>
    /// <param name="name">The list's name.</param>
    /// <param name="literals">The values, each a KQL string literal already.</param>
    /// <returns>The statement and its line break.</returns>
    public static string Let(string name, IEnumerable<string> literals)
    {
        ArgumentNullException.ThrowIfNull(literals);
        return new StringBuilder("let ").Append(name).Append(" = dynamic([").AppendJoin(", ", literals).Append("]);\n").ToString();
    }

    /// <summary>The statement that gives a query a value it was given, as an escaped string on a line of its own.</summary>
    /// <param name="name">What the query calls it.</param>
    /// <param name="value">The value: one checked already, which holds no character a KQL string cannot.</param>
    /// <returns>The statement and its line break.</returns>
    /// <exception cref="ArgumentException">The value holds a character a KQL string cannot.</exception>
    public static string LetText(string name, string value) =>
        $"let {name} = {KqlFilter.Quoted(value) ?? throw new ArgumentException("The value holds a character a KQL string cannot.", nameof(value))};\n";

    /// <summary>Whether a list may be called this: a letter or underscore, then letters, digits and underscores, and not one of KQL's own words.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it may.</returns>
    public static bool IsName(string name) => name is not null && NameShape().IsMatch(name) && !Reserved.Contains(name);

    /// <summary>Whether a query calls a name, as a name: not inside a string or a comment, nor as part of a longer name.</summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The name.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsNamedIn(string query, string name)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(name);
        return KqlTokenizer.Tokenize(query).Any(token => token.Kind == KqlTokenKind.Identifier && query.AsSpan(token.Start, token.Length).Equals(name, StringComparison.Ordinal));
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,62}\\z")]
    private static partial Regex NameShape();
}
