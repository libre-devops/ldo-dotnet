using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Tests.Pim;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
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
}
