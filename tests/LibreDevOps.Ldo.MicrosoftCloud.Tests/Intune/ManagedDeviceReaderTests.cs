using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Intune;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Intune;

[TestClass]
public sealed class ManagedDeviceReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ManagedDeviceReader reader;

    public ManagedDeviceReaderTests() =>
        reader = new ManagedDeviceReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_device_is_found_by_its_first_label_the_most_recently_synced_first()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "old", "deviceName": "lt-01", "complianceState": "compliant", "lastSyncDateTime": "2026-01-01T00:00:00Z", "azureADDeviceId": "00000000-0000-0000-0000-000000000000"},
              {"id": "new", "deviceName": "lt-01", "operatingSystem": "Windows", "osVersion": "10.0.26100", "complianceState": "noncompliant", "managementAgent": "mdm", "lastSyncDateTime": "2026-12-16T08:00:00Z", "enrolledDateTime": "2025-01-01T00:00:00Z", "azureADDeviceId": "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d", "userPrincipalName": "avery.quinn@contoso.example", "serialNumber": "PF01", "managedDeviceOwnerType": "company"}]}
            """);

        IReadOnlyList<ManagedDevice> found = await reader.FindAsync("lt-01.corp.example", CancellationToken.None);

        Assert.AreEqual("/v1.0/deviceManagement/managedDevices", network.Sent[0].Url.AbsolutePath);
        Assert.Contains("$filter=deviceName eq 'lt-01'", Uri.UnescapeDataString(network.Sent[1].Url.Query));
        Assert.Contains("$select=id,deviceName,", Uri.UnescapeDataString(network.Sent[1].Url.Query));
        Assert.AreEqual("new old", string.Join(' ', found.Select(device => device.Id)));
        ManagedDevice newest = found[0];
        Assert.AreEqual(("noncompliant", false, "mdm", "3f1d2c4b-6a7e-4b8f-9c0d-1e2f3a4b5c6d", "avery.quinn@contoso.example", "PF01", "company"), (newest.Compliance, newest.IsCompliant, newest.ManagementAgent, newest.EntraDeviceId, newest.User, newest.SerialNumber, newest.Owner));
        Assert.AreEqual(("Windows", "10.0.26100", new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero)), (newest.OperatingSystem, newest.OsVersion, newest.Enrolled!.Value));
        Assert.AreEqual((string.Empty, true), (found[1].EntraDeviceId, found[1].IsCompliant), "the all-zero id links to nothing");
    }

    [TestMethod]
    public async Task A_device_intune_does_not_have_is_none()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");

        Assert.IsEmpty(await reader.FindAsync("lt-01", CancellationToken.None));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_refusal_says_the_azure_clis_sign_in_never_carries_what_intune_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Application is not authorized to perform this operation."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.FindAsync("lt-01", CancellationToken.None));

        Assert.AreEqual("intune.hint.scope", error.Hint?.Code);
        Assert.Contains("DeviceManagementManagedDevices.Read.All", error.Hint!.ToString());
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        ManagedDeviceReader browser = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Application is not authorized to perform this operation."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.FindAsync("lt-01", CancellationToken.None));

        Assert.AreEqual("intune.hint.scope.app", error.Hint?.Code);
        Assert.Contains("DeviceManagementManagedDevices.Read.All", error.Hint!.ToString());
        Assert.DoesNotContain("Azure CLI", error.Hint!.ToString());
    }
}
