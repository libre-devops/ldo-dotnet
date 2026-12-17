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

    /// <summary>The description, as it is sent: its lines with something in them, each trimmed.</summary>
    public required string Text { get; init; }

    /// <summary>Its labels, the app's own first.</summary>
    public required IReadOnlyList<string> Labels { get; init; }
}
