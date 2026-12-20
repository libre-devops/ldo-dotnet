using System.Net;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Tests.Pim;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderReadsTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly AtlassianSession jira;

    public BuilderReadsTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        jira = new AtlassianSession(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void The_apps_profiles_are_listed_by_name_with_how_each_signs_in_and_what_it_points_at()
    {
        TenantProfile pinned = new("soc", DemoTenant.TenantId, SignInMethod.AzureCli, Cloud.Public) { SubscriptionId = "cccccccc-0000-0000-0000-000000000001" };

        IReadOnlyList<PickOption> listed = BuilderReads.Profiles([DemoTenant.Profile, pinned]);

        Assert.AreEqual(
            $"contoso-demo: Interactive, tenant {DemoTenant.TenantId}|soc: Azure CLI, subscription cccccccc-0000-0000-0000-000000000001",
            string.Join('|', listed.Select(option => $"{option.Value}: {option.Detail}")));
        Assert.AreEqual(("soc", "soc, Azure CLI, subscription cccccccc-0000-0000-0000-000000000001"), (listed[1].Text, listed[1].ToString()));
        Assert.AreSame(pinned, listed[1].Item);
        Assert.IsEmpty(BuilderReads.Profiles([]));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task Every_eligible_role_is_listed_named_by_its_scope_where_its_name_is_not_enough()
    {
        PickRead roles = await BuilderReads.RolesAsync(sessions.For(DemoTenant.Profile).Pim, CancellationToken.None);

        Assert.IsNull(roles.Warning);
        Assert.HasCount(12, roles.Options);
        Assert.IsTrue(roles.Options.All(option => option.Item is PimPick { Standing.Eligible: not null }));
        PickOption reader = roles.Options.Single(option => option.Text == "Security Reader");
        Assert.AreEqual(("entra|Security Reader|", "Entra, Directory", null), (reader.Value, reader.Detail, ((PimPick)reader.Item!).Scope));
        PickOption owner = roles.Options.Single(option => option.Text == "owner of Contoso Platform Admins");
        Assert.AreEqual(("groups|owner|Contoso Platform Admins", "Groups"), (owner.Value, owner.Detail));
        PickOption azure = roles.Options.Single(option => option.Text == "Owner");
        Assert.AreEqual(("azure|Owner|sub-contoso-platform-prod", "Azure, sub-contoso-platform-prod"), (azure.Value, azure.Detail));
    }

    // A role's policy is one entry holding its settings; one that couldn't be read is nothing, and why.
    [TestMethod]
    public async Task A_roles_policy_is_read_as_its_settings_or_why_it_could_not_be_read()
    {
        PimReader pim = sessions.For(DemoTenant.Profile).Pim;
        PickRead roles = await BuilderReads.RolesAsync(pim, CancellationToken.None);
        Standing contributor = roles.Options.Select(option => ((PimPick)option.Item!).Standing).Single(role => role.Role == "Contributor");

        PickRead read = await BuilderReads.RolePolicyAsync(pim, contributor, CancellationToken.None);
        PickRead unread = await BuilderReads.RolePolicyAsync(pim, Role(PimArea.Entra, "Made-up Administrator", "Directory", "/"), CancellationToken.None);

        PimSettings settings = (PimSettings)read.Options.Single().Item!;
        Assert.AreEqual((null, "PT8H", true, false), (read.Warning, settings.MaxActivation, settings.RequiresTicket, settings.RequiresApproval));
        Assert.IsEmpty(unread.Options);
        StringAssert.StartsWith(unread.Warning, "Couldn't read the PIM settings for Made-up Administrator: ", StringComparison.Ordinal);
    }

    [TestMethod]
    public void An_entra_role_is_named_by_its_scope_only_when_eligible_at_two_and_by_its_place_where_two_scopes_share_a_name()
    {
        Standing directory = Role(PimArea.Entra, "User Administrator", "Directory", "/");
        Standing unit = Role(PimArea.Entra, "User Administrator", "Helpdesk", "/administrativeUnits/1");
        Standing other = Role(PimArea.Entra, "Helpdesk Administrator", "Directory", "/");
        Standing first = Role(PimArea.Azure, "Reader", "sub-contoso", "/subscriptions/1");
        Standing second = Role(PimArea.Azure, "Reader", "sub-contoso", "/subscriptions/2");
        Standing alone = Role(PimArea.Azure, "Owner", "sub-contoso", "/subscriptions/1");
        Standing[] eligible = [directory, unit, other, first, second, alone];

        Assert.IsNull(BuilderReads.ScopeFor(other, eligible));
        Assert.AreEqual(("Directory", "Helpdesk"), (BuilderReads.ScopeFor(directory, eligible), BuilderReads.ScopeFor(unit, eligible)));
        Assert.AreEqual(("/subscriptions/1", "/subscriptions/2"), (BuilderReads.ScopeFor(first, eligible), BuilderReads.ScopeFor(second, eligible)));
        Assert.AreEqual("sub-contoso", BuilderReads.ScopeFor(alone, eligible));
    }

    [TestMethod]
    public async Task Workspaces_are_kept_by_name_and_by_resource_id_where_two_share_a_name()
    {
        PickRead demo = await BuilderReads.WorkspacesAsync(sessions.For(DemoTenant.Profile).Workspaces, CancellationToken.None);
        Assert.AreEqual("law-contoso-platform law-contoso-sentinel", string.Join(' ', demo.Options.Select(option => option.Value)));
        Assert.AreEqual("Resource group rg-contoso-soc", demo.Options[1].Detail);

        using FakeTransport fake = new();
        const string Twin = "/subscriptions/cccccccc-0000-0000-0000-000000000009/resourceGroups/rg-dev/providers/Microsoft.OperationalInsights/workspaces/law-soc";
        fake.Answer(HttpStatusCode.OK, $$$"""
            {"data": [
              {"id": "/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg-soc/providers/Microsoft.OperationalInsights/workspaces/law-soc", "name": "law-soc", "properties": {"customerId": "aaaaaaaa-0000-0000-0000-00000000a001"}},
              {"id": "{{{Twin}}}", "name": "law-soc", "properties": {"customerId": "aaaaaaaa-0000-0000-0000-00000000a002"}},
              {"id": "/x/resourceGroups", "name": "law-odd", "properties": {"customerId": "aaaaaaaa-0000-0000-0000-00000000a003"}}
            ]}
            """);
        WorkspaceFinder finder = new(new ApiClient(ResourceManagerApi.Options(Cloud.Public.ResourceManager, "ldo-dotnet/0.1.0"), fake, new FakeTokens(clock), clock));

        PickRead twins = await BuilderReads.WorkspacesAsync(finder, CancellationToken.None);

        Assert.AreEqual(Twin, twins.Options[1].Value);
        Assert.AreEqual(("law-odd", "Resource group /x/resourceGroups"), (twins.Options[2].Value, twins.Options[2].Detail));
    }

    [TestMethod]
    public async Task Jira_projects_their_issue_types_and_the_open_issues_are_listed_by_key_and_name()
    {
        PickRead projects = await BuilderReads.ProjectsAsync(jira.Jira, CancellationToken.None);
        PickRead types = await BuilderReads.IssueTypesAsync(jira.Jira, "SOC", CancellationToken.None);
        PickRead issues = await BuilderReads.IssuesAsync(jira.Jira, CancellationToken.None);

        Assert.AreEqual("OPS, IT Operations|SOC, Security Operations", string.Join('|', projects.Options));
        Assert.AreEqual("Task Bug Story Incident", string.Join(' ', types.Options.Select(option => option.Value)));
        Assert.HasCount(7, issues.Options);
        Assert.AreEqual(("SOC-1051", "SOC-1051", "Phishing campaign against finance: contain and report"), (issues.Options[0].Value, issues.Options[0].Text, issues.Options[0].Detail));
    }

    // A type's create screen is read by its name, whatever its case; a type the project lacks has none.
    [TestMethod]
    public async Task An_issue_type_s_create_screen_is_read_by_its_name_and_gives_its_priorities()
    {
        JiraCreateScreen? task = await BuilderReads.CreateScreenAsync(jira.Jira, "SOC", " task ", CancellationToken.None);
        JiraCreateScreen? epic = await BuilderReads.CreateScreenAsync(jira.Jira, "SOC", "Epic", CancellationToken.None);

        PickRead priorities = BuilderReads.Priorities(task);
        PickRead none = BuilderReads.Priorities(epic);

        Assert.IsNull(epic);
        Assert.AreEqual(("Highest High Medium Low Lowest", null), (string.Join(' ', priorities.Options.Select(option => option.Value)), priorities.Warning));
        Assert.AreEqual(new JiraFieldValue("3", "Medium"), priorities.Options[2].Item);
        Assert.AreEqual((0, "Select a project and an issue type first."), (none.Options.Count, none.Warning));
    }

    // People are kept by their account ID and shown by name, with their email address where Jira gives it.
    [TestMethod]
    public async Task The_people_who_can_be_assigned_are_kept_by_account_id_and_shown_by_name()
    {
        PickRead people = await BuilderReads.AssigneesAsync(jira.Jira, "SOC", CancellationToken.None);

        Assert.AreEqual("Avery Quinn|Sam Patel|Samira Khan|Robin Shaw", string.Join('|', people.Options.Select(option => option.Text)));
        Assert.AreEqual(("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "sam.patel@contoso.example", string.Empty), (people.Options[1].Value, people.Options[1].Detail, people.Options[2].Detail));
        Assert.IsInstanceOfType<JiraPerson>(people.Options[0].Item);
        Assert.IsNull(people.Warning);
    }

    [TestMethod]
    public async Task A_list_of_people_cut_short_says_so()
    {
        using FakeTransport fake = new();
        string page = "[" + string.Join(',', Enumerable.Range(0, 100).Select(n => $$"""{"accountId":"p{{n}}","displayName":"Person {{n}}","active":true}""")) + "]";
        for (int read = 0; read < JiraClient.MostAssignable / 100; read++)
        {
            _ = fake.Answer(HttpStatusCode.OK, page);
        }

        AtlassianSession site = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network) with { Transport = fake });

        PickRead people = await BuilderReads.AssigneesAsync(site.Jira, "SOC", CancellationToken.None);

        Assert.AreEqual((JiraClient.MostAssignable, "Showing the first 500 people who can be assigned."), (people.Options.Count, people.Warning));
    }

    [TestMethod]
    public async Task It_takes_no_nulls()
    {
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => BuilderReads.CreateScreenAsync(null!, "SOC", "Task", CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => BuilderReads.CreateScreenAsync(jira.Jira, "SOC", null!, CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => BuilderReads.AssigneesAsync(null!, "SOC", CancellationToken.None));
    }

    private static Standing Role(PimArea area, string role, string scope, string place) =>
        new(RoleKey.Of(area, role, place), role, scope, role, place, PimPages.Held("Eligible", null), null, null);
}
