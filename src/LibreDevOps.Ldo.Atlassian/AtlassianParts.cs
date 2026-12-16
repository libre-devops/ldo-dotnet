using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Secrets;

namespace LibreDevOps.Ldo.Atlassian;

/// <summary>Everything the Atlassian layer is given. The demo and the tests swap the clock, the transport and the secret store.</summary>
public sealed record AtlassianParts
{
    /// <summary>Tells the time.</summary>
    public required TimeProvider Clock { get; init; }

    /// <summary>Sends requests.</summary>
    public required ITransportSource Transport { get; init; }

    /// <summary>Where each profile's API token is kept.</summary>
    public required ISecretStore Secrets { get; init; }

    /// <summary>What the app calls itself to a service.</summary>
    public required string UserAgent { get; init; }

    /// <summary>The limits of each request.</summary>
    public HttpLimits Http { get; init; } = HttpLimits.Default;
}
