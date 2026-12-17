namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The words of the network test.</summary>
public static partial class CoreTexts
{
    /// <summary>No proxy was used.</summary>
    public static readonly TextEntry ProbeDirect = new("probe.direct", "direct");

    /// <summary>The service was reached.</summary>
    public static readonly TextEntry ProbeReached = new("probe.reached", "HTTP {status} in {seconds} s");

    /// <summary>A 401 without a token, which proves the way in.</summary>
    public static readonly TextEntry ProbeTokenNote = new("probe.token.note", "401 is expected without a token");

    /// <summary>An answer the service does not give.</summary>
    public static readonly TextEntry ProbeUnexpected = new("probe.unexpected", "HTTP {status}, not expected from {service}");

    /// <summary>What an unexpected answer may mean.</summary>
    public static readonly TextEntry ProbeUnexpectedHint = new("probe.unexpected.hint", "The response likely came from a proxy or firewall that is blocking {service}.");

    /// <summary>The proxy wants a sign-in.</summary>
    public static readonly TextEntry ProbeProxySignIn = new("probe.proxy.sign.in", "proxy {proxy} requires authentication");

    /// <summary>What to do about a proxy wanting a sign-in.</summary>
    public static readonly TextEntry ProbeProxySignInHint = new("probe.proxy.sign.in.hint", "The proxy rejected your Windows credentials. Ask your network team to allow this account, or run a local authenticating proxy such as Px and set it in Windows proxy settings.");

    /// <summary>The proxy refused to open the way, with its status.</summary>
    public static readonly TextEntry ProbeProxyRefused = new("probe.proxy.refused", "proxy {proxy} rejected the tunnel: HTTP {status}");

    /// <summary>The proxy refused to open the way.</summary>
    public static readonly TextEntry ProbeProxyRefusedQuiet = new("probe.proxy.refused.quiet", "proxy {proxy} rejected the tunnel");

    /// <summary>What a refusal by the proxy may mean.</summary>
    public static readonly TextEntry ProbeProxyRefusedHint = new("probe.proxy.refused.hint", "The proxy may be blocking {host}. Ask your network team to allow it.");

    /// <summary>The proxy could not be reached.</summary>
    public static readonly TextEntry ProbeProxyUnreachable = new("probe.proxy.unreachable", "can't reach proxy {proxy}");

    /// <summary>What to check when the proxy cannot be reached or is slow.</summary>
    public static readonly TextEntry ProbeProxyHint = new("probe.proxy.hint", "Check that the proxy in Windows Settings > Network & internet > Proxy is correct and running.");

    /// <summary>The service's name could not be looked up.</summary>
    public static readonly TextEntry ProbeNoName = new("probe.no.name", "DNS lookup failed for {host}");

    /// <summary>Nothing answered.</summary>
    public static readonly TextEntry ProbeNoConnection = new("probe.no.connection", "connection failed");

    /// <summary>Nothing answered in time.</summary>
    public static readonly TextEntry ProbeTimedOut = new("probe.timed.out", "timed out after {seconds} s");

    /// <summary>What to try when nothing answers directly.</summary>
    public static readonly TextEntry ProbeNoWayOutHint = new("probe.no.way.out.hint", "No direct connection. This network may require a proxy: set it in Windows Settings > Network & internet > Proxy.");

    /// <summary>A certificate was not trusted.</summary>
    public static readonly TextEntry ProbeCertificate = new("probe.certificate", "untrusted certificate");

    /// <summary>A certificate was not trusted, and who issued it.</summary>
    public static readonly TextEntry ProbeCertificateFrom = new("probe.certificate.from", "untrusted certificate issued by {issuer}");

    /// <summary>What to do about a certificate not trusted.</summary>
    public static readonly TextEntry ProbeCertificateHint = new("probe.certificate.hint", "A proxy that inspects TLS traffic presents its own certificate. Ask your network team to add its root certificate to this device's Trusted Root Certification Authorities. Certificate validation is never turned off.");

    /// <summary>Another failure.</summary>
    public static readonly TextEntry ProbeFailed = new("probe.failed", "failed: {error}");
}
