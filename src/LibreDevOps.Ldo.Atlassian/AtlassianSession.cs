using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian;

/// <summary>One Atlassian profile at work: its Jira client and its sign-in. Nothing is asked of the site until something is read.</summary>
public sealed class AtlassianSession
{
    /// <summary>Makes the session.</summary>
    /// <param name="profile">The profile.</param>
    /// <param name="parts">What it runs on.</param>
    public AtlassianSession(AtlassianProfile profile, AtlassianParts parts)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(parts);
        Profile = profile;
        ApiClient api = new(JiraApi.Options(profile.Site, parts.UserAgent, parts.Http), parts.Transport, new ApiTokenSource(profile, parts.Secrets), parts.Clock);
        Jira = new JiraClient(api);
        SignIn = new AtlassianSignIn(profile, parts.Secrets, Jira);
        Comments = new JiraComments(Jira, parts.Clock);
        NewIssues = new JiraNewIssues(Jira, parts.Clock);
        Plans = new JiraPlanner(Jira, parts.Clock);
        Changes = new JiraSender(Jira);
    }

    /// <summary>The profile.</summary>
    public AtlassianProfile Profile { get; }

    /// <summary>Reads Jira as the profile's account.</summary>
    public JiraClient Jira { get; }

    /// <summary>Whether the profile's token is kept, and taken.</summary>
    public AtlassianSignIn SignIn { get; }

    /// <summary>Comments added to issues, under the change rules.</summary>
    public JiraComments Comments { get; }

    /// <summary>Issues raised by runbooks, under the change rules.</summary>
    public JiraNewIssues NewIssues { get; }

    /// <summary>Plans changes to issues: who has them, their status, labels and comments.</summary>
    public JiraPlanner Plans { get; }

    /// <summary>Sends the changes planned, one request at a time.</summary>
    public JiraSender Changes { get; }
}
