using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// An issue to raise: its key is the project's and its summary's. When one with this summary was
/// raised already, its name is that issue's key and nothing is sent.
/// </summary>
public sealed record JiraIssueChange : PlannedChange
{
    /// <summary>The project's key.</summary>
    public required string Project { get; init; }

    /// <summary>The kind of issue, as the project has it.</summary>
    public required JiraIssueType Type { get; init; }

    /// <summary>The summary: one line, at most 255 letters.</summary>
    public required string Summary { get; init; }

    /// <summary>The description, as it is sent: plain paragraphs, or a runbook's results with their heading and tables; empty for none, when no description is sent.</summary>
    public required AdfDocument Body { get; init; }

    /// <summary>The description's text, as Jira's copy of it reads back (<see cref="AdfDocument.Text" />): a line for each paragraph, heading and table cell with something in it; empty for none.</summary>
    public string Text => Body.Text;

    /// <summary>Its labels, the app's own first.</summary>
    public required IReadOnlyList<string> Labels { get; init; }

    /// <summary>Its priority, as the type has it; null for the project's default, when none is sent.</summary>
    public JiraFieldValue? Priority { get; init; }

    /// <summary>Who it is given to, or <see cref="JiraAssignee.Nobody" />; null for the project's default, when none is sent.</summary>
    public JiraAssignee? Assignee { get; init; }
}
