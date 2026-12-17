using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class MachineReaderTests : IDisposable
{
    private const string Id = "0123456789abcdef0123456789abcdef01234567";
    private const string Nothing = """{"error": {"code": "ResourceNotFound", "message": "No recent machines."}}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly MachineReader reader;

    public MachineReaderTests() =>
        reader = new MachineReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public", clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_device_is_found_by_its_fqdn_with_every_record_newest_first()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("web01.corp.example", "2026-09-01T00:00:00Z", "Inactive")}}, {{Record("web01.corp.example", "2026-12-16T09:00:00Z", "Active")}}]}""");

        MachineLookup found = await reader.FindAsync("web01.corp.example", CancellationToken.None);

        Assert.AreEqual("$filter=computerDnsName eq 'web01.corp.example'", Uri.UnescapeDataString(network.Sent.Single().Url.Query.TrimStart('?')));
        Assert.AreEqual(("web01.corp.example", true, "Active"), (found.Matched, found.HasDuplicates, found.Newest!.Health));
    }

    [TestMethod]
    public async Task An_fqdn_not_known_falls_back_to_its_short_name()
    {
        network.Answer(HttpStatusCode.NotFound, Nothing);
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("web01", "2026-12-16T09:00:00Z", "Active")}}]}""");

        MachineLookup found = await reader.FindAsync("web01.corp.example", CancellationToken.None);

        Assert.AreEqual("computerDnsName eq 'web01.corp.example'|computerDnsName eq 'web01'", Filters());
        Assert.AreEqual(("web01", "web01"), (found.Matched, found.Newest!.Name));
    }

    [TestMethod]
    public async Task A_short_name_finds_the_device_whose_first_label_it_is_and_never_one_that_only_starts_with_it()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("web010.corp.example", "2026-12-16T09:00:00Z", "Active")}}, {{Record("WEB01.corp.example", "2026-12-15T09:00:00Z", "Active")}}]}""");

        MachineLookup found = await reader.FindAsync("web01", CancellationToken.None);

        Assert.AreEqual("computerDnsName eq 'web01'|startswith(computerDnsName,'web01.')", Filters());
        Assert.AreEqual("WEB01.corp.example", found.Matched);
        Assert.HasCount(1, found.Records);
    }

    [TestMethod]
    public async Task Nothing_found_says_so_and_an_fqdn_never_tries_a_prefix()
    {
        network.Answer(HttpStatusCode.NotFound, Nothing);
        network.Answer(HttpStatusCode.NotFound, Nothing);
        network.Answer(HttpStatusCode.NotFound, Nothing);
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "x", "computerDnsName": "web010.corp.example"}]}""");

        MachineLookup fqdn = await reader.FindAsync("web01.corp.example", CancellationToken.None);
        MachineLookup shortName = await reader.FindAsync("web01", CancellationToken.None);

        Assert.AreEqual((false, null, null), (fqdn.Found, fqdn.Matched, fqdn.Newest));
        Assert.AreEqual((false, null), (shortName.Found, shortName.Matched));
        Assert.HasCount(4, network.Sent);
    }

    [TestMethod]
    public async Task Every_name_is_checked_before_any_is_read_and_two_hundred_is_the_most()
    {
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindManyAsync(["web01", "bad name"], CancellationToken.None));
        InputException tooMany = await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindManyAsync([.. Enumerable.Range(0, 201).Select(index => $"pc{index}")], CancellationToken.None));
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("a", "2026-12-16T09:00:00Z", "Active")}}]}""");
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("b", "2026-12-16T09:00:00Z", "Active")}}]}""");

        IReadOnlyList<MachineLookup> found = await reader.FindManyAsync(["a", "b"], CancellationToken.None);

        Assert.AreEqual("machine.too.many", tooMany.What.Code);
        Assert.AreEqual("a b", string.Join(' ', found.Select(lookup => lookup.Matched)));
    }

    [TestMethod]
    public async Task One_device_is_read_by_its_id_and_a_missing_one_is_not_found()
    {
        network.Answer(HttpStatusCode.OK, Record("web01", "2026-12-16T09:00:00Z", "Active"));
        network.Answer(HttpStatusCode.NotFound, Nothing);

        Machine one = await reader.ReadAsync($" {Id} ", CancellationToken.None);
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.ReadAsync(Id, CancellationToken.None));

        Assert.AreEqual($"/api/machines/{Id}", network.Sent[0].Url.AbsolutePath);
        Assert.AreEqual(("web01", "Windows11", "24H2", 26100L, "Finance", "High", "10.0.0.1", "203.0.113.1", "Laptops", "Normal", "onboarded"), (one.Name, one.OsPlatform, one.OsVersion, one.OsBuild, one.Tags.Single(), one.RiskScore, one.LastIp, one.ExternalIp, one.DeviceGroup, one.Value, one.Onboarding));
        Assert.ThrowsExactly<InputException>(() => MachineReader.Id("not-an-id"));
    }

    [TestMethod]
    public async Task Stale_devices_are_filtered_by_defender_and_the_one_silent_longest_comes_first()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Record("b", "2026-11-01T00:00:00Z", "Inactive")}}, {{Record("a", "2026-09-01T00:00:00Z", "Inactive")}}]}""");
        network.Answer(HttpStatusCode.NotFound, Nothing);

        IReadOnlyList<Machine> stale = await reader.StaleAsync(TimeSpan.FromDays(30), CancellationToken.None);
        IReadOnlyList<Machine> none = await reader.StaleAsync(TimeSpan.FromDays(365), CancellationToken.None);

        Assert.AreEqual("lastSeen lt 2026-11-16T09:30:00Z|lastSeen lt 2025-12-16T09:30:00Z", Filters());
        Assert.AreEqual("a b", string.Join(' ', stale.Select(machine => machine.Name)));
        Assert.IsEmpty(none);
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.StaleAsync(TimeSpan.FromHours(1), CancellationToken.None));
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_devices_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "The user does not have the View Data role."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.FindAsync("web01", CancellationToken.None));

        Assert.AreEqual(("machine.hint.scope", 403), (error.Hint?.Code, error.Status));
    }

    [TestMethod]
    public async Task A_cloud_without_defender_says_so_before_anything_is_sent()
    {
        MachineReader china = new(null, "china", clock);

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => china.FindAsync("web01", CancellationToken.None));

        Assert.AreEqual(("The Defender for Endpoint API isn't available in the china cloud.", "defender.no.cloud.hint"), (error.What.ToString(), error.Hint?.Code));
        Assert.IsEmpty(network.Sent);
    }

    private string Filters() => string.Join('|', network.Sent.Select(sent => Uri.UnescapeDataString(sent.Url.Query.TrimStart('?'))["$filter=".Length..]));

    private static string Record(string name, string lastSeen, string health) => $$"""
        {"id": "{{Id}}", "computerDnsName": "{{name}}", "healthStatus": "{{health}}", "onboardingstatus": "onboarded", "lastSeen": "{{lastSeen}}", "firstSeen": "2025-01-01T00:00:00Z",
         "osPlatform": "Windows11", "version": "24H2", "osBuild": 26100, "machineTags": ["Finance", 7], "riskScore": "High", "exposureLevel": "Medium",
         "lastIpAddress": "10.0.0.1", "lastExternalIpAddress": "203.0.113.1", "aadDeviceId": null, "rbacGroupName": "Laptops", "deviceValue": "Normal"}
        """;
}
