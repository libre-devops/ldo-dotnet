using System.Diagnostics;
using System.Text;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>
/// What the diagnostics pane may see of one attempt at a request. It rides on the attempt's span as a custom property,
/// which no exporter reads, so none of it leaves the process: the whole address, query and all, and a request's body
/// are for the person at the machine only. It never holds a token, the Authorization header's value, or an answer's body.
/// </summary>
public sealed record HttpExchange
{
    /// <summary>The name of the custom property it rides on.</summary>
    public const string PropertyName = "ldo.http.exchange";

    /// <summary>The most of a request's body kept, in bytes; the rest is cut.</summary>
    public const int BodyLimit = 16 * 1024;

    /// <summary>The service's name.</summary>
    public required string Api { get; init; }

    /// <summary>The HTTP method.</summary>
    public required string Method { get; init; }

    /// <summary>The whole address, query included.</summary>
    public required Uri Url { get; init; }

    /// <summary>Which attempt this was, from 1.</summary>
    public required int Send { get; init; }

    /// <summary>Whether the request is one sent once only: a change.</summary>
    public required bool SentOnce { get; init; }

    /// <summary>When the attempt started.</summary>
    public required DateTimeOffset At { get; init; }

    /// <summary>The Authorization header's scheme, such as Bearer or Basic: never its value.</summary>
    public string? AuthScheme { get; init; }

    /// <summary>How long the attempt took.</summary>
    public TimeSpan Took { get; init; }

    /// <summary>How long it waited for its turn before it was sent, to keep within the service's limits.</summary>
    public TimeSpan Waited { get; init; }

    /// <summary>The status it was answered with, or null when there was no answer.</summary>
    public int? Status { get; init; }

    /// <summary>The answer's reason phrase.</summary>
    public string? Reason { get; init; }

    /// <summary>What sort of failure it was: the status from 400, timeout, cancelled or why there was no answer; null for none.</summary>
    public string? Failure { get; init; }

    /// <summary>The id the service gave the request, to quote to its support.</summary>
    public string? RequestId { get; init; }

    /// <summary>The request's body, to <see cref="BodyLimit" /> bytes, or null for none.</summary>
    public string? RequestJson { get; init; }

    /// <summary>Whether the body was longer than <see cref="BodyLimit" /> and was cut.</summary>
    public bool RequestJsonCut { get; init; }

    /// <summary>Reads the exchange a span carries.</summary>
    /// <param name="span">The span.</param>
    /// <returns>The exchange, or null for a span that is not an attempt at a request.</returns>
    public static HttpExchange? ReadFrom(Activity span)
    {
        ArgumentNullException.ThrowIfNull(span);
        return span.GetCustomProperty(PropertyName) as HttpExchange;
    }

    /// <summary>Puts the exchange on its span.</summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    internal void AttachTo(Activity? span) => span?.SetCustomProperty(PropertyName, this);

    /// <summary>A body as text, cut at <see cref="BodyLimit" />.</summary>
    /// <param name="json">The body's bytes.</param>
    /// <returns>The text, or null for no body, and whether it was cut.</returns>
    internal static (string? Json, bool Cut) Body(ReadOnlyMemory<byte> json) => json.Length switch
    {
        0 => (null, false),
        <= BodyLimit => (Encoding.UTF8.GetString(json.Span), false),
        _ => (Encoding.UTF8.GetString(json.Span[..BodyLimit]), true),
    };
}
