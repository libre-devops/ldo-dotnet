using System.Net;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud;

/// <summary>Everything the engine is given. The demo and the tests swap the clock, the transport and the credentials.</summary>
public sealed record EngineParts
{
    /// <summary>Tells the time.</summary>
    public required TimeProvider Clock { get; init; }

    /// <summary>Sends requests.</summary>
    public required ITransportSource Transport { get; init; }

    /// <summary>Makes each profile's credential.</summary>
    public required ICredentialFactory Credentials { get; init; }

    /// <summary>What the app calls itself to a service.</summary>
    public required string UserAgent { get; init; }

    /// <summary>What the network test sends through, made as <see cref="Transport"/> is; null to send through that.</summary>
    public ITransportSource? Probe { get; init; }

    /// <summary>The proxy requests go through, so the network test can say which; the system's own unless a test gives one.</summary>
    public IWebProxy Proxy { get; init; } = HttpClient.DefaultProxy;

    /// <summary>The time limits of signing in.</summary>
    public SignInOptions SignInLimits { get; init; } = SignInOptions.Default;

    /// <summary>The limits of each request.</summary>
    public HttpLimits Http { get; init; } = HttpLimits.Default;

    /// <summary>PIM's timings and limits.</summary>
    public PimOptions Pim { get; init; } = PimOptions.Default;
}
