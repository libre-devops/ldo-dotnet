using System.Collections.Concurrent;
using System.Diagnostics;

namespace LibreDevOps.Ldo.Testing.Tracing;

/// <summary>Listens to the named span sources while it lives, and keeps every span they stop, in the order they stopped.</summary>
public sealed class SpanRecorder : IDisposable
{
    private readonly ConcurrentQueue<Activity> stopped = new();
    private readonly ActivityListener listener;

    /// <summary>Starts listening.</summary>
    /// <param name="sources">The names of the sources to listen to.</param>
    public SpanRecorder(params string[] sources)
    {
        HashSet<string> names = [.. sources];
        listener = new ActivityListener
        {
            ShouldListenTo = source => names.Contains(source.Name),
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Enqueue,
        };
        ActivitySource.AddActivityListener(listener);
    }

    /// <summary>The spans stopped so far.</summary>
    public IReadOnlyList<Activity> Stopped => [.. stopped];

    /// <summary>The one span stopped with this name.</summary>
    /// <param name="name">The span's name.</param>
    /// <returns>The span.</returns>
    public Activity Named(string name) => Stopped.Single(span => span.DisplayName == name);

    /// <summary>Stops listening.</summary>
    public void Dispose() => listener.Dispose();
}
