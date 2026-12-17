using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class DeviceFindingsReaderTests : IDisposable
{
    private const string Id = "0123456789abcdef0123456789abcdef01234567";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly DeviceFindingsReader reader;

    public DeviceFindingsReaderTests() =>
        reader = new DeviceFindingsReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_devices_alerts_come_newest_first_resolved_ones_included()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "da1", "incidentId": 4127, "title": "Older", "severity": "Medium", "status": "Resolved", "alertCreationTime": "2026-12-10T08:00:00Z", "lastUpdateTime": "2026-12-11T08:00:00Z", "mitreTechniques": "T1059, T1105", "classification": "TruePositive", "determination": "Malware", "assignedTo": "avery.quinn@contoso.example"},
              {"id": "da2", "title": "Newer", "severity": "High", "status": "New", "category": "Execution", "detectionSource": "WindowsDefenderAtp", "machineId": "0123456789abcdef0123456789abcdef01234567", "computerDnsName": "web01.corp.example", "alertCreationTime": "2026-12-16T08:00:00Z", "lastEventTime": "2026-12-16T07:59:00Z", "mitreTechniques": ["T1204.002", 7, ""]},
              {"id": "da3", "title": "Never dated", "severity": "UnSpecified", "status": "Unknown"}]}
            """);

        IReadOnlyList<MachineAlert> alerts = await reader.AlertsAsync($" {Id} ", CancellationToken.None);

        Assert.AreEqual($"/api/machines/{Id}/alerts", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual("Newer|Older|Never dated", string.Join('|', alerts.Select(alert => alert.Title)));
        MachineAlert newer = alerts[0];
        Assert.AreEqual(("High", "New", "Execution", "WindowsDefenderAtp", "web01.corp.example", false), (newer.Severity, newer.Status, newer.Category, newer.DetectionSource, newer.DeviceName, newer.IsResolved));
        Assert.AreEqual(("T1204.002", new DateTimeOffset(2026, 12, 16, 7, 59, 0, TimeSpan.Zero)), (string.Join(',', newer.Techniques), newer.LastActivity!.Value));
        MachineAlert older = alerts[1];
        Assert.AreEqual(("4127", true, "T1059|T1105", "TruePositive", "Malware", "avery.quinn@contoso.example"), (older.IncidentId, older.IsResolved, string.Join('|', older.Techniques), older.Classification, older.Determination, older.AssignedTo));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero), older.LastActivity);
        Assert.IsEmpty(alerts[2].Techniques);
    }

    [TestMethod]
    public async Task A_devices_vulnerabilities_come_the_most_severe_first_and_the_highest_scored_within_a_severity()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "CVE-1", "name": "CVE-1", "description": "Low one", "severity": "Low", "cvssV3": 3.1},
              {"id": "CVE-2", "name": "CVE-2", "description": "High, scored lower", "severity": "High", "cvssV3": 7.1, "publicExploit": true},
              {"id": "CVE-3", "name": "CVE-3", "description": "Critical", "severity": "Critical", "cvssV3": 9.8, "exploitVerified": true, "publishedOn": "2026-12-01T00:00:00Z", "exposedMachines": 4},
              {"id": "CVE-4", "name": "CVE-4", "description": "High, scored higher", "severity": "High", "cvssV3": 8.8},
              {"id": "CVE-5", "name": "CVE-5", "severity": "Medium"}]}
            """);

        IReadOnlyList<Vulnerability> found = await reader.VulnerabilitiesAsync(Id, CancellationToken.None);

        Assert.AreEqual($"/api/machines/{Id}/vulnerabilities", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual("CVE-3 CVE-4 CVE-2 CVE-5 CVE-1", string.Join(' ', found.Select(item => item.Id)));
        Vulnerability critical = found[0];
        Assert.AreEqual(("Critical", 9.8, true, false, 4L), (critical.Description, critical.Cvss, critical.ExploitVerified, critical.PublicExploit, critical.ExposedDevices));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), critical.Published);
        Assert.AreEqual((null, false, null), (found[3].Cvss, found[3].PublicExploit, found[3].ExposedDevices));
        Assert.IsTrue(found[2].PublicExploit);
    }

    [TestMethod]
    public async Task A_device_defender_does_not_have_is_not_found()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "ResourceNotFound", "message": "Machine was not found."}}""");

        NotFoundException error = await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.AlertsAsync(Id, CancellationToken.None));

        Assert.AreEqual($"No Defender device found with ID {Id}.", error.What.ToString());
    }

    [TestMethod]
    [DataRow("alerts", "alert.hint.scope")]
    [DataRow("vulnerabilities", "vulnerability.hint.scope")]
    public async Task A_refusal_says_what_reading_each_needs(string what, string hint)
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing application roles."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => what == "alerts" ? reader.AlertsAsync(Id, CancellationToken.None) : reader.VulnerabilitiesAsync(Id, CancellationToken.None));

        Assert.AreEqual((hint, 403), (error.Hint?.Code, error.Status));
    }

    [TestMethod]
    public async Task Too_many_vulnerabilities_to_send_point_to_the_export()
    {
        network.Answer(HttpStatusCode.RequestEntityTooLarge, """{"error": {"code": "RequestEntityTooLarge", "message": "Too large."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.VulnerabilitiesAsync(Id, CancellationToken.None));

        Assert.AreEqual(("vulnerability.hint.too.many", 413), (error.Hint?.Code, error.Status));
        Assert.Contains("export", error.Hint!.ToString());
    }

    [TestMethod]
    public async Task An_id_that_is_not_one_is_refused_before_anything_is_sent()
    {
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.AlertsAsync("web01/../indicators", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.VulnerabilitiesAsync("0123456789abcdef0123456789abcdef0123456g", CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_cloud_without_defender_says_so_before_anything_is_sent()
    {
        DeviceFindingsReader china = new(null, "china");

        ConfigException error = await Assert.ThrowsExactlyAsync<ConfigException>(() => china.AlertsAsync(Id, CancellationToken.None));

        Assert.AreEqual("defender.no.cloud.hint", error.Hint?.Code);
        Assert.IsEmpty(network.Sent);
    }
}
