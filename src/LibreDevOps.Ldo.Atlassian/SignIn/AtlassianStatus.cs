using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Atlassian.SignIn;

/// <summary>Where an Atlassian profile's sign-in stands, who it reads as, and what went wrong.</summary>
/// <param name="State">Where it stands.</param>
/// <param name="Who">The account, when signed in.</param>
/// <param name="Problem">What went wrong, when it did.</param>
public sealed record AtlassianStatus(AtlassianState State, JiraPerson? Who, Problem? Problem)
{
    /// <summary>Not looked at yet.</summary>
    public static AtlassianStatus NotChecked { get; } = new(AtlassianState.NotChecked, null, null);

    /// <summary>Whether a token was kept when this was seen: false until a check has looked, so nothing has to read the secret store to show it.</summary>
    public bool TokenKept { get; init; }
}
