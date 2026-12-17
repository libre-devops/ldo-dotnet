namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>One move an issue can make from where it stands, as the account asking.</summary>
/// <param name="Id">Its id, which is what is sent.</param>
/// <param name="Name">Its name, such as Start work.</param>
/// <param name="To">The status it leads to.</param>
/// <param name="Needs">The fields its screen will not go without: those it requires that have no default.</param>
public sealed record JiraTransition(string Id, string Name, string To, IReadOnlyList<string> Needs);
