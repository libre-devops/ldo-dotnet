using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class AlertReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly AlertReader reader;

    public AlertReaderTests() =>
        reader = new AlertReader(new ApiClient(DefenderApi.Options(DefenderApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), "public", clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task The_window_is_filtered_by_defender_and_the_newest_come_first()
    {
        network.Answer(HttpStatusCode.OK, $$"""
            {"value": [
              {{Alert("old", "2026-12-15T09:00:00Z")}},
              {{Alert("new", "2026-12-16T09:00:00Z")}},
              {{Alert("too-old", "2026-12-01T09:00:00Z")}},
              {{Alert("undated", null)}}
            ]}
            """);

        AlertList read = await reader.ReadAsync(TimeSpan.FromDays(7), CancellationToken.None);

        Assert.AreEqual("new old undated", string.Join(' ', read.Alerts.Select(alert => alert.Id)));
        Assert.IsFalse(read.Capped);
        Uri sent = network.Sent.Single().Url;
        Assert.AreEqual("/api/alerts", sent.AbsolutePath);
        Assert.Contains("$filter=alertCreationTime ge 2026-12-09T09:30:00Z", Uri.UnescapeDataString(sent.Query));
        Assert.Contains("$top=1000", Uri.UnescapeDataString(sent.Query));
    }

    [TestMethod]
    public async Task A_full_read_says_there_may_be_more()
    {
        StringBuilder items = new();
        for (int index = 0; index < AlertReader.Most; index++)
        {
            items.Append(index == 0 ? string.Empty : ",").Append(Alert(index.ToString(CultureInfo.InvariantCulture), "2026-12-16T09:00:00Z"));
        }

        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{items}}]}""");

        AlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), CancellationToken.None);

        Assert.AreEqual((AlertReader.Most, true), (read.Alerts.Count, read.Capped));
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_alerts_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "The user does not have the View Data role."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ReadAsync(TimeSpan.FromDays(1), CancellationToken.None));

        Assert.Contains("Security Reader", Problem.From(error).Hint ?? string.Empty);
    }

    [TestMethod]
    public async Task A_cloud_without_defender_is_told_so_and_a_window_of_nothing_is_refused()
    {
        AlertReader nowhere = new(null, "China", clock);

        await Assert.ThrowsExactlyAsync<ConfigException>(() => nowhere.ReadAsync(TimeSpan.FromDays(1), CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.ReadAsync(TimeSpan.Zero, CancellationToken.None));
        Assert.IsEmpty(network.Sent);
    }

    private static string Alert(string id, string? created) =>
        created is null
            ? $$"""{"id": "{{id}}", "title": "t", "severity": "Low", "status": "New"}"""
            : $$"""{"id": "{{id}}", "title": "t", "severity": "Low", "status": "New", "alertCreationTime": "{{created}}"}""";
}
