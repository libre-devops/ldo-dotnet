using System.Net;
using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Devices;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Devices;

[TestClass]
public sealed class DeviceRecordsViewModelTests : IDisposable
{
    private const string Refused = """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport entraNetwork = new();
    private readonly FakeTransport intuneNetwork = new();

    public void Dispose()
    {
        entraNetwork.Dispose();
        intuneNetwork.Dispose();
    }

    [TestMethod]
    public async Task Entra_refused_says_what_it_needs_and_leaves_intune_shown()
    {
        entraNetwork.Answer(HttpStatusCode.Forbidden, Refused);
        intuneNetwork.Answer(HttpStatusCode.OK, """{"value": []}""");
        DeviceRecordsViewModel records = Records();

        await records.ReadAsync(CancellationToken.None);

        Assert.IsTrue(records.HasEntraProblem);
        Assert.Contains("Device.Read.All", records.EntraProblem);
        Assert.AreEqual(("Not enrolled.", false), (records.IntuneText, records.IsLoading));
        Assert.AreEqual("Warning Couldn't load Entra ID data. See below.|Info Not enrolled in Intune.", string.Join('|', records.Notes.Select(note => $"{note.Level} {note.Text}")));
    }

    [TestMethod]
    public async Task A_devices_groups_refused_leave_the_device_shown_with_the_problem()
    {
        entraNetwork.Answer(HttpStatusCode.OK, """{"value": [{"id": "0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a01", "displayName": "lt-01", "deviceId": "d", "trustType": "Workplace", "accountEnabled": true}]}""");
        entraNetwork.Answer(HttpStatusCode.Forbidden, Refused);
        intuneNetwork.Answer(HttpStatusCode.OK, """{"value": [{"id": "i", "deviceName": "lt-01", "complianceState": "configManager", "managementAgent": "configurationManagerClientMdm", "managedDeviceOwnerType": "personal"}]}""");
        DeviceRecordsViewModel records = Records();

        await records.ReadAsync(CancellationToken.None);

        EntraLineViewModel registered = records.EntraLines.Single();
        Assert.AreEqual(("Entra registered · enabled", false, string.Empty), (registered.Title, registered.HasGroupsText, records.EntraText));
        Assert.IsTrue(records.HasEntraProblem);
        IntuneLineViewModel managed = records.IntuneLines.Single();
        Assert.AreEqual(("Config manager", "Configuration manager client mdm · last sync - · Personal", string.Empty), (managed.ComplianceText, managed.Caption, managed.UserText));
        SpokenLines.AssertEachSaysWhatItIs(records);
    }

    [TestMethod]
    public void Lines_need_what_they_show_and_name_joins_they_do_not_know_in_words()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new EntraLineViewModel(null!, [], clock.GetUtcNow()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new IntuneLineViewModel(null!, clock.GetUtcNow()));
        Assert.AreEqual("Entra hybrid joined · enabled", new EntraLineViewModel(new EntraDevice("o", "n", "d", "", "", null, "ServerAd", null), null, clock.GetUtcNow()).Title);
        Assert.AreEqual("Some new trust · enabled", new EntraLineViewModel(new EntraDevice("o", "n", "d", "", "", true, "someNewTrust", null), null, clock.GetUtcNow()).Title);
        Assert.AreEqual("In grace period", new IntuneLineViewModel(new ManagedDevice("i", "n", "", "", "inGracePeriod", "", null, null, "", "", "", ""), clock.GetUtcNow()).ComplianceText);
        Assert.AreEqual(NoteLevel.Fine, new NoteLineViewModel(NoteLevel.Fine, "x").Level);
    }

    private DeviceRecordsViewModel Records() =>
        new(
            new EntraDeviceReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), entraNetwork, new FakeTokens(clock), clock)),
            new ManagedDeviceReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), intuneNetwork, new FakeTokens(clock), clock)),
            "lt-01",
            null,
            clock);
}
