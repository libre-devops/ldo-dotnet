namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A kind of issue a project takes, such as Task or Bug.</summary>
/// <param name="Id">Its id, which a new issue is sent with.</param>
/// <param name="Name">Its name, as a person writes it.</param>
public sealed record JiraIssueType(string Id, string Name);
