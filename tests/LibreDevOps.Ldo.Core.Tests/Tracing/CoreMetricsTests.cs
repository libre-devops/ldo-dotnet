using LibreDevOps.Ldo.Core.Tracing;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Tracing;

[TestClass]
public sealed class CoreMetricsTests
{
    [TestMethod]
    public void A_request_is_measured_with_only_reviewed_tags_and_its_status_and_failure_when_it_has_them()
    {
        using MetricCollector<double> requests = new(CoreMetrics.RequestDuration);

        HttpExchange attempt = new() { Api = "graph", Method = "GET", Url = new Uri("https://graph.example/v1.0/things/abc?secret=x"), Send = 1, SentOnce = false, At = DateTimeOffset.UnixEpoch };
        CoreMetrics.Request(attempt with { Status = 404, Failure = "404", Took = TimeSpan.FromMilliseconds(250) });
        CoreMetrics.Request(attempt with { Failure = "timeout", Took = TimeSpan.FromSeconds(30) });
        CoreMetrics.Request(attempt with { Status = 200, Took = TimeSpan.FromSeconds(1) });

        IReadOnlyList<CollectedMeasurement<double>> measured = requests.GetMeasurementSnapshot();
        Assert.AreEqual("0.25 30 1", string.Join(' ', measured.Select(one => one.Value)));
        Assert.AreEqual((404, "404"), (measured[0].Tags[SpanTags.StatusCode], measured[0].Tags[SpanTags.ErrorType]));
        Assert.IsFalse(measured[1].Tags.ContainsKey(SpanTags.StatusCode));
        Assert.IsFalse(measured[2].Tags.ContainsKey(SpanTags.ErrorType));
        Assert.IsTrue(measured.SelectMany(one => one.Tags.Keys).All(SpanTags.Allowed.Contains));
        Assert.IsFalse(measured.SelectMany(one => one.Tags.Values).Any(value => $"{value}".Contains("abc", StringComparison.Ordinal) || $"{value}".Contains("secret", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void A_step_and_a_change_are_measured_by_how_they_ended()
    {
        using MetricCollector<double> steps = new(CoreMetrics.StepDuration);
        using MetricCollector<long> changes = new(CoreMetrics.ChangesSent);

        CoreMetrics.Step("succeeded", TimeSpan.FromSeconds(2), preview: false);
        CoreMetrics.Change("changed");

        Assert.AreEqual((2.0, "succeeded"), (steps.LastMeasurement?.Value, steps.LastMeasurement?.Tags[SpanTags.Outcome]));
        Assert.IsFalse(steps.LastMeasurement!.Tags.ContainsKey(SpanTags.Preview));
        Assert.AreEqual((1L, "changed"), (changes.LastMeasurement?.Value, changes.LastMeasurement?.Tags[SpanTags.Outcome]));
    }

    // A preview's steps are measured too, tagged so, and never counted as a run's.
    [TestMethod]
    public void A_step_of_a_preview_is_measured_with_the_preview_tag()
    {
        using MetricCollector<double> steps = new(CoreMetrics.StepDuration);

        CoreMetrics.Step("planned", TimeSpan.FromSeconds(1), preview: true);

        Assert.AreEqual(("planned", (object?)true), (steps.LastMeasurement?.Tags[SpanTags.Outcome], steps.LastMeasurement?.Tags[SpanTags.Preview]));
        Assert.IsTrue(steps.LastMeasurement!.Tags.Keys.All(SpanTags.Allowed.Contains));
    }
}
