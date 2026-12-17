using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Where a runbook raises an issue, and what goes in it.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="Type">The kind of issue, such as Task.</param>
/// <param name="Title">The summary's start, before the day: the runbook's name, say.</param>
/// <param name="Labels">Labels it gets besides the app's own.</param>
/// <param name="Checks">The steps whose findings it tells of, which it waits for.</param>
public sealed record JiraRaise(string Project, string Type, string Title, IReadOnlyList<string> Labels, IReadOnlyList<RunbookStep> Checks);
