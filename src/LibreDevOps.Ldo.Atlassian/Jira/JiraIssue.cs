namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>One issue, with what a page or a step shows of it.</summary>
/// <param name="Key">Its key, such as OPS-123.</param>
/// <param name="Summary">Its summary.</param>
/// <param name="Status">Its status's name, such as In Progress.</param>
/// <param name="IsDone">Whether its status is one of the done ones.</param>
/// <param name="Assignee">Who it is assigned to, or null.</param>
/// <param name="Updated">When it last changed.</param>
public sealed record JiraIssue(string Key, string Summary, string Status, bool IsDone, string? Assignee, DateTimeOffset? Updated);
