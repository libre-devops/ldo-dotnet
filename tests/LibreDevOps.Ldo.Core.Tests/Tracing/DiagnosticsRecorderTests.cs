using System.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class DiagnosticsRecorderTests
{
    private const string SourceName = "LibreDevOps.Ldo.Tests.Diagnostics";
    private static readonly ActivitySource Source = new(SourceName);
    private static readonly SpanSite Spans = new(Source, typeof(DiagnosticsRecorderTests));

    [TestMethod]
    public void A_request_is_kept_with_the_spans_that_led_to_it_from_the_root_down()
    {
        using DiagnosticsRecorder recorder = new([SourceName]);
        int told = 0;
        recorder.Recorded += (_, _) => told++;

        using (Spans.StartRoot("run"))
        {
            using Activity? step = Spans.Start("step");
            Attempt(1);
            Spans.Start("no request")?.Dispose();
        }

        RecordedExchange kept = recorder.Exchanges.Single();
        Assert.AreEqual(("run step", 1), (string.Join(' ', kept.ReachedBy.Select(above => above.Name)), told));
        Assert.AreEqual(
            "LibreDevOps.Ldo.Core.Tests.Tracing.DiagnosticsRecorderTests.A_request_is_kept_with_the_spans_that_led_to_it_from_the_root_down",
            kept.ReachedBy[0].Code.Function);
        Assert.AreEqual(new Uri("https://graph.example/v1.0/things/1?x=1"), kept.Exchange.Url);
    }

    [TestMethod]
    public void Only_the_newest_requests_are_kept_newest_first()
    {
        using DiagnosticsRecorder recorder = new([SourceName]);

        for (int number = 1; number <= DiagnosticsRecorder.Keep + 5; number++)
        {
            Attempt(number);
        }

        IReadOnlyList<RecordedExchange> kept = recorder.Exchanges;
        Assert.AreEqual(DiagnosticsRecorder.Keep, kept.Count);
        Assert.AreEqual((DiagnosticsRecorder.Keep + 5, 6), (kept[0].Exchange.Send, kept[^1].Exchange.Send));
        Assert.IsEmpty(kept[0].ReachedBy);
    }

    [TestMethod]
    public void Once_disposed_it_keeps_nothing_more()
    {
        DiagnosticsRecorder recorder = new([SourceName]);
        recorder.Dispose();

        Attempt(1);

        Assert.IsEmpty(recorder.Exchanges);
    }

    [TestMethod]
    [DataRow(0, null, false, DisplayName = "no body")]
    [DataRow(10, 10, false, DisplayName = "a short body")]
    [DataRow(HttpExchange.BodyLimit, HttpExchange.BodyLimit, false, DisplayName = "a body at the limit")]
    [DataRow(HttpExchange.BodyLimit + 1, HttpExchange.BodyLimit, true, DisplayName = "a body past the limit")]
    public void A_body_is_kept_to_the_limit(int length, int? kept, bool cut)
    {
        (string? json, bool wasCut) = HttpExchange.Body(new byte[length].Select(_ => (byte)'a').ToArray());

        Assert.AreEqual((kept, cut), (json?.Length, wasCut));
    }

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new DiagnosticsRecorder(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => HttpExchange.ReadFrom(null!));
    }

    // An attempt at a request, as the API client makes one: a span carrying its exchange.
    private static void Attempt(int send)
    {
        using Activity? span = Spans.Start("GET /v1.0/things/{id}", ActivityKind.Client);
        new HttpExchange
        {
            Api = "graph",
            Method = "GET",
            Url = new Uri($"https://graph.example/v1.0/things/{send}?x=1"),
            Send = send,
            SentOnce = false,
            At = DateTimeOffset.UnixEpoch,
        }.AttachTo(span);
    }
}
