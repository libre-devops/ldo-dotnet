using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// Tries the way out to services as every call goes (the same proxy, proxy sign-in and certificate
/// checks), asking each for something it answers without a sign-in, as <c>ldo network test</c> does.
/// When one is not reached it says why and what to try: the proxy wants a sign-in, the proxy is not
/// there, nothing answers directly, or a certificate is not trusted, naming who issued it. It sends
/// no token, and each request goes once.
/// </summary>
/// <param name="transport">Sends the requests.</param>
/// <param name="proxy">The proxy the requests go through, to say which; the system's own in the app.</param>
/// <param name="clock">Times each request and ends it when it takes too long.</param>
/// <param name="userAgent">Says what is asking.</param>
public sealed partial class NetworkProbe(ITransportSource transport, IWebProxy proxy, TimeProvider clock, string userAgent)
{
    /// <summary>How long each service is given to answer.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Tries each service at once.</summary>
    /// <param name="targets">The services.</param>
    /// <param name="cancellationToken">Stops the tries.</param>
    /// <returns>How each went, in the order given.</returns>
    public async Task<IReadOnlyList<ProbeResult>> ProbeAllAsync(IReadOnlyList<ProbeTarget> targets, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(targets);
        return await Task.WhenAll(targets.Select(target => ProbeAsync(target, cancellationToken))).ConfigureAwait(false);
    }

    /// <summary>Tries one service.</summary>
    /// <param name="target">The service.</param>
    /// <param name="cancellationToken">Stops the try.</param>
    /// <returns>How it went.</returns>
    public async Task<ProbeResult> ProbeAsync(ProbeTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        Uri? through = Through(target.Address);
        string via = through is null ? CoreTexts.ProbeDirect.Format() : $"{through.Host}:{through.Port}";
        long started = clock.GetTimestamp();
        using CancellationTokenSource limit = new(Patience, clock);
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        using HttpRequestMessage request = new(HttpMethod.Get, target.Address);
        request.Headers.UserAgent.TryParseAdd(userAgent);
        try
        {
            using HttpResponseMessage answer = await transport.GetInvoker().SendAsync(request, either.Token).ConfigureAwait(false);
            return Answered(target, via, (int)answer.StatusCode, clock.GetElapsedTime(started));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Phrase hint = through is null ? CoreTexts.ProbeNoWayOutHint.With() : CoreTexts.ProbeProxyHint.With();
            return new ProbeResult(target, via, false, null, CoreTexts.ProbeTimedOut.With(new TextValue("seconds", (int)Patience.TotalSeconds)), hint, clock.GetElapsedTime(started));
        }
        catch (HttpRequestException error)
        {
            (Phrase detail, Phrase? hint) = Failed(target, through, via, error);
            return new ProbeResult(target, via, false, null, detail, hint, clock.GetElapsedTime(started));
        }
    }

    private static ProbeResult Answered(ProbeTarget target, string via, int status, TimeSpan took)
    {
        TextValue service = new("service", target.Service.ToString());
        if (status == 407)
        {
            return new ProbeResult(target, via, false, status, CoreTexts.ProbeProxySignIn.With(new TextValue("proxy", via)), CoreTexts.ProbeProxySignInHint.With(), took);
        }

        if (!target.Expected.Contains(status))
        {
            return new ProbeResult(target, via, false, status, CoreTexts.ProbeUnexpected.With(new TextValue("status", status), service), CoreTexts.ProbeUnexpectedHint.With(service), took);
        }

        string seconds = took.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture);
        return new ProbeResult(target, via, true, status, CoreTexts.ProbeReached.With(new TextValue("status", status), new TextValue("seconds", seconds)), null, took);
    }

    // What went wrong, by what .NET says of it, and what to try.
    private (Phrase Detail, Phrase? Hint) Failed(ProbeTarget target, Uri? through, string via, HttpRequestException error)
    {
        TextValue proxyName = new("proxy", via);
        TextValue host = new("host", target.Address.Host);
        return error.HttpRequestError switch
        {
            // The proxy answered its CONNECT with something other than yes; .NET says what only in its message.
            HttpRequestError.ProxyTunnelError => TunnelStatus(error) switch
            {
                407 => (CoreTexts.ProbeProxySignIn.With(proxyName), CoreTexts.ProbeProxySignInHint.With()),
                { } status => (CoreTexts.ProbeProxyRefused.With(proxyName, new TextValue("status", status)), CoreTexts.ProbeProxyRefusedHint.With(host)),
                null => (CoreTexts.ProbeProxyRefusedQuiet.With(proxyName), CoreTexts.ProbeProxyRefusedHint.With(host)),
            },
            HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError when through is not null =>
                (CoreTexts.ProbeProxyUnreachable.With(proxyName), CoreTexts.ProbeProxyHint.With()),
            HttpRequestError.NameResolutionError => (CoreTexts.ProbeNoName.With(host), CoreTexts.ProbeNoWayOutHint.With()),
            HttpRequestError.ConnectionError => (CoreTexts.ProbeNoConnection.With(), CoreTexts.ProbeNoWayOutHint.With()),
            HttpRequestError.SecureConnectionError => (transport as ICertificateWitness)?.IssuerRefused(target.Address.Host) is { } issuer
                ? (CoreTexts.ProbeCertificateFrom.With(new TextValue("issuer", issuer)), CoreTexts.ProbeCertificateHint.With())
                : (CoreTexts.ProbeCertificate.With(), CoreTexts.ProbeCertificateHint.With()),
            HttpRequestError.Unknown or HttpRequestError.HttpProtocolError or HttpRequestError.ExtendedConnectNotSupported
                or HttpRequestError.VersionNegotiationError or HttpRequestError.UserAuthenticationError
                or HttpRequestError.ResponseEnded or HttpRequestError.InvalidResponse or HttpRequestError.ConfigurationLimitExceeded =>
                (CoreTexts.ProbeFailed.With(new TextValue("error", error.HttpRequestError)), null),
            _ => (CoreTexts.ProbeFailed.With(new TextValue("error", error.HttpRequestError)), null),
        };
    }

    // The proxy a request to the address goes through, or null when it goes direct.
    private Uri? Through(Uri address) =>
        proxy.IsBypassed(address) || proxy.GetProxy(address) is not { } found || found == address ? null : found;

    private static int? TunnelStatus(HttpRequestException error) =>
        error.StatusCode is { } code ? (int)code
            : TunnelCode().Match(error.Message) is { Success: true } found ? int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture)
            : null;

    [GeneratedRegex("'([1-5][0-9]{2})'")]
    private static partial Regex TunnelCode();
}
