using System.Diagnostics;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>
/// Keeps the last requests made, for the diagnostics pane, each with the chain of spans that led to it. It listens to
/// the named sources while it lives, in memory only: nothing it keeps is written down or sent.
/// </summary>
public sealed class DiagnosticsRecorder : IDisposable
{
    /// <summary>How many requests are kept: the oldest goes when one more comes.</summary>
    public const int Keep = 200;

    private readonly Lock gate = new();
    private readonly Queue<RecordedExchange> kept = new();
    private readonly ActivityListener listener;

    /// <summary>Starts listening.</summary>
    /// <param name="sources">The names of the sources to listen to.</param>
    public DiagnosticsRecorder(IReadOnlyList<string> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        HashSet<string> names = new(sources, StringComparer.Ordinal);
        listener = new ActivityListener
        {
            ShouldListenTo = source => names.Contains(source.Name),
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = Stopped,
        };
        ActivitySource.AddActivityListener(listener);
    }

    /// <summary>Raised, on whichever thread made the request, when one is recorded.</summary>
    public event EventHandler? Recorded;

    /// <summary>The requests kept, newest first.</summary>
    public IReadOnlyList<RecordedExchange> Exchanges
    {
        get
        {
            lock (gate)
            {
                return [.. kept.Reverse()];
            }
        }
    }

    /// <summary>Stops listening.</summary>
    public void Dispose() => listener.Dispose();

    // The spans above an attempt, from the root down: how the request was reached.
    private static List<SpanStep> Chain(Activity span)
    {
        List<SpanStep> steps = [];
        for (Activity? above = span.Parent; above is not null; above = above.Parent)
        {
            steps.Add(new SpanStep(above.DisplayName, SpanTags.ReadCode(above)));
        }

        steps.Reverse();
        return steps;
    }

    private void Stopped(Activity span)
    {
        if (HttpExchange.ReadFrom(span) is not { } exchange)
        {
            return;
        }

        RecordedExchange recorded = new(exchange, Chain(span));
        lock (gate)
        {
            kept.Enqueue(recorded);
            while (kept.Count > Keep)
            {
                _ = kept.Dequeue();
            }
        }

        Recorded?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>One request kept, and how it was reached.</summary>
/// <param name="Exchange">The request.</param>
/// <param name="ReachedBy">The spans above it, from the root down; empty for a request made on its own.</param>
public sealed record RecordedExchange(HttpExchange Exchange, IReadOnlyList<SpanStep> ReachedBy);

/// <summary>One span on the way to a request.</summary>
/// <param name="Name">The span's name.</param>
/// <param name="Code">The code that started it.</param>
public sealed record SpanStep(string Name, CodeSite Code);
