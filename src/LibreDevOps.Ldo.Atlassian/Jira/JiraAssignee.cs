namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Who a new issue is given to: a person by their account ID, or nobody.</summary>
/// <param name="AccountId">Their Atlassian account ID; empty for nobody.</param>
/// <param name="Name">Their name, when it is known; else null.</param>
public sealed record JiraAssignee(string AccountId, string? Name)
{
    /// <summary>Nobody: the issue is created unassigned.</summary>
    public static JiraAssignee Nobody { get; } = new(string.Empty, null);

    /// <summary>Whether it is nobody.</summary>
    public bool IsNobody => AccountId.Length == 0;
}
