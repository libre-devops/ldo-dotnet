namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>The people who can be given a project's issues, as far as they were read.</summary>
/// <param name="People">The people, in Jira's order.</param>
/// <param name="More">Whether Jira may have more than were read: the read stops at <see cref="JiraClient.MostAssignable" />.</param>
public sealed record JiraPeople(IReadOnlyList<JiraPerson> People, bool More);
