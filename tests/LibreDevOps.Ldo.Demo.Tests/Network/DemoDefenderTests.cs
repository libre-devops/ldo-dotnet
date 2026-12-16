using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoDefenderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoDefenderTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    private MachineReader Reader => sessions.For(DemoTenant.Profile).Machines;

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task The_devices_are_found_as_defender_finds_them()
    {
        IReadOnlyList<MachineLookup> found = await Reader.FindManyAsync(["lt-con-0142.contoso.example", "web01", "web02.contoso.example", "nope"], CancellationToken.None);

        Assert.HasCount(12, network.Defender.Names);
        Assert.AreEqual("lt-con-0142.contoso.example web01.contoso.example web02 -", string.Join(' ', found.Select(lookup => lookup.Matched ?? "-")));
        Assert.AreEqual(("Active", "Inactive"), (found[1].Records[0].Health, found[1].Records[1].Health));
    }

    [TestMethod]
    public async Task Stale_devices_and_one_by_its_id()
    {
        IReadOnlyList<Machine> month = await Reader.StaleAsync(TimeSpan.FromDays(30), CancellationToken.None);
        IReadOnlyList<Machine> week = await Reader.StaleAsync(TimeSpan.FromDays(7), CancellationToken.None);
        IReadOnlyList<Machine> year = await Reader.StaleAsync(TimeSpan.FromDays(365), CancellationToken.None);
        Machine one = await Reader.ReadAsync(month[0].Id, CancellationToken.None);

        Assert.AreEqual("web01.contoso.example lt-con-0077.contoso.example", string.Join(' ', month.Select(machine => machine.Name)));
        Assert.AreEqual("web01.contoso.example lt-con-0077.contoso.example lt-con-0090.contoso.example", string.Join(' ', week.Select(machine => machine.Name)));
        Assert.IsEmpty(year);
        Assert.AreEqual(("Inactive", "20.04"), (one.Health, one.OsVersion));
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => Reader.ReadAsync(new string('0', 40), CancellationToken.None));
    }

    [TestMethod]
    public async Task A_filter_the_app_never_writes_is_refused_and_reads_can_be_refused_as_without_the_role()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"https://{DemoDefender.Host}/api/machines?$filter=healthStatus%20eq%20'Active'");
        using HttpRequestMessage quoted = new(HttpMethod.Get, $"https://{DemoDefender.Host}/api/machines?$filter=computerDnsName%20eq%20'a'b'");
        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);
        using HttpResponseMessage broken = await network.GetInvoker().SendAsync(quoted, CancellationToken.None);
        network.Defender.RefusesReads = true;

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Reader.FindAsync("web01", CancellationToken.None));

        Assert.AreEqual((HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, "machine.hint.scope"), (answer.StatusCode, broken.StatusCode, refused.Hint?.Code));
    }
}
