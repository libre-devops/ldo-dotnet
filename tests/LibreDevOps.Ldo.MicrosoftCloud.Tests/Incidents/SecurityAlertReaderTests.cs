using System.Globalization;
using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class SecurityAlertReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly SecurityAlertReader reader;

    public SecurityAlertReaderTests() => reader = Reader(SignInMethod.AzureCli);

    public void Dispose() => network.Dispose();

    // Graph is sent the window, the statuses and the severities, as the incident queue is, and every
    // page is read; each alert's service, devices, users, category and incident are kept.
    [TestMethod]
    public async Task It_asks_graph_for_the_window_status_and_severity_reads_every_page_and_gives_the_newest_first()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "da1", "title": "Cradle", "severity": "high", "status": "new", "serviceSource": "microsoftDefenderForEndpoint", "category": "Execution", "incidentId": "4127",
               "createdDateTime": "2026-12-16T08:00:00Z",
               "evidence": [{"@odata.type": "#microsoft.graph.security.deviceEvidence", "deviceDnsName": "lt-con-0142.contoso.example"},
                            {"@odata.type": "#microsoft.graph.security.userEvidence", "userAccount": {"accountName": "morgan.lee"}}]}],
             "@odata.nextLink": "https://graph.microsoft.com/v1.0/security/alerts_v2?$skiptoken=2"}
            """);
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "fa1", "title": "Forwarding rule", "severity": "medium", "status": "inProgress", "serviceSource": "microsoftDefenderForOffice365", "category": "Exfiltration",
               "createdDateTime": "2026-12-16T09:00:00Z", "evidence": []}]}
            """);

        SecurityAlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), "medium", openOnly: true, CancellationToken.None);

        Assert.HasCount(2, network.Sent);
        Assert.AreEqual("/v1.0/security/alerts_v2", network.Sent[0].Url.AbsolutePath);
        Assert.AreEqual(
            "?$filter=createdDateTime ge 2026-12-15T09:30:00Z and (status eq 'new' or status eq 'inProgress') and (severity eq 'high' or severity eq 'medium')",
            Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.AreEqual("?$skiptoken=2", network.Sent[1].Url.Query);
        Assert.IsFalse(read.Capped);
        Assert.AreEqual("fa1 da1", string.Join(' ', read.Alerts.Select(alert => alert.Alert.Id)));
        SecurityAlert cradle = read.Alerts[1];
        Assert.AreEqual(("Endpoint", "Execution", "4127", true), (cradle.Alert.SourceName, cradle.Category, cradle.IncidentId, cradle.IsOpen));
        Assert.AreEqual(("lt-con-0142.contoso.example", "morgan.lee"), (string.Join('|', cradle.Alert.Devices), string.Join('|', cradle.Alert.Users)));
        Assert.AreEqual(("Office 365", string.Empty), (read.Alerts[0].Alert.SourceName, read.Alerts[0].IncidentId));
    }

    // Graph has filtered already: what it gives is checked again, so a check never shows an alert
    // it did not ask for. Every status and severity filters on the window alone.
    [TestMethod]
    public async Task What_graph_gives_is_checked_again_and_every_status_and_severity_filters_on_the_window_alone()
    {
        const string Four = """
            {"value": [
              {"id": "a", "severity": "high", "status": "new", "createdDateTime": "2026-12-16T08:00:00Z"},
              {"id": "b", "severity": "low", "status": "new", "createdDateTime": "2026-12-16T07:00:00Z"},
              {"id": "c", "severity": "high", "status": "resolved", "createdDateTime": "2026-12-16T06:00:00Z"},
              {"id": "d", "severity": "high", "status": "new", "createdDateTime": "2026-12-14T06:00:00Z"}]}
            """;
        network.Answer(HttpStatusCode.OK, Four).Answer(HttpStatusCode.OK, Four);

        SecurityAlertList open = await reader.ReadAsync(TimeSpan.FromDays(1), "high", openOnly: true, CancellationToken.None);
        SecurityAlertList all = await reader.ReadAsync(TimeSpan.FromDays(1), null, openOnly: false, CancellationToken.None);

        Assert.AreEqual(("a", "a b c"), (string.Join(' ', open.Alerts.Select(alert => alert.Alert.Id)), string.Join(' ', all.Alerts.Select(alert => alert.Alert.Id))));
        Assert.AreEqual(
            "?$filter=createdDateTime ge 2026-12-15T09:30:00Z and (status eq 'new' or status eq 'inProgress') and severity eq 'high'",
            Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.AreEqual("?$filter=createdDateTime ge 2026-12-15T09:30:00Z", Uri.UnescapeDataString(network.Sent[1].Url.Query));
    }

    // As many as Defender for Endpoint's alerts are kept, the newest; the rest are said to be there.
    [TestMethod]
    public async Task The_newest_are_kept_and_more_than_that_is_said()
    {
        string many = string.Join(',', Enumerable.Range(0, AlertReader.Most + 1).Select(minute =>
            $$"""{"id": "a{{minute.ToString(CultureInfo.InvariantCulture)}}", "severity": "high", "status": "new", "createdDateTime": "{{clock.GetUtcNow().AddMinutes(-minute).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}}"}"""));
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{many}}]}""");

        SecurityAlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), null, openOnly: false, CancellationToken.None);

        Assert.AreEqual((AlertReader.Most, true, "a0"), (read.Alerts.Count, read.Capped, read.Alerts[0].Alert.Id));
        Assert.IsFalse(read.Alerts.Any(alert => alert.Alert.Id == $"a{AlertReader.Most.ToString(CultureInfo.InvariantCulture)}"));
    }

    // SecurityAlert.Read.All is what the read needs: the Azure CLI's token never has it, and a
    // profile's own app registration is given it. Graph's own hint for its code is kept.
    [TestMethod]
    public async Task A_refusal_for_want_of_a_permission_says_which_one_as_the_sign_in_needs_it_and_graphs_own_code_keeps_its_hint()
    {
        SecurityAlertReader browser = Reader(SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "TenantDisabled", "message": "The tenant is disabled."}}""");

        ApiException cli = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ReadAsync(TimeSpan.FromDays(1), null, openOnly: true, CancellationToken.None));
        ApiException app = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.ReadAsync(TimeSpan.FromDays(1), null, openOnly: true, CancellationToken.None));
        ApiException disabled = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ReadAsync(TimeSpan.FromDays(1), null, openOnly: true, CancellationToken.None));

        Assert.AreEqual(("alerts.all.hint.scope", 403), (cli.Hint?.Code, cli.Status));
        Assert.AreEqual("alerts.all.hint.scope.app", app.Hint?.Code);
        Assert.Contains("SecurityAlert.Read.All", app.Hint!.ToString());
        Assert.DoesNotContain("Azure CLI", app.Hint!.ToString());
        Assert.AreNotEqual("alerts.all.hint.scope", disabled.Hint?.Code);
    }

    [TestMethod]
    public async Task A_window_of_nothing_or_a_severity_that_is_none_is_refused_before_anything_is_sent()
    {
        _ = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.ReadAsync(TimeSpan.Zero, null, openOnly: true, CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => reader.ReadAsync(TimeSpan.FromDays(1), "severe", openOnly: true, CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    private SecurityAlertReader Reader(SignInMethod signIn) =>
        new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), clock, signIn);
}
