using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// The lists a runbook's steps pick from, for one profile: each read the first time a step wants
/// it, then shared. A list the profile has no service for is null, and its steps say so.
/// </summary>
public sealed class BuilderLists
{
    private readonly Func<string, CancellationToken, Task<PickRead>>? issueTypes;
    private readonly Dictionary<string, PickList> types = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Makes the lists from what reads each.</summary>
    /// <param name="roles">Reads the eligible PIM roles; null for none.</param>
    /// <param name="workspaces">Reads the Log Analytics workspaces; null for none.</param>
    /// <param name="projects">Reads the Jira projects; null without a Jira site.</param>
    /// <param name="issues">Reads the open Jira issues; null without a Jira site.</param>
    /// <param name="issueTypes">Reads a project's issue types; null without a Jira site.</param>
    /// <param name="profiles">The app's own profiles, which a sign-in is set to; null for none.</param>
    /// <param name="openProfile">The name of the profile the builder is open on; null when there is none to name.</param>
    public BuilderLists(
        Func<CancellationToken, Task<PickRead>>? roles = null,
        Func<CancellationToken, Task<PickRead>>? workspaces = null,
        Func<CancellationToken, Task<PickRead>>? projects = null,
        Func<CancellationToken, Task<PickRead>>? issues = null,
        Func<string, CancellationToken, Task<PickRead>>? issueTypes = null,
        IReadOnlyList<PickOption>? profiles = null,
        string? openProfile = null)
    {
        Roles = roles is null ? null : new PickList(roles);
        Workspaces = workspaces is null ? null : new PickList(workspaces);
        Projects = projects is null ? null : new PickList(projects);
        Issues = issues is null ? null : new PickList(issues);
        this.issueTypes = issueTypes;
        Profiles = profiles is null ? null : PickList.Known(profiles);
        OpenProfile = openProfile;
    }

    /// <summary>The app's own profiles, as the settings file names them: known, so never read.</summary>
    public PickList? Profiles { get; }

    /// <summary>The name of the profile the builder is open on, which a new sign-in is set to; null when there is none to name.</summary>
    public string? OpenProfile { get; }

    /// <summary>The PIM roles the person is eligible for.</summary>
    public PickList? Roles { get; }

    /// <summary>The Log Analytics workspaces the person can read.</summary>
    public PickList? Workspaces { get; }

    /// <summary>The Jira projects the account can see.</summary>
    public PickList? Projects { get; }

    /// <summary>The open Jira issues, most recently updated first.</summary>
    public PickList? Issues { get; }

    /// <summary>Whether Jira can be read.</summary>
    public bool HasJira => issueTypes is not null;

    /// <summary>Makes the lists for a profile's session, and its Jira site when it has one.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="atlassian">The Jira site's session, or null.</param>
    /// <param name="profiles">Every profile the app has, the session's among them; the session's alone when not given.</param>
    /// <returns>The lists.</returns>
    public static BuilderLists For(ProfileSession session, AtlassianSession? atlassian, IReadOnlyList<TenantProfile>? profiles = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        // The open profile is always one of those a sign-in can be set to, whatever was given.
        TenantProfile open = session.Profile;
        IReadOnlyList<TenantProfile> all = profiles is null ? [open] : profiles.Any(each => each.Name == open.Name) ? profiles : [open, .. profiles];
        IReadOnlyList<PickOption> listed = BuilderReads.Profiles(all);
        return atlassian is null
            ? new BuilderLists(token => BuilderReads.RolesAsync(session.Pim, token), token => BuilderReads.WorkspacesAsync(session.Workspaces, token), profiles: listed, openProfile: open.Name)
            : new BuilderLists(
                token => BuilderReads.RolesAsync(session.Pim, token),
                token => BuilderReads.WorkspacesAsync(session.Workspaces, token),
                token => BuilderReads.ProjectsAsync(atlassian.Jira, token),
                token => BuilderReads.IssuesAsync(atlassian.Jira, token),
                (project, token) => BuilderReads.IssueTypesAsync(atlassian.Jira, project, token),
                listed,
                open.Name);
    }

    /// <summary>The issue types a project offers, read once for each project.</summary>
    /// <param name="project">The project's key; empty for none chosen.</param>
    /// <returns>The list, or null without a Jira site or a project.</returns>
    public PickList? IssueTypes(string project)
    {
        string key = project.Trim();
        if (issueTypes is null || key.Length == 0)
        {
            return null;
        }

        if (!types.TryGetValue(key, out PickList? list))
        {
            list = new PickList(token => issueTypes(key, token));
            types[key] = list;
        }

        return list;
    }
}
