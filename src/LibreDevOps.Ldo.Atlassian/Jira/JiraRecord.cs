using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Where a runbook's record goes and what it records.</summary>
/// <param name="Issue">The issue's key.</param>
/// <param name="Heading">The results' first line, before the day's date: the runbook's name, say.</param>
/// <param name="Checks">The steps whose findings it records, which it waits for.</param>
public sealed record JiraRecord(string Issue, string Heading, IReadOnlyList<RunbookStep> Checks)
{
    /// <summary>The person's comment as written, placeholders and all (<see cref="RunText" />), which goes above the results; null for none.</summary>
    public string? Comment { get; init; }

    /// <summary>Whether what the checks found goes in the comment.</summary>
    public bool Results { get; init; } = true;
}
