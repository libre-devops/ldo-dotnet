using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class EntraGroupReaderTests : IDisposable
{
    private const string GroupId = "7b1d0c3e-1111-4a5b-8c6d-000000000002";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly EntraGroupReader reader;

    public EntraGroupReaderTests() =>
        reader = new EntraGroupReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_group_by_object_id_is_read_by_its_id()
    {
        network.Answer(HttpStatusCode.OK, Group(GroupId, "Finance laptops", "[]"));

        EntraGroup group = await reader.FindAsync($"  {GroupId.ToUpperInvariant()} ", CancellationToken.None);

        Assert.AreEqual((GroupId, "Finance laptops", false), (group.Id, group.Name, group.IsDynamic));
        Assert.AreEqual($"/v1.0/groups/{GroupId}", network.Sent[0].Url.AbsolutePath);
    }

    [TestMethod]
    public async Task A_group_by_name_is_found_by_its_exact_name_quoted()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Group(GroupId, "Kim's laptops", """["DynamicMembership"]""")}}]}""");

        EntraGroup group = await reader.FindAsync("Kim's laptops", CancellationToken.None);

        Assert.IsTrue(group.IsDynamic);
        Assert.Contains("$filter=displayName eq 'Kim''s laptops'", Uri.UnescapeDataString(network.Sent[0].Url.Query));
    }

    [TestMethod]
    public async Task A_name_more_than_one_group_has_is_refused_with_a_hint_to_use_the_id()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Group(GroupId, "Laptops", "[]")}}, {{Group("7b1d0c3e-1111-4a5b-8c6d-000000000009", "Laptops", "[]")}}]}""");

        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindAsync("Laptops", CancellationToken.None));

        Assert.AreEqual("2 Entra groups are called Laptops.", error.Message);
        Assert.Contains("object id", Problem.From(error).Hint ?? string.Empty);
    }

    [TestMethod]
    public async Task A_group_not_found_by_name_or_id_is_said_to_be_missing()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "Request_ResourceNotFound", "message": "Not found."}}""");

        await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.FindAsync("Nobody's group", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.FindAsync(GroupId, CancellationToken.None));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Lap\ntops")]
    [DataRow("Lap\ttops")]
    public async Task A_group_that_cannot_be_a_name_is_refused_before_anything_is_sent(string asked)
    {
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindAsync(asked, CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_groups_devices_are_its_members_that_are_devices_nested_ones_included()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"@odata.type": "#microsoft.graph.device", "id": "0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01"},
              {"@odata.type": "#microsoft.graph.user", "id": "c0ffee00-0000-4000-8000-000000000001"},
              {"@odata.type": "#microsoft.graph.group", "id": "7b1d0c3e-1111-4a5b-8c6d-000000000003"},
              {"@odata.type": "#microsoft.graph.device", "id": "0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a02"}
            ]}
            """);

        IReadOnlySet<string> devices = await reader.DeviceIdsAsync(new EntraGroup(GroupId, "Finance laptops", false), CancellationToken.None);

        Assert.AreEqual("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01 0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a02", string.Join(' ', devices.Order(StringComparer.Ordinal)));
        Assert.AreEqual($"/v1.0/groups/{GroupId}/transitiveMembers", network.Sent[0].Url.AbsolutePath);
        Assert.AreEqual(string.Empty, network.Sent[0].Url.Query, "No query: Graph takes one here only as an advanced query.");
    }

    [TestMethod]
    public async Task A_group_gone_or_refused_says_so_and_what_reading_it_needs()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "Request_ResourceNotFound", "message": "Not found."}}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");
        EntraGroup group = new(GroupId, "Finance laptops", false);

        await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.DeviceIdsAsync(group, CancellationToken.None));
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.DeviceIdsAsync(group, CancellationToken.None));

        Assert.Contains("GroupMember.Read.All", Problem.From(refused).Hint ?? string.Empty);
    }

    private static string Group(string id, string name, string types) =>
        $$"""{"id": "{{id}}", "displayName": "{{name}}", "groupTypes": {{types}}}""";
}
