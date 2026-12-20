namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>One of a field's fixed choices, such as the priority High.</summary>
/// <param name="Id">Its id, which a request names it by.</param>
/// <param name="Name">Its name, as Jira shows it.</param>
public sealed record JiraFieldValue(string Id, string Name);
