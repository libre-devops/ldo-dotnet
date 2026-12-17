namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>One issue, with what a page or a step shows of it.</summary>
/// <param name="Key">Its key, such as OPS-123.</param>
/// <param name="Summary">Its summary.</param>
/// <param name="Status">Its status's name, such as In Progress.</param>
/// <param name="IsDone">Whether its status is one of the done ones.</param>
/// <param name="Assignee">Who it is assigned to, or null.</param>
/// <param name="Updated">When it last changed.</param>
public sealed record JiraIssue(string Key, string Summary, string Status, bool IsDone, string? Assignee, DateTimeOffset? Updated)
{
    /// <summary>How Jira groups its status: <c>new</c> (to do), <c>indeterminate</c> (in progress) or <c>done</c>.</summary>
    public string StatusCategory { get; init; } = string.Empty;

    /// <summary>Its type, such as Task or Bug.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Its priority, or empty when it has none.</summary>
    public string Priority { get; init; } = string.Empty;

    /// <summary>The account it is assigned to, or null.</summary>
    public string? AssigneeId { get; init; }

    /// <summary>Who reported it, or null.</summary>
    public string? Reporter { get; init; }

    /// <summary>Its project's key.</summary>
    public string Project { get; init; } = string.Empty;

    /// <summary>Its labels.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>When it was made.</summary>
    public DateTimeOffset? Created { get; init; }
}
