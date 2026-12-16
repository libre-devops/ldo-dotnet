using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>
/// The app's measurements: how long requests and runbook steps take, and how changes end. This is the one place a
/// measurement is recorded, and each carries only tags from <see cref="SpanTags.Allowed" />.
/// </summary>
public static class CoreMetrics
{
    /// <summary>The name of the meter the measurements come from.</summary>
    public const string MeterName = "LibreDevOps.Ldo.Core";

    private static readonly Meter Meter = new(MeterName);

    /// <summary>How long each attempt at a request took, by service, method, host, status and failure.</summary>
    internal static readonly Histogram<double> RequestDuration = Meter.CreateHistogram<double>("http.client.request.duration", "s", "How long each attempt at a request took.");

    /// <summary>How long each runbook step took, by how it ended.</summary>
    internal static readonly Histogram<double> StepDuration = Meter.CreateHistogram<double>("ldo.runbook.step.duration", "s", "How long each runbook step took.");

    /// <summary>Each change sent, by how it ended.</summary>
    internal static readonly Counter<long> ChangesSent = Meter.CreateCounter<long>("ldo.changes.sent", "{change}", "Changes sent, by how each ended.");

    /// <summary>Records one attempt at a request.</summary>
    /// <param name="api">The service's name.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="host">The host it went to: never the path, which can hold ids.</param>
    /// <param name="status">The status it was answered with, or null when there was no answer.</param>
    /// <param name="failure">What sort of failure it was, or null for none.</param>
    /// <param name="took">How long it took.</param>
    internal static void Request(string api, string method, string host, int? status, string? failure, TimeSpan took)
    {
        TagList tags = new()
        {
            { SpanTags.Api, api },
            { SpanTags.HttpMethod, method },
            { SpanTags.ServerAddress, host },
        };
        if (status is { } code)
        {
            tags.Add(SpanTags.StatusCode, code);
        }

        if (failure is not null)
        {
            tags.Add(SpanTags.ErrorType, failure);
        }

        RequestDuration.Record(took.TotalSeconds, tags);
    }

    /// <summary>Records one runbook step.</summary>
    /// <param name="outcome">How it ended, as a fixed word.</param>
    /// <param name="took">How long it took.</param>
    internal static void Step(string outcome, TimeSpan took) =>
        StepDuration.Record(took.TotalSeconds, new KeyValuePair<string, object?>(SpanTags.Outcome, outcome));

    /// <summary>Records one change sent.</summary>
    /// <param name="outcome">How it ended, as a fixed word.</param>
    internal static void Change(string outcome) =>
        ChangesSent.Add(1, new KeyValuePair<string, object?>(SpanTags.Outcome, outcome));
}
