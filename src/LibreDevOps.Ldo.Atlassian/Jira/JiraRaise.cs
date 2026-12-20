using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Where a runbook raises an issue, and what goes in it.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="Type">The kind of issue, such as Task.</param>
/// <param name="Title">The runbook's name: the summary when none is written, and the results' heading.</param>
/// <param name="Labels">Labels it gets besides the app's own.</param>
/// <param name="Checks">The steps whose findings it tells of, which it waits for.</param>
public sealed record JiraRaise(string Project, string Type, string Title, IReadOnlyList<string> Labels, IReadOnlyList<RunbookStep> Checks)
{
    /// <summary>The summary as written, placeholders and all (<see cref="RunText" />); null for the title.</summary>
    public string? Summary { get; init; }

    /// <summary>The person's description as written, which goes above the results; null for none.</summary>
    public string? Description { get; init; }

    /// <summary>Whether what the checks found goes in the description.</summary>
    public bool Results { get; init; } = true;

    /// <summary>When it is created, rather than one created before left alone.</summary>
    public JiraOnce Once { get; init; }

    /// <summary>The priority, by its name; null for the project's default.</summary>
    public string? Priority { get; init; }

    /// <summary><see cref="JiraNewIssue.Myself" />, <see cref="JiraNewIssue.Nobody" />, or an account ID; null for the project's default.</summary>
    public string? Assignee { get; init; }

    /// <summary>The name of the person the account ID is, when the runbook says; else null.</summary>
    public string? AssigneeName { get; init; }
}
