using System.Diagnostics;
using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Core.Tracing;

/// <summary>
/// The only code that writes tags on a span. Every tag is named here, and holds a value that is safe
/// to send to a team's monitoring: no token, no query, no address beyond the host.
/// </summary>
public static class SpanTags
{
    /// <summary>The HTTP method.</summary>
    public const string HttpMethod = "http.request.method";

    /// <summary>The host the request went to.</summary>
    public const string ServerAddress = "server.address";

    /// <summary>The port the request went to.</summary>
    public const string ServerPort = "server.port";

    /// <summary>The answer's status.</summary>
    public const string StatusCode = "http.response.status_code";

    /// <summary>How many times the request had been sent before this attempt.</summary>
    public const string ResendCount = "http.request.resend_count";

    /// <summary>What sort of failure it was.</summary>
    public const string ErrorType = "error.type";

    /// <summary>The service's name.</summary>
    public const string Api = "ldo.api";

    /// <summary>Whether the request is one that is sent once only.</summary>
    public const string SendOnce = "ldo.http.send_once";

    /// <summary>The method that started the span, with its type's full name.</summary>
    public const string CodeFunction = "code.function.name";

    /// <summary>The source file the span was started in, from the repository's root.</summary>
    public const string CodeFile = "code.file.path";

    /// <summary>The line it was started on.</summary>
    public const string CodeLine = "code.line.number";

    /// <summary>How the work ended, as a fixed word such as succeeded, failed, cancelled or changed.</summary>
    public const string Outcome = "ldo.outcome";

    /// <summary>Whether the work was a preview: every read made, and nothing changed.</summary>
    public const string Preview = "ldo.preview";

    /// <summary>Every tag name this class writes.</summary>
    public static IReadOnlySet<string> Allowed { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        HttpMethod, ServerAddress, ServerPort, StatusCode, ResendCount, ErrorType, Api, SendOnce, CodeFunction, CodeFile, CodeLine, Outcome,
        Preview,
    };

    /// <summary>Stamps a span with the code that started it.</summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    /// <param name="site">Where it was started.</param>
    public static void Code(Activity? span, CodeSite site)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(CodeFunction, site.Function);
        span.SetTag(CodeFile, site.File);
        span.SetTag(CodeLine, site.Line);
#pragma warning restore RS0030
    }

    /// <summary>Reads back the code that started a span.</summary>
    /// <param name="span">The span.</param>
    /// <returns>Where it was started; empty, with line 0, for a span that no <see cref="SpanSite" /> started.</returns>
    public static CodeSite ReadCode(Activity span)
    {
        ArgumentNullException.ThrowIfNull(span);
        return new CodeSite(
            span.GetTagItem(CodeFunction) as string ?? string.Empty,
            span.GetTagItem(CodeFile) as string ?? string.Empty,
            span.GetTagItem(CodeLine) as int? ?? 0);
    }

    /// <summary>Says how the work ended.</summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    /// <param name="outcome">A fixed word, never a value from a service or a person.</param>
    public static void Ended(Activity? span, string outcome)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(Outcome, outcome);
#pragma warning restore RS0030
    }

    /// <summary>Says the work was stopped: by the person, so it is no failure.</summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    public static void Cancelled(Activity? span) => Ended(span, "cancelled");

    /// <summary>Says the work was a preview: its reads were made, and nothing was changed.</summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    public static void Previewed(Activity? span)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(Preview, true);
#pragma warning restore RS0030
    }

    /// <summary>
    /// Marks a span failed by an error: its type is the error's class, and the status says the error's code where it
    /// has one. The error's text never goes on a span, since it can hold what was typed or what a service said.
    /// </summary>
    /// <param name="span">The span, or null when nothing is listening.</param>
    /// <param name="error">What went wrong.</param>
    public static void Failed(Activity? span, Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (span is null)
        {
            return;
        }

        Ended(span, "failed");
#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(ErrorType, error.GetType().FullName);
#pragma warning restore RS0030
        span.SetStatus(ActivityStatusCode.Error, (error as LdoException)?.Code);
    }

    /// <summary>Tags an attempt at a request.</summary>
    /// <param name="span">The attempt's span, or null when nothing is listening.</param>
    /// <param name="api">The service's name.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="address">Where it went. Only the host and the port are written.</param>
    /// <param name="send">Which send this is, counted from one.</param>
    /// <param name="sendOnce">Whether it is a request that is sent once only.</param>
    public static void Attempt(Activity? span, string api, string method, Uri address, int send, bool sendOnce)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(Api, api);
        span.SetTag(HttpMethod, method);
        span.SetTag(ServerAddress, address.Host);
        span.SetTag(ServerPort, address.Port);
        span.SetTag(SendOnce, sendOnce);
        if (send > 1)
        {
            span.SetTag(ResendCount, send - 1);
        }
#pragma warning restore RS0030
    }

    /// <summary>Tags the status an attempt was answered with, and marks a refusal as an error.</summary>
    /// <param name="span">The attempt's span.</param>
    /// <param name="status">The status.</param>
    public static void Answered(Activity? span, int status)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(StatusCode, status);
        if (status >= 400)
        {
            span.SetTag(ErrorType, status);
            span.SetStatus(ActivityStatusCode.Error);
        }
#pragma warning restore RS0030
    }

    /// <summary>Marks a span as failed, naming the failure by its kind and never by its text.</summary>
    /// <param name="span">The span.</param>
    /// <param name="errorType">The kind of failure, such as timed out or the exception's type.</param>
    public static void Failed(Activity? span, string errorType)
    {
        if (span is null)
        {
            return;
        }

#pragma warning disable RS0030 // This is the one place tags are written.
        span.SetTag(ErrorType, errorType);
#pragma warning restore RS0030
        span.SetStatus(ActivityStatusCode.Error);
    }
}
