namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>What one request changes about an issue, in the order they are sent.</summary>
public enum JiraChangeKind
{
    /// <summary>Who has it: a PUT on its assignee, which done twice is done once.</summary>
    Assignee,

    /// <summary>Its labels: a PUT on the issue adding and removing each, which done twice is done once.</summary>
    Labels,

    /// <summary>Its status, by a transition: a POST, never sent twice, as a second may move it on again.</summary>
    Status,

    /// <summary>A comment: a POST, never sent twice, as a second would be there twice.</summary>
    Comment,
}
