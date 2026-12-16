namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// Keeps one service's requests within its limits: no more out at once than its pace allows, no
/// more in a stretch of time than its limits allow, and none at all while it has asked the app to
/// wait. Every request to the service goes through the one pacer, so a refusal one request meets
/// holds back the others too, rather than each finding the limit for itself.
/// </summary>
/// <param name="pace">The service's pace.</param>
/// <param name="clock">Tells the time, for the limits' windows and the waits.</param>
internal sealed class Pacer(Pace pace, TimeProvider clock)
{
    private readonly Lock gate = new();

    // The times of the requests each limit counted, oldest first, kept for as long as they count.
    private readonly Dictionary<string, Queue<DateTimeOffset>> counted = new(StringComparer.Ordinal);

    private DateTimeOffset heldUntil = DateTimeOffset.MinValue;
    private int outNow;

    // Finished when a request comes back, so one waiting for a place looks again.
    private TaskCompletionSource returned = Returned();

    /// <summary>Waits for a request's turn, and counts it.</summary>
    /// <param name="template">The request's path template, which names its operation.</param>
    /// <param name="path">The path it is sent to.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The turn, to give back once the answer has been read.</returns>
    public async Task<Turn> TakeTurnAsync(string template, string path, CancellationToken cancellationToken)
    {
        long started = clock.GetTimestamp();
        while (true)
        {
            TimeSpan wait;
            Task? place = null;
            lock (gate)
            {
                DateTimeOffset now = clock.GetUtcNow();
                wait = Later(heldUntil - now, Room(template, path, now));
                if (wait <= TimeSpan.Zero)
                {
                    if (outNow < pace.AtOnce)
                    {
                        outNow++;
                        Count(template, path, now);
                        return new Turn(this, clock.GetElapsedTime(started));
                    }

                    place = returned.Task;
                }
            }

            await (place ?? Task.Delay(wait, clock, cancellationToken)).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Holds back every request to the service for a time, as it asked; a shorter hold never cuts a longer one.</summary>
    /// <param name="wait">How long.</param>
    public void Hold(TimeSpan wait)
    {
        lock (gate)
        {
            DateTimeOffset until = clock.GetUtcNow() + wait;
            if (until > heldUntil)
            {
                heldUntil = until;
            }
        }
    }

    private static TaskCompletionSource Returned() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static TimeSpan Later(TimeSpan one, TimeSpan other) => one > other ? one : other;

    // How long until every limit covering the path has room: zero when they all have.
    private TimeSpan Room(string template, string path, DateTimeOffset now)
    {
        TimeSpan longest = TimeSpan.Zero;
        for (int rule = 0; rule < pace.Rules.Count; rule++)
        {
            PaceRule limit = pace.Rules[rule];
            if (!limit.Covers(path) || !counted.TryGetValue(Key(rule, limit, template), out Queue<DateTimeOffset>? times))
            {
                continue;
            }

            while (times.Count > 0 && times.Peek() + limit.Per <= now)
            {
                times.Dequeue();
            }

            if (times.Count >= limit.Count)
            {
                longest = Later(longest, times.Peek() + limit.Per - now);
            }
        }

        return longest;
    }

    private void Count(string template, string path, DateTimeOffset now)
    {
        for (int rule = 0; rule < pace.Rules.Count; rule++)
        {
            PaceRule limit = pace.Rules[rule];
            if (limit.Covers(path))
            {
                string key = Key(rule, limit, template);
                if (!counted.TryGetValue(key, out Queue<DateTimeOffset>? times))
                {
                    counted[key] = times = new Queue<DateTimeOffset>(limit.Count);
                }

                times.Enqueue(now);
            }
        }
    }

    private static string Key(int rule, PaceRule limit, string template) =>
        limit.EachOperation ? $"{rule} {template}" : $"{rule}";

    private void GiveBack()
    {
        TaskCompletionSource waiting;
        lock (gate)
        {
            outNow--;
            waiting = returned;
            returned = Returned();
        }

        waiting.TrySetResult();
    }

    /// <summary>A request's turn: given back once its answer has been read, to let the next one go.</summary>
    internal sealed class Turn : IDisposable
    {
        private Pacer? pacer;

        internal Turn(Pacer pacer, TimeSpan waited)
        {
            this.pacer = pacer;
            Waited = waited;
        }

        /// <summary>How long the request waited for its turn.</summary>
        public TimeSpan Waited { get; }

        /// <summary>Gives the turn back, once.</summary>
        public void Dispose() => Interlocked.Exchange(ref pacer, null)?.GiveBack();
    }
}
