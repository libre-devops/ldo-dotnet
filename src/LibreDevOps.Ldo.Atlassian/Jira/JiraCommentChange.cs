using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A comment to add to an issue: its key is the issue's.</summary>
public sealed record JiraCommentChange : PlannedChange
{
    /// <summary>The comment, as it is sent and compared: its lines with something in them, each trimmed.</summary>
    public required string Text { get; init; }

    /// <summary>How many of the issue's comments said exactly this when the plan read them.</summary>
    public int Existing { get; init; }
}
