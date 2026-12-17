using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.LogAnalytics;

[TestClass]
public sealed class WorkspaceFinderTests : IDisposable
{
    internal const string ResourceId = "/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg-soc/providers/Microsoft.OperationalInsights/workspaces/law-soc";
    internal const string Found = """{"id": "/subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg-soc/providers/Microsoft.OperationalInsights/workspaces/law-soc", "name": "law-soc", "properties": {"customerId": "AAAAAAAA-0000-0000-0000-00000000A001"}}""";
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly WorkspaceFinder finder;

    public WorkspaceFinderTests() =>
        finder = new WorkspaceFinder(new ApiClient(ResourceManagerApi.Options(Cloud.Public.ResourceManager, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_workspace_id_needs_no_looking_up()
    {
        Workspace found = await finder.FindAsync(WorkspaceRef.Parse("aaaaaaaa-0000-0000-0000-00000000a001"), CancellationToken.None);

        Assert.AreEqual("aaaaaaaa-0000-0000-0000-00000000a001", found.WorkspaceId);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_resource_id_is_read_from_resource_manager()
    {
        network.Answer(HttpStatusCode.OK, Found);

        Workspace found = await finder.FindAsync(WorkspaceRef.Parse(ResourceId), CancellationToken.None);

        Assert.AreEqual(("law-soc", ResourceId, "aaaaaaaa-0000-0000-0000-00000000a001"), (found.Name, found.ResourceId, found.WorkspaceId));
        Assert.AreEqual("https://management.azure.com" + ResourceId + "?api-version=2023-09-01", network.Sent.Single().Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_resource_id_resource_manager_does_not_know_is_not_found()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "ResourceNotFound", "message": "Not found."}}""");

        NotFoundException error = await Assert.ThrowsExactlyAsync<NotFoundException>(() => finder.FindAsync(WorkspaceRef.Parse(ResourceId), CancellationToken.None));

        Assert.AreEqual($"No Log Analytics workspace found with resource ID {ResourceId}.", error.Message);
    }

    [TestMethod]
    public async Task Every_workspace_the_person_can_read_is_listed_by_name_and_one_without_an_id_is_left_out()
    {
        network.Answer(HttpStatusCode.OK, $$$"""{"data": [{{{Found}}}, {"id": "/x", "name": "law-broken", "properties": {}}, "not an object"]}""");

        IReadOnlyList<Workspace> all = await finder.ListAsync(CancellationToken.None);

        JsonElement body = JsonDocument.Parse(network.Sent.Single().BodyText!).RootElement;
        Assert.AreEqual("resources | where type =~ 'microsoft.operationalinsights/workspaces' | project id, name, properties | order by name asc", body.GetProperty("query").GetString());
        Assert.AreEqual(1000, body.GetProperty("options").GetProperty("$top").GetInt32());
        Assert.AreEqual(("law-soc", ResourceId, "aaaaaaaa-0000-0000-0000-00000000a001"), (all.Single().Name, all.Single().ResourceId, all.Single().WorkspaceId));
    }

    [TestMethod]
    public async Task A_name_is_looked_for_with_resource_graph()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"totalRecords": 1, "data": [{{Found}}]}""");

        Workspace found = await finder.FindAsync(WorkspaceRef.Parse("law-soc"), CancellationToken.None);

        SentRequest sent = network.Sent.Single();
        Assert.AreEqual(("POST", "https://management.azure.com/providers/Microsoft.ResourceGraph/resources?api-version=2022-10-01"), (sent.Method, sent.Url.AbsoluteUri));
        JsonElement body = JsonDocument.Parse(sent.BodyText!).RootElement;
        Assert.AreEqual("resources | where type =~ 'microsoft.operationalinsights/workspaces' and name =~ 'law-soc' | project id, name, properties", body.GetProperty("query").GetString());
        Assert.AreEqual(10, body.GetProperty("options").GetProperty("$top").GetInt32());
        Assert.AreEqual("aaaaaaaa-0000-0000-0000-00000000a001", found.WorkspaceId);
    }

    [TestMethod]
    public async Task A_name_found_nowhere_says_where_it_looked_and_one_in_two_places_names_both()
    {
        network.Answer(HttpStatusCode.OK, """{"data": []}""").Answer(HttpStatusCode.OK, $$"""{"data": [{{Found}}, {{Found.Replace("rg-soc", "rg-dev", StringComparison.Ordinal)}}]}""");

        NotFoundException none = await Assert.ThrowsExactlyAsync<NotFoundException>(() => finder.FindAsync(WorkspaceRef.Parse("law-soc"), CancellationToken.None));
        InputException two = await Assert.ThrowsExactlyAsync<InputException>(() => finder.FindAsync(WorkspaceRef.Parse("law-soc"), CancellationToken.None));

        Assert.AreEqual("No Log Analytics workspace found with name law-soc.", none.Message);
        Assert.StartsWith("Check the name and that you have Reader on the workspace", none.Hint!.ToString());
        Assert.AreEqual("2 workspaces are named law-soc: /subscriptions/cccccccc-0000-0000-0000-000000000003/resourceGroups/rg-dev/providers/Microsoft.OperationalInsights/workspaces/law-soc, " + ResourceId + ".", two.Message);
    }

    [TestMethod]
    public async Task A_workspace_without_a_workspace_id_is_an_error_of_resource_managers()
    {
        network.Answer(HttpStatusCode.OK, """{"name": "law-soc", "properties": {}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => finder.FindAsync(WorkspaceRef.Parse(ResourceId), CancellationToken.None));

        Assert.AreEqual(("Azure Resource Manager", $"Azure Resource Manager returned no Workspace ID for {ResourceId}."), (error.Api, error.Message));
    }

    [TestMethod]
    public async Task It_needs_a_workspace() =>
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => finder.FindAsync(null!, CancellationToken.None));
}
