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

        CoreMetrics.Request("graph", "GET", "graph.example", 404, "404", TimeSpan.FromMilliseconds(250));
        CoreMetrics.Request("graph", "GET", "graph.example", null, "timeout", TimeSpan.FromSeconds(30));
        CoreMetrics.Request("graph", "GET", "graph.example", 200, null, TimeSpan.FromSeconds(1));

        IReadOnlyList<CollectedMeasurement<double>> measured = requests.GetMeasurementSnapshot();
        Assert.AreEqual("0.25 30 1", string.Join(' ', measured.Select(one => one.Value)));
        Assert.AreEqual((404, "404"), (measured[0].Tags[SpanTags.StatusCode], measured[0].Tags[SpanTags.ErrorType]));
        Assert.IsFalse(measured[1].Tags.ContainsKey(SpanTags.StatusCode));
        Assert.IsFalse(measured[2].Tags.ContainsKey(SpanTags.ErrorType));
        Assert.IsTrue(measured.SelectMany(one => one.Tags.Keys).All(SpanTags.Allowed.Contains));
    }

    [TestMethod]
    public void A_step_and_a_change_are_measured_by_how_they_ended()
    {
        using MetricCollector<double> steps = new(CoreMetrics.StepDuration);
        using MetricCollector<long> changes = new(CoreMetrics.ChangesSent);

        CoreMetrics.Step("succeeded", TimeSpan.FromSeconds(2));
        CoreMetrics.Change("changed");

        Assert.AreEqual((2.0, "succeeded"), (steps.LastMeasurement?.Value, steps.LastMeasurement?.Tags[SpanTags.Outcome]));
        Assert.AreEqual((1L, "changed"), (changes.LastMeasurement?.Value, changes.LastMeasurement?.Tags[SpanTags.Outcome]));
    }
}
