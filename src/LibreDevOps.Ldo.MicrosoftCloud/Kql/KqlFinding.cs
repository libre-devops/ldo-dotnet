using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Kql;

/// <summary>One thing a check found in a query, and where.</summary>
/// <param name="Severity">How much it matters.</param>
/// <param name="Line">The line it is on, counted from one.</param>
/// <param name="Column">The column it starts at, counted from one.</param>
/// <param name="Start">The index of its first character in the query.</param>
/// <param name="Length">How many characters it covers.</param>
/// <param name="What">What is wrong. Its code names the check.</param>
public sealed record KqlFinding(KqlSeverity Severity, int Line, int Column, int Start, int Length, Phrase What)
{
    /// <summary>The check's id: what a test compares.</summary>
    public string Code => What.Code;

    /// <summary>A finding at a place in a query, with its line and column worked out.</summary>
    /// <param name="query">The query.</param>
    /// <param name="severity">How much it matters.</param>
    /// <param name="start">The index of its first character.</param>
    /// <param name="length">How many characters it covers.</param>
    /// <param name="what">What is wrong.</param>
    /// <returns>The finding.</returns>
    public static KqlFinding At(string query, KqlSeverity severity, int start, int length, Phrase what)
    {
        ArgumentNullException.ThrowIfNull(query);
        int line = 1;
        int lineStart = 0;
        for (int index = 0; index < start && index < query.Length; index++)
        {
            if (query[index] == '\n')
            {
                line++;
                lineStart = index + 1;
            }
        }

        return new KqlFinding(severity, line, start - lineStart + 1, start, length, what);
    }
}
