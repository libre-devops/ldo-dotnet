using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoReachTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoReachTests()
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
    public async Task Every_service_of_the_made_up_tenant_answers_the_network_test_directly()
    {
        IReadOnlyList<ProbeResult> results = await sessions.For(DemoTenant.Profile).Network.ProbeAllAsync(NetworkTargets.For(DemoTenant.Profile.Cloud), CancellationToken.None);

        Assert.AreEqual("200 200 200 401", string.Join(' ', results.Select(result => result.Status)));
        Assert.IsTrue(results.All(result => result.Reached && result.Via == "direct"));
    }

    [TestMethod]
    public async Task Anything_else_on_those_hosts_is_left_to_the_rest_of_the_tenant()
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "https://graph.microsoft.com/v1.0/");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(request, CancellationToken.None));
    }
}
