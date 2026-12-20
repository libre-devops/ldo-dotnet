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

    // 1,001 alerts over two pages, the one wanted the oldest: it is chosen before the newest are
    // kept, and every alert was read, so nothing was left out.
    [TestMethod]
    public async Task What_is_wanted_is_chosen_before_the_newest_are_kept()
    {
        network
            .Answer(HttpStatusCode.OK, Page(AlertReader.Most, "Informational", "2026-12-16T09:00:00Z", next: true))
            .Answer(HttpStatusCode.OK, $$"""{"value": [{{Alert("oldest", "2026-12-15T10:00:00Z", "High")}}]}""");

        AlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), alert => alert.Severity is "High", CancellationToken.None);

        Assert.AreEqual(("oldest", false), (read.Alerts.Single().Id, read.Capped));
        Assert.AreEqual(2, network.Sent.Count);
    }

    // More wanted than are kept, read over two pages: the newest are kept and the read says there are more.
    [TestMethod]
    public async Task More_wanted_than_are_kept_says_there_are_more()
    {
        network
            .Answer(HttpStatusCode.OK, Page(AlertReader.Most, "High", "2026-12-16T09:00:00Z", next: true))
            .Answer(HttpStatusCode.OK, $$"""{"value": [{{Alert("oldest", "2026-12-15T10:00:00Z", "High")}}]}""");

        AlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), alert => alert.Severity is "High", CancellationToken.None);

        Assert.AreEqual((AlertReader.Most, true), (read.Alerts.Count, read.Capped));
        Assert.IsFalse(read.Alerts.Any(alert => alert.Id == "oldest"), "The newest are kept.");
    }

    // One full page with no next one may be all Defender gave: however few are wanted, there may be more.
    [TestMethod]
    public async Task A_full_page_with_no_next_one_may_have_left_some_out_however_few_are_wanted()
    {
        network.Answer(HttpStatusCode.OK, Page(AlertReader.Most, "Informational", "2026-12-16T09:00:00Z", next: false));

        AlertList read = await reader.ReadAsync(TimeSpan.FromDays(1), alert => alert.Severity is "High", CancellationToken.None);

        Assert.AreEqual((0, true), (read.Alerts.Count, read.Capped));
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

    private static string Alert(string id, string? created, string severity = "Low") =>
        created is null
            ? $$"""{"id": "{{id}}", "title": "t", "severity": "{{severity}}", "status": "New"}"""
            : $$"""{"id": "{{id}}", "title": "t", "severity": "{{severity}}", "status": "New", "alertCreationTime": "{{created}}"}""";

    // A page of alerts of one severity, raised at one time, and the address of the next page if there is one.
    private static string Page(int count, string severity, string created, bool next)
    {
        StringBuilder items = new();
        for (int index = 0; index < count; index++)
        {
            _ = items.Append(index == 0 ? string.Empty : ",").Append(Alert(index.ToString(CultureInfo.InvariantCulture), created, severity));
        }

        string link = next ? """, "@odata.nextLink": "https://api.securitycenter.microsoft.com/api/alerts?$skiptoken=page2" """ : string.Empty;
        return $$"""{"value": [{{items}}]{{link}}}""";
    }
}
