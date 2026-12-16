namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>An Atlassian account, as Jira shows it.</summary>
/// <param name="AccountId">Its id, which Jira names it by in a request.</param>
/// <param name="DisplayName">Its name.</param>
/// <param name="Email">Its email, when the account lets it be seen.</param>
public sealed record JiraPerson(string AccountId, string DisplayName, string? Email);
