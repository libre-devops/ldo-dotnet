using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Tests.Pim;
using LibreDevOps.Ldo.App.Tests.Shell;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderListsTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public BuilderListsTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_profile_without_a_jira_site_lists_its_roles_and_workspaces_and_nothing_from_jira()
    {
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), null);

        Assert.AreEqual((false, null, null, null), (lists.HasJira, lists.Projects, lists.Issues, lists.IssueTypes("SOC")));
        await lists.Roles!.WantAsync();
        await lists.Workspaces!.WantAsync();
        Assert.AreEqual((12, 2), (lists.Roles.Options.Count, lists.Workspaces.Options.Count));
        Assert.IsEmpty(network.Asked.Where(asked => asked.Contains("atlassian", StringComparison.Ordinal)));
    }

    // A role's policy is read once, the first time a step wants it, whichever step asks.
    [TestMethod]
    public async Task A_roles_policy_is_one_list_for_each_role_read_once()
    {
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), null);
        await lists.Roles!.WantAsync();
        Standing[] roles = [.. lists.Roles.Options.Select(option => ((PimPick)option.Item!).Standing)];

        PickList reader = lists.RolePolicy(roles.Single(role => role.Role == "Security Reader"))!;
        await reader.WantAsync();
        await lists.RolePolicy(roles.Single(role => role.Role == "Security Reader"))!.WantAsync();

        Assert.AreSame(reader, lists.RolePolicy(roles.Single(role => role.Role == "Security Reader")));
        Assert.AreNotSame(reader, lists.RolePolicy(roles.Single(role => role.Role == "Global Reader")));
        Assert.AreEqual("PT8H", ((PimSettings)reader.Options.Single().Item!).MaxActivation);
        Assert.AreEqual(1, network.Asked.Count(asked => asked.Contains("roleManagementPolicyAssignments", StringComparison.Ordinal)));
        Assert.IsNull(new BuilderLists().RolePolicy(roles[0]));
    }

    [TestMethod]
    public void The_apps_profiles_are_known_without_asking_anything_and_the_open_one_is_always_among_them()
    {
        BuilderLists alone = BuilderLists.For(sessions.For(DemoTenant.Profile), null);
        BuilderLists every = BuilderLists.For(sessions.For(DemoTenant.CliProfile), null, DemoTenant.Profiles);
        BuilderLists missing = BuilderLists.For(sessions.For(DemoTenant.CliProfile), null, [DemoTenant.Profile]);

        Assert.AreEqual(("contoso-demo", "contoso-demo"), (alone.OpenProfile, string.Join(' ', alone.Profiles!.Options.Select(option => option.Value))));
        Assert.AreEqual(("contoso-demo-cli", "contoso-demo contoso-demo-cli"), (every.OpenProfile, string.Join(' ', every.Profiles!.Options.Select(option => option.Value))));
        Assert.AreEqual("contoso-demo-cli contoso-demo", string.Join(' ', missing.Profiles!.Options.Select(option => option.Value)));
        Assert.AreEqual((true, true, false), (every.Profiles.IsKnown, every.Profiles.IsRead, every.Profiles.RefreshCommand.CanExecute(null)));
        Assert.AreEqual((null, null), (new BuilderLists().Profiles, new BuilderLists().OpenProfile));
        Assert.IsEmpty(network.Asked);
    }

    // The settings file's APIs are known to the app: listed by name with the base URL beside it,
    // read from nothing, with or without a Jira site. None is an empty list, which says so.
    [TestMethod]
    public void The_settings_files_apis_are_known_without_asking_anything()
    {
        BuilderLists withJira = BuilderLists.For(sessions.For(DemoTenant.Profile), new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network)), apis: DemoTenant.Apis(clock, network));
        BuilderLists without = BuilderLists.For(sessions.For(DemoTenant.Profile), null, apis: DemoTenant.Apis(clock, network));
        BuilderLists none = BuilderLists.For(sessions.For(DemoTenant.Profile), null);

        Assert.AreEqual("cmdb:CMDB:https://cmdb.contoso.example/api/", string.Join(' ', withJira.Apis!.Options.Select(option => $"{option.Value}:{option.Text}:{option.Detail}")));
        Assert.AreEqual((true, true, true), (without.Apis!.IsKnown, without.Apis.IsRead, without.Apis.Options.Count == 1));
        Assert.AreEqual((true, 0), (none.Apis!.IsKnown, none.Apis.Options.Count));
        Assert.IsEmpty(network.Asked);
    }

    // How a profile signs in decides what its sign-in is known not to reach.
    [TestMethod]
    public void Each_of_the_apps_profiles_says_how_it_signs_in_and_one_not_among_them_says_nothing()
    {
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.CliProfile), null, DemoTenant.Profiles);

        Assert.AreEqual(SignInMethod.AzureCli, lists.MethodOf(null));
        Assert.AreEqual(SignInMethod.Interactive, lists.MethodOf(DemoTenant.Profile.Name));
        Assert.IsNull(lists.MethodOf("contoso-elsewhere"));
        Assert.IsNull(new BuilderLists().MethodOf(null));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task With_a_jira_site_each_projects_issue_types_are_read_once_and_no_project_has_none()
    {
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira);

        PickList soc = lists.IssueTypes("SOC")!;

        Assert.IsTrue(lists.HasJira);
        Assert.AreSame(soc, lists.IssueTypes(" soc "));
        Assert.AreNotSame(soc, lists.IssueTypes("OPS"));
        Assert.IsNull(lists.IssueTypes(" "));
        await soc.WantAsync();
        await lists.Projects!.WantAsync();
        await lists.Issues!.WantAsync();
        Assert.AreEqual(("Task", 2, 7), (soc.Options[0].Value, lists.Projects.Options.Count, lists.Issues.Options.Count));
    }

    // Priorities are read with the type's create screen, once for each project and type, and the screen is kept for the step's checks.
    [TestMethod]
    public async Task With_a_jira_site_each_types_priorities_and_each_projects_people_are_read_once()
    {
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira, clock: clock);

        PickList priorities = lists.Priorities("SOC", "Incident")!;
        PickList people = lists.Assignees("SOC")!;

        Assert.AreSame(priorities, lists.Priorities(" soc ", "incident"));
        Assert.AreNotSame(priorities, lists.Priorities("SOC", "Task"));
        Assert.AreSame(people, lists.Assignees("soc"));
        Assert.AreEqual((null, null, null), (lists.Priorities(" ", "Task"), lists.Priorities("SOC", " "), lists.Assignees(" ")));
        Assert.IsNull(lists.CreateScreen("SOC", "Incident"), "Nothing is known before the screen is read.");
        await priorities.WantAsync();
        await people.WantAsync();
        Assert.AreEqual(("Highest", "Team", 4), (priorities.Options[0].Value, lists.CreateScreen("soc", " Incident ")!.Unsettable[0], people.Options.Count));
        Assert.AreSame(clock, lists.Clock);
    }

    [TestMethod]
    public async Task A_type_the_project_lacks_has_no_screen_and_says_to_select_one()
    {
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira);

        PickList priorities = lists.Priorities("SOC", "Epic")!;
        await priorities.WantAsync();

        Assert.AreEqual((0, false, null), (priorities.Options.Count, priorities.IsWhole, lists.CreateScreen("SOC", "Epic")));
        Assert.AreEqual("Select a project and an issue type first.", priorities.ProblemText);
        Assert.AreSame(TimeProvider.System, lists.Clock);
    }

    [TestMethod]
    public void Without_a_jira_site_there_are_no_priorities_or_people()
    {
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), null);

        Assert.AreEqual((null, null, null), (lists.Priorities("SOC", "Task"), lists.Assignees("SOC"), lists.CreateScreen("SOC", "Task")));
    }

    // The profile's own workspace is what a stale tables check left to "Profile default" runs in.
    [TestMethod]
    public void The_open_profiles_own_workspace_is_known_and_a_profile_without_one_has_none()
    {
        Assert.AreEqual(DemoTenant.WorkspaceId, BuilderLists.For(sessions.For(DemoTenant.Profile), null).DefaultWorkspace);
        Assert.IsNull(BuilderLists.For(sessions.For(DemoTenant.Profile with { Name = "bare", Workspace = null }), null).DefaultWorkspace);
        Assert.AreEqual((null, null), (new BuilderLists().DefaultWorkspace, new BuilderLists(defaultWorkspace: string.Empty).DefaultWorkspace));
    }

    // The builder is often opened before the person has signed in, when every list fails. Signing
    // in reads again what a step wanted, so nobody has to press Refresh on each list.
    [TestMethod]
    public async Task Signing_in_reads_again_the_lists_a_step_wanted_and_could_not_have()
    {
        ScriptedCredentials credentials = new(clock, network.Me, TokenAnswer.NeedsPerson);
        using ProfileSessions signedOut = new(DemoTenant.Parts(clock, network) with { Credentials = credentials });
        ProfileSession session = signedOut.For(DemoTenant.Profile);
        _ = await session.SignIn.CheckAsync(CancellationToken.None);
        BuilderLists lists = BuilderLists.For(session, null);

        await lists.Roles!.WantAsync();

        // Each area says it could not be read, so the list is there, empty and not whole.
        Assert.AreEqual((false, 0, true), (lists.Roles.IsWhole, lists.Roles.Options.Count, lists.Roles.HasStatus));

        // Still signed out after a check: nothing is read for that.
        _ = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((false, false), (lists.Roles.IsLoading, lists.Roles.IsWhole));

        _ = await session.SignIn.SignInAsync(null, CancellationToken.None);

        Assert.IsTrue(lists.Roles.IsLoading || lists.Roles.IsWhole, "Signing in started the read: nobody asked for it again.");
        await lists.Roles.WantAsync();
        Assert.AreEqual((true, 12, string.Empty), (lists.Roles.IsWhole, lists.Roles.Options.Count, lists.Roles.StatusText));
        Assert.IsFalse(lists.Workspaces!.IsRead, "No step wanted the workspaces: they are not read for a sign-in.");

        // Signed in already, a check that finds the same reads nothing again.
        int asked = network.Asked.Count;
        _ = await session.SignIn.CheckAsync(CancellationToken.None);
        lists.ReadMicrosoftAgain();

        Assert.IsEmpty(network.Asked.Skip(asked).Where(url => url.Contains("roleEligibility", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public async Task A_jira_token_added_reads_again_the_jira_lists_a_step_wanted_and_could_not_have()
    {
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network) with { Secrets = new MemorySecretStore() });
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira);
        PickList types = lists.IssueTypes("SOC")!;

        await lists.Projects!.WantAsync();
        await types.WantAsync();

        Assert.AreEqual((false, false), (lists.Projects.IsRead, types.IsRead));

        _ = await jira.SignIn.UseTokenAsync(DemoJiraSite.Token, CancellationToken.None);

        Assert.IsTrue(lists.Projects.IsLoading || lists.Projects.IsRead, "The token started the read: nobody asked for it again.");
        Assert.IsTrue(types.IsLoading || types.IsRead, "And each project's issue types with it.");
        await lists.Projects.AgainAsync();
        await types.AgainAsync();
        Assert.AreEqual((2, "Task", false), (lists.Projects.Options.Count, types.Options[0].Value, lists.Issues!.IsRead));
    }

    [TestMethod]
    public async Task A_jira_token_added_reads_again_the_priorities_and_people_a_step_wanted_and_could_not_have()
    {
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network) with { Secrets = new MemorySecretStore() });
        BuilderLists lists = BuilderLists.For(sessions.For(DemoTenant.Profile), jira);
        PickList priorities = lists.Priorities("SOC", "Task")!;
        PickList people = lists.Assignees("SOC")!;
        await priorities.WantAsync();
        await people.WantAsync();

        _ = await jira.SignIn.UseTokenAsync(DemoJiraSite.Token, CancellationToken.None);
        await priorities.AgainAsync();
        await people.AgainAsync();

        Assert.AreEqual((5, 4), (priorities.Options.Count, people.Options.Count));
        Assert.IsNotNull(lists.CreateScreen("SOC", "Task"));
    }
}
