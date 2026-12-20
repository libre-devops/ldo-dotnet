using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// The lists a runbook's steps pick from, for one profile: each read the first time a step wants
/// it, then shared. A list the profile has no service for is null, and its steps say so.
/// </summary>
public sealed class BuilderLists
{
    private readonly Func<string, CancellationToken, Task<PickRead>>? issueTypes;
    private readonly Dictionary<string, PickList> types = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<Standing, CancellationToken, Task<PickRead>>? policies;
    private readonly Dictionary<RoleKey, PickList> rolePolicies = [];

    private readonly Func<string, string, CancellationToken, Task<JiraCreateScreen?>>? createScreens;
    private readonly Func<string, CancellationToken, Task<PickRead>>? assignable;

    // Each project and issue type's priorities, and the create screen they were read from; each
    // project's people who can be assigned. Keyed as the project and type are, whatever their case.
    private readonly Dictionary<string, PickList> priorities = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, JiraCreateScreen> screens = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PickList> assignees = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Makes the lists from what reads each.</summary>
    /// <param name="roles">Reads the eligible PIM roles; null for none.</param>
    /// <param name="workspaces">Reads the Log Analytics workspaces; null for none.</param>
    /// <param name="projects">Reads the Jira projects; null without a Jira site.</param>
    /// <param name="issues">Reads the open Jira issues; null without a Jira site.</param>
    /// <param name="issueTypes">Reads a project's issue types; null without a Jira site.</param>
    /// <param name="profiles">The app's own profiles, which a sign-in is set to; null for none.</param>
    /// <param name="openProfile">The name of the profile the builder is open on; null when there is none to name.</param>
    /// <param name="defaultWorkspace">The open profile's own Log Analytics workspace, as its settings name it; null when it has none.</param>
    /// <param name="policies">Reads a PIM role's policy; null for none.</param>
    /// <param name="createScreens">Reads what a runbook can put on a project's issue type, by the type's name; null without a Jira site.</param>
    /// <param name="assignable">Reads the people who can be given a project's issues; null without a Jira site.</param>
    /// <param name="clock">The clock a step's preview is dated by; the system's when not given.</param>
    public BuilderLists(
        Func<CancellationToken, Task<PickRead>>? roles = null,
        Func<CancellationToken, Task<PickRead>>? workspaces = null,
        Func<CancellationToken, Task<PickRead>>? projects = null,
        Func<CancellationToken, Task<PickRead>>? issues = null,
        Func<string, CancellationToken, Task<PickRead>>? issueTypes = null,
        IReadOnlyList<PickOption>? profiles = null,
        string? openProfile = null,
        string? defaultWorkspace = null,
        Func<Standing, CancellationToken, Task<PickRead>>? policies = null,
        Func<string, string, CancellationToken, Task<JiraCreateScreen?>>? createScreens = null,
        Func<string, CancellationToken, Task<PickRead>>? assignable = null,
        TimeProvider? clock = null)
    {
        this.createScreens = createScreens;
        this.assignable = assignable;
        Clock = clock ?? TimeProvider.System;
        Roles = roles is null ? null : new PickList(roles);
        Workspaces = workspaces is null ? null : new PickList(workspaces);
        Projects = projects is null ? null : new PickList(projects);
        Issues = issues is null ? null : new PickList(issues);
        this.issueTypes = issueTypes;
        Profiles = profiles is null ? null : PickList.Known(profiles);
        OpenProfile = openProfile;
        DefaultWorkspace = defaultWorkspace is { Length: > 0 } ? defaultWorkspace : null;
        this.policies = policies;
    }

    /// <summary>The app's own profiles, as the settings file names them: known, so never read.</summary>
    public PickList? Profiles { get; }

    /// <summary>The name of the profile the builder is open on, which a new sign-in is set to; null when there is none to name.</summary>
    public string? OpenProfile { get; }

    /// <summary>The open profile's own Log Analytics workspace, which a step set to the profile's default runs in; null when the profile has none.</summary>
    public string? DefaultWorkspace { get; }

    /// <summary>The PIM roles the person is eligible for.</summary>
    public PickList? Roles { get; }

    /// <summary>The Log Analytics workspaces the person can read.</summary>
    public PickList? Workspaces { get; }

    /// <summary>The Jira projects the account can see.</summary>
    public PickList? Projects { get; }

    /// <summary>The APIs the settings file names, which an HTTP request step reads: known, so never read; none when not given.</summary>
    public PickList? Apis { get; init; }

    /// <summary>The open Jira issues, most recently updated first.</summary>
    public PickList? Issues { get; }

    /// <summary>Whether Jira can be read.</summary>
    public bool HasJira => issueTypes is not null;

    /// <summary>The clock a step's preview is dated by, as a run is.</summary>
    public TimeProvider Clock { get; }

    /// <summary>How one of the app's profiles signs in, for what its sign-in is known not to reach.</summary>
    /// <param name="profile">The profile's name, as a Sign in step sets it, or null for the open profile.</param>
    /// <returns>How it signs in; null when it isn't one of the app's profiles.</returns>
    public SignInMethod? MethodOf(string? profile)
    {
        string? name = profile ?? OpenProfile;
        return Profiles?.Options.Select(option => option.Item).OfType<TenantProfile>().FirstOrDefault(each => string.Equals(each.Name, name, StringComparison.Ordinal))?.Auth;
    }

    /// <summary>Makes the lists for a profile's session, and its Jira site when it has one.</summary>
    /// <param name="session">The profile's session.</param>
    /// <param name="atlassian">The Jira site's session, or null.</param>
    /// <param name="profiles">Every profile the app has, the session's among them; the session's alone when not given.</param>
    /// <param name="clock">The clock a step's preview is dated by; the system's when not given.</param>
    /// <param name="apis">The APIs the settings file names; none when not given.</param>
    /// <returns>The lists.</returns>
    public static BuilderLists For(ProfileSession session, AtlassianSession? atlassian, IReadOnlyList<TenantProfile>? profiles = null, TimeProvider? clock = null, HttpApis? apis = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        // The open profile is always one of those a sign-in can be set to, whatever was given.
        TenantProfile open = session.Profile;
        IReadOnlyList<TenantProfile> all = profiles is null ? [open] : profiles.Any(each => each.Name == open.Name) ? profiles : [open, .. profiles];
        IReadOnlyList<PickOption> listed = BuilderReads.Profiles(all);
        BuilderLists lists = atlassian is null
            ? new BuilderLists(token => BuilderReads.RolesAsync(session.Pim, token), token => BuilderReads.WorkspacesAsync(session.Workspaces, token), profiles: listed, openProfile: open.Name, defaultWorkspace: open.Workspace?.Value, policies: PolicyAsync, clock: clock) { Apis = ApisOf(apis) }
            : new BuilderLists(
                token => BuilderReads.RolesAsync(session.Pim, token),
                token => BuilderReads.WorkspacesAsync(session.Workspaces, token),
                token => BuilderReads.ProjectsAsync(atlassian.Jira, token),
                token => BuilderReads.IssuesAsync(atlassian.Jira, token),
                (project, token) => BuilderReads.IssueTypesAsync(atlassian.Jira, project, token),
                listed,
                open.Name,
                open.Workspace?.Value,
                PolicyAsync,
                (project, type, token) => BuilderReads.CreateScreenAsync(atlassian.Jira, project, type, token),
                (project, token) => BuilderReads.AssigneesAsync(atlassian.Jira, project, token),
                clock)
            {
                Apis = ApisOf(apis),
            };

        // A list that could not be read before the person signed in is read again once they have,
        // on the thread the lists were made on: the sign-in says it changed on whichever thread did.
        // A check of a sign-in that was good already (signed in, checking, signed in) reads nothing.
        UiThread home = new();
        bool microsoft = session.SignIn.Status.State == SignInState.SignedIn;
        session.SignIn.StatusChanged += (_, _) =>
        {
            SignInState state = session.SignIn.Status.State;
            if (state is SignInState.Checking or SignInState.SigningIn)
            {
                return;
            }

            bool before = microsoft;
            microsoft = state == SignInState.SignedIn;
            if (microsoft && !before)
            {
                home.Run(lists.ReadMicrosoftAgain);
            }
        };
        if (atlassian is not null)
        {
            bool jira = atlassian.SignIn.Status.State == AtlassianState.SignedIn;
            atlassian.SignIn.StatusChanged += (_, _) =>
            {
                AtlassianState state = atlassian.SignIn.Status.State;
                if (state == AtlassianState.Checking)
                {
                    return;
                }

                bool before = jira;
                jira = state == AtlassianState.SignedIn;
                if (jira && !before)
                {
                    home.Run(lists.ReadJiraAgain);
                }
            };
        }

        return lists;

        Task<PickRead> PolicyAsync(Standing role, CancellationToken token) => BuilderReads.RolePolicyAsync(session.Pim, role, token);
    }

    /// <summary>The APIs the settings file names, as a step picks one: by its id, with its base URL to tell it apart.</summary>
    /// <param name="apis">The APIs, or null for none.</param>
    /// <returns>The list, known: there is nothing to read.</returns>
    public static PickList ApisOf(HttpApis? apis) =>
        PickList.Known([.. (apis?.All ?? []).Select(api => new PickOption(api.Id, api.Name, api.BaseUrl.AbsoluteUri, api))]);

    /// <summary>Reads again the profile's lists that a step wanted and that could not be read, or only in part: its roles, their policies and its workspaces.</summary>
    public void ReadMicrosoftAgain()
    {
        _ = Roles?.AgainAsync();
        _ = Workspaces?.AgainAsync();
        foreach (PickList list in rolePolicies.Values)
        {
            _ = list.AgainAsync();
        }
    }

    /// <summary>Reads again Jira's lists that a step wanted and that could not be read: its projects, each one's issue types, priorities and people who can be assigned, and its open issues.</summary>
    public void ReadJiraAgain()
    {
        _ = Projects?.AgainAsync();
        _ = Issues?.AgainAsync();
        foreach (PickList list in types.Values.Concat(priorities.Values).Concat(assignees.Values))
        {
            _ = list.AgainAsync();
        }
    }

    /// <summary>What a PIM role's policy asks of an activation, read once for each role: the list's one entry holds its settings.</summary>
    /// <param name="role">The role, as the roles list read it.</param>
    /// <returns>The list, or null when the profile has no PIM.</returns>
    public PickList? RolePolicy(Standing role)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (policies is null)
        {
            return null;
        }

        if (!rolePolicies.TryGetValue(role.Key, out PickList? list))
        {
            list = new PickList(token => policies(role, token));
            rolePolicies[role.Key] = list;
        }

        return list;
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

    /// <summary>The priorities a project's issue type takes, read once for each project and type with its create screen.</summary>
    /// <param name="project">The project's key; empty for none chosen.</param>
    /// <param name="type">The issue type's name; empty for none chosen.</param>
    /// <returns>The list, or null without a Jira site, a project or a type.</returns>
    public PickList? Priorities(string project, string type)
    {
        (string key, string kind) = (project.Trim(), type.Trim());
        if (createScreens is null || key.Length == 0 || kind.Length == 0)
        {
            return null;
        }

        string pair = $"{key}|{kind}";
        if (!priorities.TryGetValue(pair, out PickList? list))
        {
            list = new PickList(async token =>
            {
                JiraCreateScreen? screen = await createScreens(key, kind, token);
                if (screen is null)
                {
                    screens.Remove(pair);
                }
                else
                {
                    screens[pair] = screen;
                }

                return BuilderReads.Priorities(screen);
            });
            priorities[pair] = list;
        }

        return list;
    }

    /// <summary>What a runbook can put on a project's issue type, as its priorities were last read with; null before they are, or when the project has no such type.</summary>
    /// <param name="project">The project's key.</param>
    /// <param name="type">The issue type's name.</param>
    /// <returns>The create screen, or null.</returns>
    public JiraCreateScreen? CreateScreen(string project, string type) =>
        screens.GetValueOrDefault($"{project.Trim()}|{type.Trim()}");

    /// <summary>The people who can be given a project's issues, read once for each project.</summary>
    /// <param name="project">The project's key; empty for none chosen.</param>
    /// <returns>The list, or null without a Jira site or a project.</returns>
    public PickList? Assignees(string project)
    {
        string key = project.Trim();
        if (assignable is null || key.Length == 0)
        {
            return null;
        }

        if (!assignees.TryGetValue(key, out PickList? list))
        {
            list = new PickList(token => assignable(key, token));
            assignees[key] = list;
        }

        return list;
    }
}
