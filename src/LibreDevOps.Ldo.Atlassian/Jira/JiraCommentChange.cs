using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A comment to add to an issue: its key is the issue's.</summary>
public sealed record JiraCommentChange : PlannedChange
{
    /// <summary>The comment, as it is sent: plain paragraphs, or a runbook's record with its heading and tables.</summary>
    public required AdfDocument Body { get; init; }

    /// <summary>The comment, as it is compared: what Jira's copy of it reads back as (<see cref="AdfDocument.Text" />), a line for each paragraph, heading and table cell with something in it, each trimmed.</summary>
    public string Text => Body.Text;

    /// <summary>How many of the issue's comments said exactly this when the plan read them.</summary>
    public int Existing { get; init; }
}
