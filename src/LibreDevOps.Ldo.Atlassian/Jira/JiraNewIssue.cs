using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>What a runbook's step asks to create: the issue as it is planned, before Jira is read.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="Type">The issue type, by its name, whatever its case.</param>
/// <param name="Summary">The summary, as made for this run.</param>
/// <param name="Text">The description, as made for this run; empty for none.</param>
/// <param name="Labels">Labels it gets besides the app's own.</param>
public sealed partial record JiraNewIssue(string Project, string Type, string Summary, string Text, IReadOnlyList<string> Labels)
{
    /// <summary>The assignee that stands for the account the runbook runs as.</summary>
    public const string Myself = "me";

    /// <summary>The assignee that leaves the issue unassigned.</summary>
    public const string Nobody = "unassigned";

    /// <summary>The priority, by its name, whatever its case; null for the project's default, when nothing is sent.</summary>
    public string? Priority { get; init; }

    /// <summary><see cref="Myself" />, <see cref="Nobody" />, or a person's account ID; null for the project's default, when nothing is sent.</summary>
    public string? Assignee { get; init; }

    /// <summary>The name of the person the account ID is, when it is known; else null.</summary>
    public string? AssigneeName { get; init; }

    /// <summary>When it is created, rather than one created before left alone.</summary>
    public JiraOnce Once { get; init; }

    /// <summary>The description laid out as a document, as a runbook's step makes it with the check results' heading and tables, sent in place of <see cref="Text" />; null to send that as a paragraph a line.</summary>
    public AdfDocument? Description { get; init; }

    /// <summary>Whether a text is an assignee a step can ask for: <see cref="Myself" />, <see cref="Nobody" />, or an account ID.</summary>
    /// <param name="assignee">The text.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsAssignee(string? assignee) => assignee is Myself or Nobody || IsAccountId(assignee);

    /// <summary>Whether a text has the shape of an Atlassian account ID: letters, digits, colons and hyphens, at most 128.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it has.</returns>
    public static bool IsAccountId(string? text) => text is not null && AccountShape().IsMatch(text);

    [GeneratedRegex(@"^[A-Za-z0-9:\-]{1,128}\z")]
    private static partial Regex AccountShape();
}
