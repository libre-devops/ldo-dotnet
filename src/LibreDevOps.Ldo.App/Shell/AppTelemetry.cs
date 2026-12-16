using System.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>
/// The spans of a person's actions on the pages. Each command is a trace of its own, so the diagnostics page and a
/// collector show which button a request came from.
/// </summary>
public static class AppTelemetry
{
    /// <summary>The name of the source the pages' spans come from.</summary>
    public const string SourceName = "LibreDevOps.Ldo.App";

    /// <summary>Every source of spans: the engine's and the pages'.</summary>
    public static IReadOnlyList<string> Sources { get; } = [.. CoreTelemetry.Sources, SourceName];

    /// <summary>The pages' source: each view model makes a <see cref="SpanSite" /> of its own on it.</summary>
    internal static ActivitySource Source { get; } = new(SourceName);
}
