using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class IndicatorReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly IndicatorReader reader;

    public IndicatorReaderTests() =>
        reader = new IndicatorReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Every_page_is_read_and_the_newest_come_first()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "1", "indicatorValue": "198.51.100.7", "indicatorType": "IpAddress", "action": "Block", "creationTimeDateTimeUtc": "2026-12-01T10:00:00Z"},
              {"id": "2", "indicatorValue": "example.org", "indicatorType": "DomainName", "action": "Warn"}
            ],
            "@odata.nextLink": "https://api.securitycenter.microsoft.com/api/indicators?$skiptoken=abc"}
            """);
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "3", "indicatorValue": "a.example", "indicatorType": "DomainName", "action": "Allowed", "creationTimeDateTimeUtc": "2026-12-15T10:00:00Z"}
            ]}
            """);

        IReadOnlyList<Indicator> read = await reader.ReadAsync(CancellationToken.None);

        Assert.AreEqual("3 1 2", string.Join(' ', read.Select(indicator => indicator.Id)));
        Assert.AreEqual("/api/indicators", network.Sent[0].Url.AbsolutePath);
        Assert.AreEqual(string.Empty, network.Sent[0].Url.Query);
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task An_indicator_is_read_with_its_device_groups_maker_and_expiry()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [{
              "id": "995", "indicatorValue": "198.51.100.7", "indicatorType": "IpAddress", "action": "AlertAndBlock",
              "severity": "High", "title": "Known bad", "description": "From the feed.", "recommendedActions": "Isolate.",
              "application": "Edge", "generateAlert": true, "rbacGroupNames": ["Servers", "", 3, "Laptops"],
              "createdBy": "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0", "createdBySource": "Feed app", "lastUpdatedBy": "Feed app",
              "creationTimeDateTimeUtc": "2026-12-01T10:00:00Z", "lastUpdateTime": "2026-12-02T10:00:00Z", "expirationTime": "2026-12-16T09:00:00Z"
            }]}
            """);

        Indicator read = (await reader.ReadAsync(CancellationToken.None)).Single();

        Assert.AreEqual(("198.51.100.7", "IpAddress", "AlertAndBlock", "High", "Known bad"), (read.Value, read.Type, read.Action, read.Severity, read.Title));
        Assert.AreEqual(("From the feed.", "Isolate.", "Edge", true), (read.Description, read.RecommendedActions, read.Application, read.GenerateAlert));
        Assert.AreEqual("Servers, Laptops", string.Join(", ", read.DeviceGroups));
        Assert.AreEqual(("Feed app", "Feed app"), (read.CreatedBy, read.LastUpdatedBy));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero), read.LastUpdated);
        Assert.IsTrue(read.HasExpired(clock.GetUtcNow()));
        Assert.IsFalse(read with { Expires = null } is { } never && never.HasExpired(clock.GetUtcNow()));
    }

    [TestMethod]
    public async Task A_maker_is_named_by_the_most_readable_name_defender_gave()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"id": "1", "createdByDisplayName": "Avery Quinn", "createdBySource": "Portal", "createdBy": "AVERY@CONTOSO.EXAMPLE"},
              {"id": "2", "createdBy": "AVERY@CONTOSO.EXAMPLE"},
              {"id": "3"}
            ]}
            """);

        IReadOnlyList<Indicator> read = await reader.ReadAsync(CancellationToken.None);

        Assert.AreEqual("Avery Quinn|AVERY@CONTOSO.EXAMPLE|", string.Join('|', read.Select(indicator => indicator.CreatedBy)));
        Assert.IsFalse(read[2].GenerateAlert);
    }

    [TestMethod]
    public async Task A_refusal_says_defender_has_no_read_only_permission_for_them()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing application roles."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ReadAsync(CancellationToken.None));

        Assert.Contains("Ti.ReadWrite.All", Problem.From(error).Hint ?? string.Empty);
        Assert.Contains("no read-only permission", Problem.From(error).Hint ?? string.Empty);
    }

    [TestMethod]
    public async Task A_cloud_without_defender_is_told_so()
    {
        IndicatorReader nowhere = new(null, "China");

        await Assert.ThrowsExactlyAsync<ConfigException>(() => nowhere.ReadAsync(CancellationToken.None));
        Assert.IsEmpty(network.Sent);
    }
}
