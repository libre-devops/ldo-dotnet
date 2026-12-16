using System.Diagnostics;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>A span that starts a trace of its own, from <see cref="SpanSite.StartRoot" />, or a run's span, from <see cref="SpanSite.StartRun" />.</summary>
public sealed class RootSpan : IDisposable
{
    private readonly Activity? earlier;

    internal RootSpan(Activity? span, Activity? earlier)
    {
        Span = span;
        this.earlier = earlier;
    }

    /// <summary>The span; null when nothing is listening.</summary>
    public Activity? Span { get; }

    /// <summary>Stops the span and makes the span that was current before it current again.</summary>
    public void Dispose()
    {
        Span?.Dispose();
        Activity.Current = earlier;
    }
}
