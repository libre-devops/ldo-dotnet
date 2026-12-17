using System.Net;
using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Devices;

[TestClass]
public sealed class DeviceFindingsViewModelTests : IDisposable
{
    private const string Id = "0123456789abcdef0123456789abcdef01234567";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Only_the_first_vulnerabilities_are_listed_and_the_rest_counted()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        network.Answer(HttpStatusCode.OK, Many(DeviceFindingsViewModel.VulnerabilitiesShown + 4));
        DeviceFindingsViewModel findings = Findings();

        await findings.ReadAsync(CancellationToken.None);

        Assert.HasCount(DeviceFindingsViewModel.VulnerabilitiesShown, findings.Vulnerabilities);
        Assert.AreEqual(("4 more with lower severity.", true), (findings.MoreVulnerabilitiesText, findings.HasMoreVulnerabilities));
        Assert.AreEqual("Critical 1 · Medium 28", findings.VulnerabilitiesText);
        Assert.AreEqual(("CRITICAL", "Critical", "", false), (findings.Vulnerabilities[0].Severity, findings.Vulnerabilities[0].SeverityText, findings.Vulnerabilities[0].Score, findings.Vulnerabilities[0].HasExploit));
        Assert.AreEqual("CVE-0", findings.Vulnerabilities[0].Description, "with no description its name stands in");
        SpokenLines.AssertEachSaysWhatItIs(findings);
    }

    [TestMethod]
    public async Task Alerts_all_resolved_are_counted_and_one_with_no_incident_has_none_named()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "a", "title": "Old", "severity": "Low", "status": "Resolved", "alertCreationTime": "2026-12-01T00:00:00Z"},
              {"id": "b", "title": "Older", "severity": "Low", "status": "Resolved", "alertCreationTime": "2026-11-01T00:00:00Z"}]}
            """);
        network.Answer(HttpStatusCode.OK, """{"value": []}""");
        DeviceFindingsViewModel findings = Findings();

        await findings.ReadAsync(CancellationToken.None);

        Assert.AreEqual(("None open, 2 resolved.", true), (findings.AlertsText, findings.IsRead));
        Assert.AreEqual("15 d ago · New", new AlertLineViewModel(new MachineAlert("x", "T", "High", "New", "", "", Id, "", "", clock.GetUtcNow().AddDays(-15), null, "", "", "", []), clock.GetUtcNow()).Caption);
    }

    [TestMethod]
    public async Task An_open_alert_alone_is_counted_as_one()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "a", "title": "Now", "severity": "High", "status": "InProgress", "incidentId": 9}]}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "No."}}""");
        DeviceFindingsViewModel findings = Findings();

        await findings.ReadAsync(CancellationToken.None);

        Assert.AreEqual(("1 open.", "In progress"), (findings.AlertsText, findings.Alerts[0].Caption.Split(" · ")[1]));
        Assert.IsTrue(findings.HasVulnerabilitiesProblem);
    }

    [TestMethod]
    public void A_line_needs_what_it_shows()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new AlertLineViewModel(null!, clock.GetUtcNow()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new VulnerabilityLineViewModel(null!));
    }

    private DeviceFindingsViewModel Findings() =>
        new(new DeviceFindingsReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public"), Id, clock);

    private static string Many(int count) =>
        "{\"value\": [" + string.Join(", ", Enumerable.Range(0, count).Select(index => index == 0
            ? """{"id": "CVE-0", "name": "CVE-0", "severity": "Critical"}"""
            : $$"""{"id": "CVE-{{index}}", "name": "CVE-{{index}}", "description": "Number {{index}}", "severity": "Medium", "cvssV3": 5.0}""")) + "]}";
}
