using System.Globalization;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>One request on the diagnostics page: a line in the list, and what the page shows of it when chosen.</summary>
/// <param name="recorded">The request, as recorded.</param>
/// <param name="zone">The time zone times are shown in; UTC when null.</param>
public sealed class RequestRow(RecordedExchange recorded, TimeZoneInfo? zone = null)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenRequest.Format(new TextValue("method", Method), new TextValue("address", ShortAddress), new TextValue("status", StatusText));

    /// <summary>The request, as recorded.</summary>
    public RecordedExchange Recorded { get; } = recorded ?? throw new ArgumentNullException(nameof(recorded));

    /// <summary>The request.</summary>
    public HttpExchange Exchange => Recorded.Exchange;

    /// <summary>When it started, in the time zone times are shown in, to the second.</summary>
    public string TimeText => TimeZoneInfo.ConvertTime(Exchange.At, zone ?? TimeZoneInfo.Utc).ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>The method.</summary>
    public string Method => Exchange.Method;

    /// <summary>The host, then the path and query.</summary>
    public string ShortAddress => Exchange.Url.Host + Exchange.Url.PathAndQuery;

    /// <summary>The whole address.</summary>
    public string Address => Exchange.Url.AbsoluteUri;

    /// <summary>The status, or that there was no answer and why.</summary>
    public string StatusText => Exchange.Status is { } status
        ? status.ToString(CultureInfo.InvariantCulture)
        : AppTexts.DiagnosticsNoAnswer.Format(new TextValue("failure", Exchange.Failure ?? string.Empty));

    /// <summary>Whether it failed: no answer, or a status from 400.</summary>
    public bool Failed => Exchange.Failure is not null;

    /// <summary>How long it took.</summary>
    public string TookText => AppTexts.DiagnosticsTook.Format(new TextValue("ms", Math.Round(Exchange.Took.TotalMilliseconds).ToString(CultureInfo.InvariantCulture)));

    /// <summary>Which attempt it was, whether it is sent once only, and how long it waited for its turn, or nothing for a first attempt at a read sent at once.</summary>
    public string AttemptText => string.Join(", ", Attempt());

    /// <summary>The id the service gave it, or nothing.</summary>
    public string RequestId => Exchange.RequestId ?? string.Empty;

    /// <summary>Whether the service gave it an id.</summary>
    public bool HasRequestId => Exchange.RequestId is not null;

    /// <summary>The spans that led to it, one a line from the root down, or that it was sent on its own.</summary>
    public string ReachedByText => Recorded.ReachedBy.Count == 0
        ? AppTexts.DiagnosticsAlone.Format()
        : string.Join('\n', Recorded.ReachedBy.Select(Step));

    /// <summary>What was sent, or nothing for a read.</summary>
    public string BodyText => Exchange.RequestJson ?? string.Empty;

    /// <summary>Whether anything was sent.</summary>
    public bool HasBody => Exchange.RequestJson is not null;

    /// <summary>Whether what was sent was cut.</summary>
    public bool BodyCut => Exchange.RequestJsonCut;

    private static string Step(SpanStep step) => AppTexts.DiagnosticsReachedBy.Format(
        new TextValue("name", step.Name),
        new TextValue("function", step.Code.Function),
        new TextValue("file", step.Code.File),
        new TextValue("line", step.Code.Line));

    private IEnumerable<string> Attempt()
    {
        if (Exchange.Send > 1)
        {
            yield return AppTexts.DiagnosticsAttempt.Format(new TextValue("send", Exchange.Send));
        }

        if (Exchange.SentOnce)
        {
            yield return AppTexts.DiagnosticsSentOnce.Format();
        }

        // A wait under half a second is the ordinary give and take of requests side by side.
        if (Exchange.Waited >= TimeSpan.FromSeconds(0.5))
        {
            yield return AppTexts.DiagnosticsWaited.Format(new TextValue("seconds", Math.Round(Exchange.Waited.TotalSeconds, 1).ToString(CultureInfo.InvariantCulture)));
        }
    }
}
