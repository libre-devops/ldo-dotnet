using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoDeviceRecordsTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoDeviceRecordsTests()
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
    public async Task Devices_are_found_in_entra_by_their_short_names_with_their_groups_and_stale_registrations()
    {
        EntraDeviceReader entra = sessions.For(DemoTenant.Profile).EntraDevices;

        IReadOnlyList<EntraDevice> laptop = await entra.FindAsync("lt-con-0142.contoso.example", CancellationToken.None);
        IReadOnlyList<EntraDevice> twice = await entra.FindAsync("lt-con-0087", CancellationToken.None);
        IReadOnlyList<EntraGroup> groups = await entra.GroupsAsync(laptop.Single(), CancellationToken.None);

        Assert.AreEqual(("lt-con-0142", "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d"), (laptop[0].Name, laptop[0].DeviceId));
        Assert.AreEqual("True False", string.Join(' ', twice.Select(device => device.Enabled)), "the newest sign-in first, the old object disabled");
        Assert.AreEqual("All Windows devices|Defender pilot ring|Finance laptops", string.Join('|', groups.Select(group => group.Name)));
        Assert.IsEmpty(await entra.GroupsAsync(twice[1], CancellationToken.None));
        Assert.IsEmpty(await entra.FindAsync("web01", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<NotFoundException>(() => entra.GroupsAsync(laptop[0] with { Id = "0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4aff" }, CancellationToken.None));
    }

    [TestMethod]
    public async Task Intune_holds_the_laptops_and_can_refuse_as_for_the_azure_clis_sign_in()
    {
        ManagedDeviceReader intune = sessions.For(DemoTenant.Profile).ManagedDevices;

        IReadOnlyList<ManagedDevice> laptop = await intune.FindAsync("lt-con-0087.contoso.example", CancellationToken.None);
        IReadOnlyList<ManagedDevice> missing = await intune.FindAsync("lt-con-0200", CancellationToken.None);
        network.DeviceRecords.RefusesIntune = true;
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => sessions.For(DemoTenant.CliProfile).ManagedDevices.FindAsync("lt-con-0142", CancellationToken.None));

        Assert.AreEqual(("noncompliant", "jordan.blake@contoso.example"), (laptop.Single().Compliance, laptop.Single().User));
        Assert.AreEqual("compliant", missing.Single().Compliance, "a laptop in Intune that Defender does not have");
        Assert.AreEqual("intune.hint.scope", refused.Hint?.Code);
        Assert.IsTrue(network.Asked.Any(asked => asked.Contains("managedDevices", StringComparison.Ordinal)));
    }
}
