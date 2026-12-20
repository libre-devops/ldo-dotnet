namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>A field on an issue type's create screen, as Jira's create metadata gives it.</summary>
/// <param name="Id">Its id, such as summary, priority or customfield_10001.</param>
/// <param name="Name">Its name, as Jira shows it, such as Priority or Team.</param>
/// <param name="Required">Whether an issue can't be created without it.</param>
/// <param name="HasDefault">Whether Jira fills it in when a request leaves it out.</param>
/// <param name="Type">What it holds, as its schema says: string, priority, user, array...</param>
/// <param name="Allowed">Its fixed choices, in Jira's order; none for a field that has none.</param>
public sealed record JiraField(string Id, string Name, bool Required, bool HasDefault, string Type, IReadOnlyList<JiraFieldValue> Allowed)
{
    /// <summary>The choice Jira gives it when a request leaves it out, when it says which; else null.</summary>
    public JiraFieldValue? Default { get; init; }

    /// <summary>Whether an issue can't be created unless the request sets it: required, and Jira has no default for it.</summary>
    public bool Needed => Required && !HasDefault;
}
