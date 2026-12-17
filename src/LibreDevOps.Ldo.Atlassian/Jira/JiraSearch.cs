namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>What a search found, and whether it found more than were read.</summary>
/// <param name="Issues">The issues, in the query's order.</param>
/// <param name="More">Whether there are more than the most asked for.</param>
public sealed record JiraSearch(IReadOnlyList<JiraIssue> Issues, bool More);
