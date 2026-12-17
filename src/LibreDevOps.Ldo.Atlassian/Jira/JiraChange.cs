using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// One request that changes an issue, or a row saying an issue is as asked already or cannot be
/// changed as asked. An issue with several changes has a row for each, keyed by the issue and the
/// change (<c>OPS-1 status</c>), so each is sent once and a refusal stops the rest.
/// </summary>
public sealed record JiraChange : PlannedChange
{
    /// <summary>The key the issue was named by, which the rows for it share.</summary>
    public required string Asked { get; init; }

    /// <summary>The issue as it stood when planned; only its key when it could not be read.</summary>
    public required JiraIssue Issue { get; init; }

    /// <summary>What the row changes, or null for a row that changes nothing.</summary>
    public JiraChangeKind? Kind { get; init; }

    /// <summary>For an assignee: the account it goes to, or empty for nobody.</summary>
    public string? AccountId { get; init; }

    /// <summary>For an assignee: their name, or null for nobody.</summary>
    public string? AssigneeName { get; init; }

    /// <summary>For labels: those it gets.</summary>
    public IReadOnlyList<string> LabelsAdded { get; init; } = [];

    /// <summary>For labels: those taken away.</summary>
    public IReadOnlyList<string> LabelsRemoved { get; init; } = [];

    /// <summary>For a status: the transition taken.</summary>
    public JiraTransition? Transition { get; init; }

    /// <summary>For a comment: its text, cleaned as it is sent.</summary>
    public string? Comment { get; init; }

    /// <summary>The key of an issue's row for one change.</summary>
    /// <param name="asked">The key the issue was named by.</param>
    /// <param name="kind">The change.</param>
    /// <returns>The row's key, such as <c>OPS-1 status</c>.</returns>
    public static string KeyOf(string asked, JiraChangeKind kind) => kind switch
    {
        JiraChangeKind.Assignee => asked + " assignee",
        JiraChangeKind.Labels => asked + " labels",
        JiraChangeKind.Status => asked + " status",
        JiraChangeKind.Comment => asked + " comment",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
