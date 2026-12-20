using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// Talks to one service: sends a request, sends it again when that is safe, reads the answer, and
/// turns a refusal into an error a person can act on.
/// </summary>
/// <remarks>
/// <para>A token is asked for before every send, goes in the Authorization header and nowhere else,
/// and goes only to the service's own address. No redirect is followed.</para>
/// <para>A read is sent up to four times. A write is sent again only when the service said it did
/// not take it, so a change is never made twice. Each attempt is a span on the source
/// <c>LibreDevOps.Ldo.Core</c>, named by the method and the path's template.</para>
/// <para>Every attempt waits its turn under the service's <see cref="Pace"/>: so many out at once,
/// within the limits the service publishes. When the service says it is busy (429 or 503) every
/// request to it waits as long as it asked, not only the one refused.</para>
/// </remarks>
/// <param name="options">The service.</param>
/// <param name="transport">What sends over the network.</param>
/// <param name="tokens">What gives the token.</param>
/// <param name="clock">Tells the time, for waits and time limits.</param>
public sealed partial class ApiClient(ApiClientOptions options, ITransportSource transport, ITokenSource tokens, TimeProvider clock)
{
    /// <summary>The name of the source every attempt's span comes from.</summary>
    public const string SourceName = "LibreDevOps.Ldo.Core";

    private static readonly SpanSite Spans = new(new ActivitySource(SourceName), typeof(ApiClient));
    private static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();
    private static readonly MediaTypeHeaderValue JsonType = new("application/json");

    // Graph names its id request-id; Resource Manager, x-ms-request-id.
    private static readonly string[] RequestIdHeaders = ["request-id", "x-ms-request-id"];

    private readonly Pacer pacer = new(options.Pace, clock);

    /// <summary>Draws the small random extra on a backoff wait. Tests give a fixed one.</summary>
    internal Func<TimeSpan> Jitter { get; init; } = () => TimeSpan.FromMilliseconds(RandomNumberGenerator.GetInt32(0, 500));

    /// <summary>Gives the address a request would go to, for a plan to show before anything is sent.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The address.</returns>
    public Uri AddressOf(ApiRequest request) => Origin.Resolve(options, request.Target);

    /// <summary>Sends a read and gives the answer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Stops the request and any wait before it is sent again.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="ApiException">The service refused, or gave no answer however many times it was asked.</exception>
    public Task<ApiResponse> GetAsync(ReadRequest request, CancellationToken cancellationToken) =>
        SendAsync(new Sending(request, request.Method, request.Target, request.Json, Resend.WhenSafe, false), cancellationToken);

    /// <summary>Reads every page of a list and gives every item.</summary>
    /// <param name="first">The request for the first page.</param>
    /// <param name="nextLinkName">The name of the next page's address in a page: @odata.nextLink for Graph, nextLink for Resource Manager.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The items, in the order the service gave them.</returns>
    /// <exception cref="ApiException">A page was refused, had no list, pointed somewhere else, repeated, or there were too many.</exception>
    public Task<PagedItems> ListAsync(ReadRequest first, string nextLinkName, CancellationToken cancellationToken) =>
        ListAsync(first, nextLinkName, int.MaxValue, cancellationToken);

    /// <summary>Reads the pages of a list until it has enough items, and gives no more than that.</summary>
    /// <param name="first">The request for the first page.</param>
    /// <param name="nextLinkName">The name of the next page's address in a page: @odata.nextLink for Graph, nextLink for Resource Manager.</param>
    /// <param name="most">The most items wanted: no page is read after it is reached.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The items, in the order the service gave them.</returns>
    /// <exception cref="ApiException">A page was refused, had no list, pointed somewhere else, repeated, or there were too many.</exception>
    public async Task<PagedItems> ListAsync(ReadRequest first, string nextLinkName, int most, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        List<JsonElement> items = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        Sending sending = new(first, first.Method, first.Target, first.Json, Resend.WhenSafe, false);
        for (int pages = 1; ; pages++)
        {
            ApiResponse page = await SendAsync(sending, cancellationToken).ConfigureAwait(false);
            if (!page.Body.TryGetProperty("value", out JsonElement value) || value.ValueKind != JsonValueKind.Array)
            {
                throw Refusal(CoreTexts.HttpNoValue, first);
            }

            items.AddRange(value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object));
            if (items.Count >= most)
            {
                return new PagedItems(items[..most], pages);
            }

            if (!page.Body.TryGetProperty(nextLinkName, out JsonElement link) || link.ValueKind != JsonValueKind.String || link.GetString() is not { Length: > 0 } next)
            {
                return new PagedItems(items, pages);
            }

            if (!seen.Add(next))
            {
                throw Refusal(CoreTexts.HttpLinkRepeated, first);
            }

            if (pages >= options.Limits.MaxPages)
            {
                throw Refusal(CoreTexts.HttpTooManyPages, first, new TextValue("pages", options.Limits.MaxPages));
            }

            // A next page is a plain GET of the address it names, which carries its own query.
            sending = new Sending(first, HttpMethod.Get, next, ReadOnlyMemory<byte>.Empty, Resend.WhenSafe, false);
        }
    }

    /// <summary>Sends a change, once, unless the service said it did not take it.</summary>
    /// <param name="request">The change.</param>
    /// <param name="permit">Leave to send it, spent here. A permit is used once.</param>
    /// <returns>The answer.</returns>
    /// <remarks>It takes no cancellation: a change that has started is finished, or its outcome is unknown.</remarks>
    /// <exception cref="NotSentAgainException">No answer came, so it may have been carried out, and it was not sent again.</exception>
    /// <exception cref="AcceptedUnreadException">It was taken, but the answer could not be read.</exception>
    /// <exception cref="ApiException">The service refused it.</exception>
    public Task<ApiResponse> WriteAsync(WriteRequest request, WritePermit permit)
    {
        permit.Use();
        return SendAsync(new Sending(request, request.Method, request.Target, request.Json, Resend.OnlyWhenRefused, request.EmptyAnswerAllowed), CancellationToken.None);
    }

    private async Task<ApiResponse> SendAsync(Sending sending, CancellationToken cancellationToken)
    {
        Uri address = Origin.Resolve(options, sending.Target);
        int sends = 0;

        // A source that would give the refused token again counts as renewed already: its first 401 is the answer.
        bool renewed = !tokens.CanRenew;
        while (true)
        {
            AccessToken token = await tokens.GetAsync(cancellationToken).ConfigureAwait(false);
            sends++;
            Answer answer;
            using (Pacer.Turn turn = await pacer.TakeTurnAsync(sending.Request.Template, address.AbsolutePath, cancellationToken).ConfigureAwait(false))
            {
                answer = await AttemptAsync(sending, address, token, sends, turn.Waited, cancellationToken).ConfigureAwait(false);
            }

            RetryDecision decision = RetryRules.Decide(sending.Mode, sends, renewed, answer.Result, options.Limits, Jitter());
            switch (decision.Step)
            {
                case NextStep.Done:
                    return Read(sending, address, answer);
                case NextStep.SendWithNewToken:
                    // The service would not take the token: fetch a new one and send once more, uncounted.
                    tokens.Drop(token);
                    renewed = true;
                    sends--;
                    break;
                case NextStep.WaitThenSend when answer.Result.Status is 429 or 503:
                    // The service is busy for every request, not this one alone: all wait, and the
                    // next turn is given after the wait.
                    pacer.Hold(decision.Wait);
                    break;
                case NextStep.WaitThenSend:
                    await Task.Delay(decision.Wait, clock, cancellationToken).ConfigureAwait(false);
                    break;
                case NextStep.Fail:
                default:
                    throw Failure(sending, address, answer, sends);
            }
        }
    }

    private async Task<Answer> AttemptAsync(Sending sending, Uri address, AccessToken token, int send, TimeSpan waited, CancellationToken cancellationToken)
    {
        using Activity? span = Spans.Start(sending.Method.Method + " " + sending.Request.Template, ActivityKind.Client);
        SpanTags.Attempt(span, options.Name, sending.Method.Method, address, send, sending.Mode == Resend.OnlyWhenRefused);
        using HttpRequestMessage message = Build(sending, address, token);
        using CancellationTokenSource limit = new(options.Limits.AttemptTime, clock);
        using CancellationTokenSource both = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        long started = clock.GetTimestamp();

        // What the attempt is recorded as, unless it ends another way: stopped by the caller.
        HttpExchange exchange = Exchange(sending, address, send, message) with { Failure = "cancelled", Waited = waited };
        try
        {
            using HttpResponseMessage response = await transport.GetInvoker().SendAsync(message, both.Token).ConfigureAwait(false);
            byte[] body = await response.Content.ReadAsByteArrayAsync(both.Token).ConfigureAwait(false);
            int status = (int)response.StatusCode;
            SpanTags.Answered(span, status);
            exchange = exchange with
            {
                Status = status,
                Reason = response.ReasonPhrase,
                RequestId = RequestIdOf(response),
                Failure = status >= 400 ? status.ToString(CultureInfo.InvariantCulture) : null,
            };
            ClaimsChallenge? challenge = ChallengeOf(response, status);
            return new Answer(
                AttemptResult.Answered(status, challenge is not null, RetryAfterOf(response)),
                status,
                response.ReasonPhrase,
                body,
                RequestIdOf(response),
                challenge,
                null)
            {
                // Where a redirect pointed is kept to say so: it is never followed.
                Location = status is >= 300 and < 400 && response.Headers.Location is { } location ? LocationOf(address, location) : null,
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Only the attempt's own time limit was reached: the caller did not stop it.
            exchange = exchange with { Failure = "timeout" };
            SpanTags.Failed(span, exchange.Failure);
            return Answer.None(AttemptResult.TimedOut, CoreTexts.HttpWhyTimedOut.With());
        }
        catch (HttpRequestException error) when (error.HttpRequestError == HttpRequestError.SecureConnectionError)
        {
            exchange = exchange with { Failure = nameof(HttpRequestError.SecureConnectionError) };
            SpanTags.Failed(span, exchange.Failure);
            return Answer.None(AttemptResult.CertificateFailure, CoreTexts.HttpWhyOther.With(new TextValue("error", error.HttpRequestError)));
        }
        catch (HttpRequestException error)
        {
            exchange = exchange with { Failure = error.HttpRequestError.ToString() };
            SpanTags.Failed(span, exchange.Failure);
            return Answer.None(AttemptResult.NoAnswer, Why(error.HttpRequestError));
        }
        catch (HttpIOException error)
        {
            exchange = exchange with { Failure = error.HttpRequestError.ToString() };
            SpanTags.Failed(span, exchange.Failure);
            return Answer.None(AttemptResult.NoAnswer, Why(error.HttpRequestError));
        }
        finally
        {
            exchange = exchange with { Took = clock.GetElapsedTime(started) };
            CoreMetrics.Request(exchange);
            exchange.AttachTo(span);
        }
    }

    // What the diagnostics pane may see of an attempt: the header's scheme, never its value.
    private HttpExchange Exchange(Sending sending, Uri address, int send, HttpRequestMessage message)
    {
        (string? json, bool cut) = sending.Method == HttpMethod.Get ? (null, false) : HttpExchange.Body(sending.Json);
        return new HttpExchange
        {
            Api = options.Name,
            Method = sending.Method.Method,
            Url = address,
            Send = send,
            SentOnce = sending.Mode == Resend.OnlyWhenRefused,
            At = clock.GetUtcNow(),
            AuthScheme = message.Headers.Authorization?.Scheme,
            RequestJson = json,
            RequestJsonCut = cut,
        };
    }

    // A new message for every attempt: one cannot be sent twice. Anything but a GET carries a
    // body, even an empty one, because the handler sends a request with none again by itself when
    // a pooled connection closes, and a change must never go twice.
    private HttpRequestMessage Build(Sending sending, Uri address, AccessToken token)
    {
        HttpRequestMessage message = new(sending.Method, address)
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.UserAgent.ParseAdd(options.UserAgent);
        message.Headers.ExpectContinue = false;
        token.ApplyTo(message);
        if (sending.Method != HttpMethod.Get)
        {
            ByteArrayContent content = new(sending.Json.ToArray());
            content.Headers.ContentType = JsonType;
            message.Content = content;
        }

        return message;
    }

    private ApiResponse Read(Sending sending, Uri address, Answer answer)
    {
        if (sending.EmptyAnswerAllowed && answer.Body.All(character => character is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
        {
            return new ApiResponse(answer.Status, EmptyObject, answer.RequestId, answer.Body.Length);
        }

        bool asIs = sending.Request is ReadRequest { AnswerAsIs: true };
        try
        {
            using JsonDocument document = JsonDocument.Parse(answer.Body);
            if (asIs || document.RootElement.ValueKind == JsonValueKind.Object || (document.RootElement.ValueKind == JsonValueKind.Array && sending.Request is ReadRequest { AnswerIsList: true }))
            {
                return new ApiResponse(answer.Status, document.RootElement.Clone(), answer.RequestId, answer.Body.Length);
            }

            throw Unread(sending, address, answer, CoreTexts.HttpNotObject, null);
        }
        catch (JsonException) when (asIs)
        {
            return new ApiResponse(answer.Status, EmptyObject, answer.RequestId, answer.Body.Length) { Raw = answer.Body };
        }
        catch (JsonException error)
        {
            throw Unread(sending, address, answer, CoreTexts.HttpNotJson, error);
        }
    }

    // A change that was taken is never reported as refused, however its answer reads.
    private ApiException Unread(Sending sending, Uri address, Answer answer, TextEntry readError, Exception? inner)
    {
        TextValue[] values = [new("api", options.Name), new("method", sending.Method.Method), new("path", address.AbsolutePath)];
        return sending.Mode == Resend.OnlyWhenRefused
            ? new AcceptedUnreadException(CoreTexts.HttpAcceptedUnread.With(values), CoreTexts.HttpAcceptedUnreadHint.With(), inner) { Api = options.Name, Status = answer.Status, RequestId = answer.RequestId }
            : new ApiException(readError.With(values), null, inner) { Api = options.Name, Status = answer.Status, RequestId = answer.RequestId };
    }

    private ApiException Failure(Sending sending, Uri address, Answer answer, int sends)
    {
        TextValue api = new("api", options.Name);
        TextValue method = new("method", sending.Method.Method);
        TextValue path = new("path", address.AbsolutePath);
        return answer.Result.Kind switch
        {
            AttemptKind.CertificateFailure => new ApiException(CoreTexts.HttpCertificate.With(api, method, path), CoreTexts.HttpCertificateHint.With()) { Api = options.Name },
            AttemptKind.NoAnswer or AttemptKind.TimedOut when sending.Mode == Resend.OnlyWhenRefused =>
                new NotSentAgainException(CoreTexts.HttpNoAnswer.With(api, method, path, new TextValue("why", answer.Why)), CoreTexts.HttpNotSentAgainHint.With()) { Api = options.Name },
            AttemptKind.TimedOut when !options.Limits.SendAgainAfterTimeout =>
                new ApiException(CoreTexts.HttpTimedOut.With(api, method, path, new TextValue("seconds", (long)options.Limits.AttemptTime.TotalSeconds))) { Api = options.Name },
            AttemptKind.NoAnswer or AttemptKind.TimedOut =>
                new ApiException(CoreTexts.HttpNoAnswerAfter.With(api, method, path, new TextValue("sends", sends), new TextValue("why", answer.Why))) { Api = options.Name },
            AttemptKind.Answered => ApiErrors.From(options, sending.Method, address, answer),
            _ => ApiErrors.From(options, sending.Method, address, answer),
        };
    }

    private ApiException Refusal(TextEntry text, ApiRequest request, params ReadOnlySpan<TextValue> more)
    {
        TextValue[] values = [new("api", options.Name), new("path", request.Path), .. more];
        return new ApiException(text.With(values)) { Api = options.Name };
    }

    private TimeSpan? RetryAfterOf(HttpResponseMessage response) => response.Headers.RetryAfter switch
    {
        { Delta: TimeSpan delta } => delta,
        { Date: DateTimeOffset date } => date - clock.GetUtcNow(),
        _ => null,
    };

    // Where a redirect pointed, read against the request's own address. A Location such as /login
    // reads as a file's address on Linux, so a file's address written with a slash first is read so too.
    private static Uri LocationOf(Uri address, Uri location) =>
        !location.IsAbsoluteUri || (location.IsFile && location.OriginalString.StartsWith('/')) ? new Uri(address, location.OriginalString) : location;

    private static string? RequestIdOf(HttpResponseMessage response)
    {
        foreach (string name in RequestIdHeaders)
        {
            if (response.Headers.TryGetValues(name, out IEnumerable<string>? values) && values.FirstOrDefault() is { Length: > 0 } id)
            {
                return id;
            }
        }

        return null;
    }

    // A refusal that asks for a stronger sign-in names insufficient_claims in WWW-Authenticate. The
    // demand is kept for the day the app can answer it, and never shown.
    private static ClaimsChallenge? ChallengeOf(HttpResponseMessage response, int status)
    {
        foreach (AuthenticationHeaderValue header in response.Headers.WwwAuthenticate)
        {
            if (header.Parameter is string parameter && parameter.Contains("insufficient_claims", StringComparison.OrdinalIgnoreCase))
            {
                Match claims = ClaimsValue().Match(parameter);
                return new ClaimsChallenge(status, claims.Success ? claims.Groups[1].Value : string.Empty);
            }
        }

        return null;
    }

    private static Phrase Why(HttpRequestError error) => error switch
    {
        HttpRequestError.ConnectionError => CoreTexts.HttpWhyConnection.With(),
        HttpRequestError.NameResolutionError => CoreTexts.HttpWhyName.With(),
        HttpRequestError.ProxyTunnelError => CoreTexts.HttpWhyProxy.With(),
        HttpRequestError.ResponseEnded => CoreTexts.HttpWhyCutOff.With(),
        HttpRequestError.Unknown or HttpRequestError.SecureConnectionError or HttpRequestError.HttpProtocolError
            or HttpRequestError.ExtendedConnectNotSupported or HttpRequestError.VersionNegotiationError
            or HttpRequestError.UserAuthenticationError or HttpRequestError.InvalidResponse
            or HttpRequestError.ConfigurationLimitExceeded => CoreTexts.HttpWhyOther.With(new TextValue("error", error)),
        _ => CoreTexts.HttpWhyOther.With(new TextValue("error", error)),
    };

    [GeneratedRegex(@"claims=""([^""]*)""")]
    private static partial Regex ClaimsValue();

    /// <summary>One request on its way: the request, what is actually sent, and the rules it is sent under.</summary>
    private sealed record Sending(ApiRequest Request, HttpMethod Method, string Target, ReadOnlyMemory<byte> Json, Resend Mode, bool EmptyAnswerAllowed);
}
