namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The words of the network test.</summary>
public static partial class CoreTexts
{
    /// <summary>No proxy was used.</summary>
    public static readonly TextEntry ProbeDirect = new("probe.direct", "direct");

    /// <summary>The service was reached.</summary>
    public static readonly TextEntry ProbeReached = new("probe.reached", "HTTP {status} in {seconds} s");

    /// <summary>A 401 without a token, which proves the way in.</summary>
    public static readonly TextEntry ProbeTokenNote = new("probe.token.note", "401 without a token is the answer expected");

    /// <summary>An answer the service does not give.</summary>
    public static readonly TextEntry ProbeUnexpected = new("probe.unexpected", "HTTP {status}, which {service} does not answer with");

    /// <summary>What an unexpected answer may mean.</summary>
    public static readonly TextEntry ProbeUnexpectedHint = new("probe.unexpected.hint", "Something between answered in its place: a proxy or a firewall may be blocking {service}.");

    /// <summary>The proxy wants a sign-in.</summary>
    public static readonly TextEntry ProbeProxySignIn = new("probe.proxy.sign.in", "the proxy {proxy} wants a sign-in of its own");

    /// <summary>What to do about a proxy wanting a sign-in.</summary>
    public static readonly TextEntry ProbeProxySignInHint = new("probe.proxy.sign.in.hint", "The proxy did not take this Windows sign-in: ask for this account to be let through, or run a local proxy such as Px that signs in for you, and set it in Windows' proxy settings.");

    /// <summary>The proxy refused to open the way, with its status.</summary>
    public static readonly TextEntry ProbeProxyRefused = new("probe.proxy.refused", "the proxy {proxy} would not open the way, and answered {status}");

    /// <summary>The proxy refused to open the way.</summary>
    public static readonly TextEntry ProbeProxyRefusedQuiet = new("probe.proxy.refused.quiet", "the proxy {proxy} would not open the way");

    /// <summary>What a refusal by the proxy may mean.</summary>
    public static readonly TextEntry ProbeProxyRefusedHint = new("probe.proxy.refused.hint", "The proxy may block {host}: ask for it to be let through.");

    /// <summary>The proxy could not be reached.</summary>
    public static readonly TextEntry ProbeProxyUnreachable = new("probe.proxy.unreachable", "cannot reach the proxy {proxy}");

    /// <summary>What to check when the proxy cannot be reached or is slow.</summary>
    public static readonly TextEntry ProbeProxyHint = new("probe.proxy.hint", "Check that the proxy set in Windows' settings, under Network and internet, Proxy, is right and running.");

    /// <summary>The service's name could not be looked up.</summary>
    public static readonly TextEntry ProbeNoName = new("probe.no.name", "{host} could not be looked up");

    /// <summary>Nothing answered.</summary>
    public static readonly TextEntry ProbeNoConnection = new("probe.no.connection", "no connection");

    /// <summary>Nothing answered in time.</summary>
    public static readonly TextEntry ProbeTimedOut = new("probe.timed.out", "no answer within {seconds} s");

    /// <summary>What to try when nothing answers directly.</summary>
    public static readonly TextEntry ProbeNoWayOutHint = new("probe.no.way.out.hint", "Nothing answered directly: this network may need a proxy. Set it in Windows' settings, under Network and internet, Proxy.");

    /// <summary>A certificate was not trusted.</summary>
    public static readonly TextEntry ProbeCertificate = new("probe.certificate", "the certificate presented was not trusted");

    /// <summary>A certificate was not trusted, and who issued it.</summary>
    public static readonly TextEntry ProbeCertificateFrom = new("probe.certificate.from", "the certificate presented, from {issuer}, was not trusted");

    /// <summary>What to do about a certificate not trusted.</summary>
    public static readonly TextEntry ProbeCertificateHint = new("probe.certificate.hint", "A proxy that inspects encrypted traffic presents a certificate of its own: ask for its root certificate to be added to this computer's Trusted Root Certification Authorities. The app never turns the check off.");

    /// <summary>Another failure.</summary>
    public static readonly TextEntry ProbeFailed = new("probe.failed", "failed: {error}");
}
