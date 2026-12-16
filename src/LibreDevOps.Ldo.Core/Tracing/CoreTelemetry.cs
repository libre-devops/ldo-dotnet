using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>The names of every source of spans and every meter, for an exporter, which is given them as text and references nothing of ours.</summary>
public static class CoreTelemetry
{
    /// <summary>Every source a span can come from: requests, runbook runs and runs of changes.</summary>
    public static IReadOnlyList<string> Sources { get; } = [ApiClient.SourceName, RunbookRunner.SourceName, ChangeRunner.SourceName];

    /// <summary>Every meter a measurement can come from.</summary>
    public static IReadOnlyList<string> Meters { get; } = [CoreMetrics.MeterName];
}
