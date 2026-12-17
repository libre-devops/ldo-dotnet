namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A Jira project the account can see.</summary>
/// <param name="Key">Its key, which its issues' keys start with.</param>
/// <param name="Id">Its id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Type">What kind it is: software, service_desk or business.</param>
public sealed record JiraProject(string Key, string Id, string Name, string Type)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its name.</returns>
    public override string ToString() => Name;
}
