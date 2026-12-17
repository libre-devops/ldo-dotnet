using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoDefenderForCloudTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoDefenderForCloudTests()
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
    public async Task The_made_up_tenant_has_two_subscriptions_production_worse_off()
    {
        DefenderForCloudReader reader = sessions.For(DemoTenant.Profile).DefenderForCloud;

        IReadOnlyList<CloudSubscription> subscriptions = await reader.SubscriptionsAsync(DemoTenant.Profile, CancellationToken.None);
        SubscriptionPosture production = await reader.PostureAsync(subscriptions[1], CancellationToken.None);
        SubscriptionPosture development = await reader.PostureAsync(subscriptions[0], CancellationToken.None);

        Assert.AreEqual("sub-contoso-platform-dev sub-contoso-platform-prod", string.Join(' ', subscriptions.Select(subscription => subscription.Name)));
        Assert.AreEqual(("High High Medium", 54), (string.Join(' ', production.Failing.Select(item => item.Severity)), (int)Math.Round(production.Score!.Percentage!.Value * 100)));
        Assert.AreEqual(("Enable MFA", 3, "KeyVaults StorageAccounts VirtualMachines"), (production.Controls[0].Name, production.Plans.Count(plan => plan.On), string.Join(' ', production.Plans.Where(plan => plan.On).Select(plan => plan.Name))));
        Assert.AreEqual(("Medium Low", 0), (string.Join(' ', development.Failing.Select(item => item.Severity)), development.Plans.Count(plan => plan.On)));
    }

    [TestMethod]
    public async Task A_subscription_it_does_not_have_and_writes_are_left_to_the_rest_of_the_tenant()
    {
        using HttpRequestMessage elsewhere = new(HttpMethod.Get, "https://management.azure.com/subscriptions/dddddddd-0000-0000-0000-000000000009/providers/Microsoft.Security/pricings?api-version=2024-01-01");
        using HttpRequestMessage write = new(HttpMethod.Put, $"https://management.azure.com/subscriptions/{DemoDefenderForCloud.Production}/providers/Microsoft.Security/pricings/VirtualMachines?api-version=2024-01-01") { Content = new StringContent("{}") };
        using HttpRequestMessage other = new(HttpMethod.Get, $"https://management.azure.com/subscriptions/{DemoDefenderForCloud.Production}/providers/Microsoft.Security/alerts?api-version=2022-01-01");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(elsewhere, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(write, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(other, CancellationToken.None));
    }
}
