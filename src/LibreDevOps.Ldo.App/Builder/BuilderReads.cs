using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// Reads what a runbook's steps can pick from the profile: its eligible PIM roles, its Log
/// Analytics workspaces, and Jira's projects, issue types and open issues. Each only reads. The
/// profiles themselves are the settings file's, so they are listed without asking anything.
/// </summary>
public static class BuilderReads
{
    /// <summary>The most open issues the issue list holds.</summary>
    public const int MostIssues = 50;

    private static readonly PimArea[] Areas = [PimArea.Entra, PimArea.Groups, PimArea.Azure];

    /// <summary>The app's profiles as a sign-in step picks them, in the settings file's order.</summary>
    /// <param name="profiles">The profiles.</param>
    /// <returns>The profiles, each kept by its name, with how it signs in and what it points at.</returns>
    public static IReadOnlyList<PickOption> Profiles(IReadOnlyList<TenantProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        return [.. profiles.Select(profile =>
        {
            ProfileChoice choice = ProfileChoice.Of(profile, isCurrent: false);
            string detail = AppTexts.BuilderPickProfileDetail.Format(new TextValue("method", choice.MethodText), new TextValue("target", choice.TargetText));
            return new PickOption(profile.Name, profile.Name, detail, profile);
        })];
    }

    /// <summary>Reads the roles the person is eligible for, in every area.</summary>
    /// <param name="pim">The profile's PIM reader.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The roles, each with the scope a step names it by; what could not be read, by area.</returns>
    public static async Task<PickRead> RolesAsync(PimReader pim, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pim);
        AreaRead[] reads = await Task.WhenAll(Areas.Select(area => pim.ReadAreaAsync(area, cancellationToken)));
        List<Standing> eligible = [.. reads.SelectMany(read => read.Roles).Where(standing => standing.Eligible is not null)];
        List<PickOption> options = [.. eligible.Select(standing => Role(standing, eligible))];
        string[] warnings = [.. reads.Where(read => read.Warning is not null).Select(read => AppTexts.BuilderPickRolesPart.Format(
            new TextValue("area", PimRoleRowViewModel.AreaName(read.Area)),
            new TextValue("problem", string.Join(' ', new[] { read.Warning!.Text, read.Warning.Hint }.OfType<string>()))))];
        return new PickRead(options, warnings.Length > 0 ? string.Join(' ', warnings) : null);
    }

    /// <summary>
    /// Reads what a role's PIM policy asks of an activation: its maximum duration, and whether it
    /// requires a ticket number or approval. Only reads.
    /// </summary>
    /// <param name="pim">The profile's PIM reader.</param>
    /// <param name="role">The role, as the roles list read it.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The policy, as the one entry, its item the settings; or, when it could not be read, nothing and why.</returns>
    public static async Task<PickRead> RolePolicyAsync(PimReader pim, Standing role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pim);
        ArgumentNullException.ThrowIfNull(role);
        SettingsRead read = await pim.ReadSettingsAsync(role, cancellationToken);
        return read.Settings is { } settings
            ? new PickRead([new PickOption(role.Key.ToString(), role.Name, string.Empty, settings)])
            : new PickRead([], AppTexts.BuilderPimPolicyUnread.Format(
                new TextValue("role", role.Name),
                new TextValue("problem", read.Problem is { } problem ? string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>()) : string.Empty)));
    }

    /// <summary>Reads the Log Analytics workspaces the person can read.</summary>
    /// <param name="workspaces">The profile's workspace finder.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The workspaces, each kept by its name, or by its resource ID where another has the name.</returns>
    public static async Task<PickRead> WorkspacesAsync(WorkspaceFinder workspaces, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workspaces);
        IReadOnlyList<Workspace> all = await workspaces.ListAsync(cancellationToken);
        return new PickRead([.. all.Select(workspace => new PickOption(
            all.Count(other => string.Equals(other.Name, workspace.Name, StringComparison.OrdinalIgnoreCase)) == 1 ? workspace.Name : workspace.ResourceId,
            workspace.Name,
            AppTexts.BuilderPickWorkspaceDetail.Format(new TextValue("group", Group(workspace.ResourceId))),
            workspace))]);
    }

    /// <summary>Reads the Jira projects the account can see.</summary>
    /// <param name="jira">The site's Jira client.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The projects, each kept by its key.</returns>
    public static async Task<PickRead> ProjectsAsync(JiraClient jira, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jira);
        IReadOnlyList<JiraProject> projects = await jira.ProjectsAsync(cancellationToken);
        return new PickRead([.. projects.Select(project => new PickOption(project.Key, project.Key, project.Name, project))]);
    }

    /// <summary>Reads the issue types a project offers for a new issue.</summary>
    /// <param name="jira">The site's Jira client.</param>
    /// <param name="project">The project's key.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The types, each kept by its name.</returns>
    public static async Task<PickRead> IssueTypesAsync(JiraClient jira, string project, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jira);
        IReadOnlyList<JiraIssueType> types = await jira.IssueTypesAsync(project, cancellationToken);
        return new PickRead([.. types.Select(type => new PickOption(type.Name, type.Name, string.Empty, type))]);
    }

    /// <summary>Reads what a runbook can put on an issue type's create screen in a project.</summary>
    /// <param name="jira">The site's Jira client.</param>
    /// <param name="project">The project's key.</param>
    /// <param name="type">The issue type, by its name, whatever its case.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The screen, or null when the project has no issue type of that name.</returns>
    public static async Task<JiraCreateScreen?> CreateScreenAsync(JiraClient jira, string project, string type, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jira);
        ArgumentNullException.ThrowIfNull(type);
        IReadOnlyList<JiraIssueType> types = await jira.IssueTypesAsync(project, cancellationToken);
        JiraIssueType? kind = types.FirstOrDefault(each => string.Equals(each.Name, type.Trim(), StringComparison.OrdinalIgnoreCase));
        return kind is null ? null : new JiraCreateScreen(await jira.CreateFieldsAsync(project, kind.Id, cancellationToken));
    }

    /// <summary>The priorities an issue type's create screen takes, in Jira's order.</summary>
    /// <param name="screen">The screen, or null when the project has no such issue type.</param>
    /// <returns>The priorities, each kept by its name; with no screen, none, and why.</returns>
    public static PickRead Priorities(JiraCreateScreen? screen) => screen is null
        ? new PickRead([], AppTexts.BuilderPickPrioritiesNoType.Format())
        : new PickRead([.. screen.Priorities.Select(priority => new PickOption(priority.Name, priority.Name, string.Empty, priority))]);

    /// <summary>Reads the people who can be given a project's issues.</summary>
    /// <param name="jira">The site's Jira client.</param>
    /// <param name="project">The project's key.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The people, each kept by their account ID, with their email address when Jira gives it; when there are more than were read, a warning.</returns>
    public static async Task<PickRead> AssigneesAsync(JiraClient jira, string project, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jira);
        JiraPeople found = await jira.AssignableAsync(project, cancellationToken);
        return new PickRead(
            [.. found.People.Select(person => new PickOption(person.AccountId, person.DisplayName, person.Email ?? string.Empty, person))],
            found.More ? AppTexts.BuilderPickAssigneesMore.Format(new TextValue("count", JiraClient.MostAssignable)) : null);
    }

    /// <summary>Reads the open issues, most recently updated first.</summary>
    /// <param name="jira">The site's Jira client.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>Up to <see cref="MostIssues"/> issues, each kept by its key.</returns>
    public static async Task<PickRead> IssuesAsync(JiraClient jira, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jira);
        JiraSearch found = await jira.SearchAsync(null, MostIssues, cancellationToken);
        return new PickRead([.. found.Issues.Select(issue => new PickOption(issue.Key, issue.Key, issue.Summary, issue))]);
    }

    /// <summary>
    /// The scope a step names a role by, when its name alone could be another's: always for a
    /// group's access (member or owner) and an Azure role, and for an Entra role eligible at more
    /// than one scope. The scope's name, or its place where two share the name.
    /// </summary>
    /// <param name="standing">The role.</param>
    /// <param name="eligible">Every role the person is eligible for.</param>
    /// <returns>The scope, or null when the name is enough.</returns>
    public static string? ScopeFor(Standing standing, IReadOnlyCollection<Standing> eligible)
    {
        ArgumentNullException.ThrowIfNull(standing);
        ArgumentNullException.ThrowIfNull(eligible);
        List<Standing> named = [.. eligible.Where(other => other.Key.Area == standing.Key.Area && string.Equals(other.Role, standing.Role, StringComparison.OrdinalIgnoreCase))];
        if (standing.Key.Area == PimArea.Entra && named.Count <= 1)
        {
            return null;
        }

        return named.Count(other => string.Equals(other.Scope, standing.Scope, StringComparison.OrdinalIgnoreCase)) > 1 ? standing.Place : standing.Scope;
    }

    private static PickOption Role(Standing standing, List<Standing> eligible)
    {
        PimArea area = standing.Key.Area;
        string? scope = ScopeFor(standing, eligible);
        string where = PimRoleRowViewModel.AreaName(area);
        string detail = area == PimArea.Groups
            ? where
            : AppTexts.BuilderPickRoleDetail.Format(new TextValue("area", where), new TextValue("scope", PimRoleRowViewModel.ScopeName(area, standing.Scope)));
        return new PickOption($"{RunbookJson.AreaName(area)}|{standing.Role}|{scope}", standing.Name, detail, new PimPick(standing, scope));
    }

    // A resource ID names its group after "resourceGroups/".
    private static string Group(string resourceId)
    {
        string[] parts = resourceId.Split('/', StringSplitOptions.RemoveEmptyEntries);
        int at = Array.FindIndex(parts, part => part.Equals("resourceGroups", StringComparison.OrdinalIgnoreCase));
        return at >= 0 && at + 1 < parts.Length ? parts[at + 1] : resourceId;
    }
}
