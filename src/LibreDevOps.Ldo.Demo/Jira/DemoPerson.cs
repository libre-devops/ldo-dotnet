namespace LibreDevOps.Ldo.Demo.Jira;

/// <summary>One of the made-up Jira site's people.</summary>
/// <param name="AccountId">Their account's id.</param>
/// <param name="Name">Their name.</param>
/// <param name="Email">Their email, or null when they hide it.</param>
/// <param name="Active">Whether they can still sign in.</param>
/// <param name="Projects">The projects whose issues they can be given.</param>
/// <param name="AccountType">What the account is: atlassian for a person, app for an app.</param>
internal sealed record DemoPerson(string AccountId, string Name, string? Email, bool Active, IReadOnlyList<string> Projects, string AccountType = "atlassian");
