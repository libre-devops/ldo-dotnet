namespace LibreDevOps.Ldo.Core.Http;

/// <summary>The limits every request is held to.</summary>
public sealed record HttpLimits
{
    /// <summary>The limits used unless a test says otherwise.</summary>
    public static HttpLimits Default { get; } = new();

    /// <summary>How long one attempt may take, the reading of its answer included.</summary>
    public TimeSpan AttemptTime { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Whether a read is sent again after an attempt that ran out of <see cref="AttemptTime"/>.
    /// False for a client that asks a service's long questions (a hunting query), given longer
    /// than the service itself takes to give one up: when that time passes the question may
    /// still be running, and asking again would run it twice and keep the person waiting as long
    /// again. A connection that failed is still tried again.
    /// </summary>
    public bool SendAgainAfterTimeout { get; init; } = true;

    /// <summary>How many times a request may be sent in all.</summary>
    public int MaxSends { get; init; } = 4;

    /// <summary>The wait before the second send. It doubles before each send after that.</summary>
    public TimeSpan Backoff { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>The longest wait the doubling may reach.</summary>
    public TimeSpan MaxBackoff { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The longest wait a service may ask for with Retry-After.</summary>
    public TimeSpan MaxRetryAfter { get; init; } = TimeSpan.FromSeconds(120);

    /// <summary>How many pages a list may run to before it is given up as never ending.</summary>
    public int MaxPages { get; init; } = 1000;
}
