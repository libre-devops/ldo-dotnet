namespace LibreDevOps.Ldo.App.Builder;

/// <summary>One thing a step can pick: a role, a workspace, a Jira issue or project.</summary>
/// <param name="Value">What the runbook keeps when it is picked.</param>
/// <param name="Text">Its name.</param>
/// <param name="Detail">What tells it apart, such as where it is; may be empty.</param>
/// <param name="Item">What it was read from, for the step to take what it needs; null for one the app offers itself.</param>
public sealed record PickOption(string Value, string Text, string Detail, object? Item = null)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its name, then its detail.</returns>
    public override string ToString() => Detail.Length > 0 ? $"{Text}, {Detail}" : Text;

    /// <summary>Whether it has a detail to show under its name.</summary>
    public bool HasDetail => Detail.Length > 0;
}
