namespace LibreDevOps.Ldo.Core.Http;

/// <summary>The limits every request is held to.</summary>
public sealed record HttpLimits
{
    /// <summary>The limits used unless a test says otherwise.</summary>
    public static HttpLimits Default { get; } = new();

    /// <summary>How long one attempt may take, the reading of its answer included.</summary>
    public TimeSpan AttemptTime { get; init; } = TimeSpan.FromSeconds(30);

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
