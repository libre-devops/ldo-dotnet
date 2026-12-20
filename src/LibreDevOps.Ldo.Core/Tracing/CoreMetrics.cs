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

    /// <summary>Records one attempt at a request: its host, never its path, which can hold ids.</summary>
    /// <param name="attempt">The attempt.</param>
    internal static void Request(HttpExchange attempt)
    {
        TagList tags = new()
        {
            { SpanTags.Api, attempt.Api },
            { SpanTags.HttpMethod, attempt.Method },
            { SpanTags.ServerAddress, attempt.Url.Host },
        };
        if (attempt.Status is { } code)
        {
            tags.Add(SpanTags.StatusCode, code);
        }

        if (attempt.Failure is not null)
        {
            tags.Add(SpanTags.ErrorType, attempt.Failure);
        }

        RequestDuration.Record(attempt.Took.TotalSeconds, tags);
    }

    /// <summary>Records one runbook step.</summary>
    /// <param name="outcome">How it ended, as a fixed word.</param>
    /// <param name="took">How long it took.</param>
    /// <param name="preview">Whether it was a step of a preview, which is tagged so: a preview's steps are never taken for a run's.</param>
    internal static void Step(string outcome, TimeSpan took, bool preview)
    {
        TagList tags = new() { { SpanTags.Outcome, outcome } };
        if (preview)
        {
            tags.Add(SpanTags.Preview, true);
        }

        StepDuration.Record(took.TotalSeconds, tags);
    }

    /// <summary>Records one change sent.</summary>
    /// <param name="outcome">How it ended, as a fixed word.</param>
    internal static void Change(string outcome) =>
        ChangesSent.Add(1, new KeyValuePair<string, object?>(SpanTags.Outcome, outcome));
}
