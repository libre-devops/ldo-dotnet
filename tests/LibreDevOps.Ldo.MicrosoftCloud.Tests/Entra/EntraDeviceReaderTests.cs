using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class EntraDeviceReaderTests : IDisposable
{
    private const string None = """{"value": []}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly EntraDeviceReader reader;

    public EntraDeviceReaderTests() =>
        reader = new EntraDeviceReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task An_fqdn_not_in_entra_is_tried_by_its_first_label_and_the_newest_sign_in_comes_first()
    {
        network.Answer(HttpStatusCode.OK, None);
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Device("a", "web01", "2026-01-01T00:00:00Z", true)}}, {{Device("b", "web01", "2026-12-15T00:00:00Z", false)}}]}""");

        IReadOnlyList<EntraDevice> found = await reader.FindAsync("web01.corp.example", CancellationToken.None);

        Assert.AreEqual("displayName eq 'web01.corp.example'|displayName eq 'web01'", Filters());
        Assert.Contains("$select=id,displayName,deviceId,", Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.AreEqual("b a", string.Join(' ', found.Select(device => device.Id)));
        EntraDevice newest = found[0];
        Assert.AreEqual(("web01", "dev-b", "Windows", "10.0.26100", false, "AzureAd"), (newest.Name, newest.DeviceId, newest.OperatingSystem, newest.OsVersion, newest.Enabled, newest.TrustType));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero), newest.LastSignIn);
    }

    [TestMethod]
    public async Task A_short_name_not_in_entra_finds_the_fqdns_whose_first_label_it_is_and_no_longer_name()
    {
        network.Answer(HttpStatusCode.OK, None);
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Device("a", "web01.corp.example", "2026-12-15T00:00:00Z", true)}}, {{Device("b", "web010.corp.example", "2026-12-15T00:00:00Z", true)}}]}""");

        IReadOnlyList<EntraDevice> found = await reader.FindAsync("web01", CancellationToken.None);

        Assert.AreEqual("displayName eq 'web01'|startswith(displayName,'web01.')", Filters());
        Assert.AreEqual("a", found.Single().Id);
    }

    [TestMethod]
    public async Task An_fqdn_found_by_neither_name_is_not_in_entra()
    {
        network.Answer(HttpStatusCode.OK, None);
        network.Answer(HttpStatusCode.OK, None);

        Assert.IsEmpty(await reader.FindAsync("web01.corp.example", CancellationToken.None));
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task A_devices_groups_are_kept_from_what_it_is_in_nested_ones_included_by_name()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"@odata.type": "#microsoft.graph.group", "id": "g2", "displayName": "zeta", "groupTypes": []},
              {"@odata.type": "#microsoft.graph.administrativeUnit", "id": "u1", "displayName": "Region"},
              {"@odata.type": "#microsoft.graph.group", "id": "g1", "displayName": "Alpha", "groupTypes": ["Unified", "DynamicMembership"]}]}
            """);
        EntraDevice device = new("0A6F1C2E-3B4D-4E5F-8A9B-0C1D2E3F4A01", "web01", "d", "", "", true, "", null);

        IReadOnlyList<EntraGroup> groups = await reader.GroupsAsync(device, CancellationToken.None);

        Assert.AreEqual("/v1.0/devices/0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01/transitiveMemberOf", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual(string.Empty, network.Sent.Single().Url.Query, "No query: Graph takes one here only as an advanced query.");
        Assert.AreEqual("Alpha True|zeta False", string.Join('|', groups.Select(group => $"{group.Name} {group.IsDynamic}")));
    }

    [TestMethod]
    public async Task An_object_id_that_is_not_one_is_refused_before_anything_is_sent()
    {
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.GroupsAsync(new EntraDevice("../users", "x", "", "", "", null, "", null), CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindAsync("web'01", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => reader.GroupsAsync(null!, CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_device_object_deleted_since_it_was_found_is_not_found()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "Request_ResourceNotFound", "message": "Resource does not exist."}}""");

        NotFoundException error = await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.GroupsAsync(new EntraDevice("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01", "web01", "", "", "", null, "", null), CancellationToken.None));

        Assert.AreEqual("Entra has no object with the id 0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01: it may have been deleted.", error.What.ToString());
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_devices_in_entra_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");

        ApiException find = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.FindAsync("web01", CancellationToken.None));
        ApiException groups = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.GroupsAsync(new EntraDevice("0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01", "web01", "", "", "", null, "", null), CancellationToken.None));

        Assert.AreEqual(("entra.device.hint.scope", "entra.device.hint.scope"), (find.Hint?.Code, groups.Hint?.Code));
    }

    private static string Device(string id, string name, string signedIn, bool enabled) =>
        $$"""{"id": "{{id}}", "displayName": "{{name}}", "deviceId": "dev-{{id}}", "operatingSystem": "Windows", "operatingSystemVersion": "10.0.26100", "accountEnabled": {{(enabled ? "true" : "false")}}, "trustType": "AzureAd", "approximateLastSignInDateTime": "{{signedIn}}"}""";

    private string Filters() =>
        string.Join('|', network.Sent.Select(sent => Uri.UnescapeDataString(sent.Url.Query.TrimStart('?')).Split('&').Single(part => part.StartsWith("$filter=", StringComparison.Ordinal))["$filter=".Length..]));
}
