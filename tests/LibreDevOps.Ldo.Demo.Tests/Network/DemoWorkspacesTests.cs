using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoWorkspacesTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoWorkspacesTests()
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
    public async Task The_made_up_tenant_lists_two_workspaces_the_sentinel_one_holding_its_tables()
    {
        WorkspaceFinder finder = sessions.For(DemoTenant.Profile).Workspaces;

        IReadOnlyList<Workspace> all = await finder.ListAsync(CancellationToken.None);

        Assert.AreEqual("law-contoso-platform law-contoso-sentinel", string.Join(' ', all.Select(workspace => workspace.Name)));
        Assert.AreEqual(DemoTenant.WorkspaceId, all[1].WorkspaceId);
        StringAssert.EndsWith(all[1].ResourceId, "/resourceGroups/rg-contoso-soc/providers/Microsoft.OperationalInsights/workspaces/law-contoso-sentinel", StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task A_workspace_is_found_by_name_and_another_resource_graph_query_is_left_to_the_rest()
    {
        WorkspaceFinder finder = sessions.For(DemoTenant.Profile).Workspaces;

        Workspace found = await finder.FindAsync(WorkspaceRef.Parse("law-contoso-sentinel"), CancellationToken.None);

        Assert.AreEqual(DemoTenant.WorkspaceId, found.WorkspaceId);
        using HttpRequestMessage other = new(HttpMethod.Post, "https://management.azure.com/providers/Microsoft.ResourceGraph/resources?api-version=2022-10-01")
        {
            Content = new StringContent("""{"query": "resources | where type =~ 'microsoft.compute/virtualmachines'"}"""),
        };
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(other, CancellationToken.None));
    }
}
