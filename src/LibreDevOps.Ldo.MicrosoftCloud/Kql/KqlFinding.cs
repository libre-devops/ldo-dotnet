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
}
