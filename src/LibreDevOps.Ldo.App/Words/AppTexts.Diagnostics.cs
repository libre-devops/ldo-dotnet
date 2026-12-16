using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the diagnostics page.</summary>
public static partial class AppTexts
{
    /// <summary>The diagnostics page's name in the list of pages.</summary>
    public static readonly TextEntry DiagnosticsName = new("diagnostics.name", "Diagnostics");

    /// <summary>The diagnostics page's title.</summary>
    public static readonly TextEntry DiagnosticsTitle = new("diagnostics.title", "Diagnostics");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry DiagnosticsIntro = new("diagnostics.intro", "Every request the app has sent since it opened, newest first: the last 200, kept in memory only, never written down or sent anywhere. Copy one as curl to send it again yourself, with your own token in TOKEN.");

    /// <summary>Said before any request is sent.</summary>
    public static readonly TextEntry DiagnosticsEmpty = new("diagnostics.empty", "No requests yet. Each one the app sends shows here as it ends.");

    /// <summary>How long a request took.</summary>
    public static readonly TextEntry DiagnosticsTook = new("diagnostics.took", "{ms} ms", kind: TextKind.Label);

    /// <summary>A request with no answer, and why.</summary>
    public static readonly TextEntry DiagnosticsNoAnswer = new("diagnostics.no.answer", "no answer: {failure}", kind: TextKind.Label);

    /// <summary>Which attempt a request was, past the first.</summary>
    public static readonly TextEntry DiagnosticsAttempt = new("diagnostics.attempt", "attempt {send}", kind: TextKind.Label);

    /// <summary>A change, which is sent once only.</summary>
    public static readonly TextEntry DiagnosticsSentOnce = new("diagnostics.sent.once", "sent once only", kind: TextKind.Label);

    /// <summary>How long a request waited for its turn, to keep within the service's limits.</summary>
    public static readonly TextEntry DiagnosticsWaited = new("diagnostics.waited", "waited {seconds} s for the service's limits", kind: TextKind.Label);

    /// <summary>A request made on its own.</summary>
    public static readonly TextEntry DiagnosticsAlone = new("diagnostics.alone", "Sent on its own, not from a runbook or a run of changes.");

    /// <summary>One span on the way to a request: its name, then the code that started it.</summary>
    public static readonly TextEntry DiagnosticsReachedBy = new("diagnostics.reached.by", "{name}: {function}, {file} line {line}");

    /// <summary>Said of a body longer than the pane keeps.</summary>
    public static readonly TextEntry DiagnosticsCut = new("diagnostics.cut", "The body was longer than 16 KB and is cut here.");

    /// <summary>The first line of a curl command whose body was cut.</summary>
    public static readonly TextEntry DiagnosticsCurlCut = new("diagnostics.curl.cut", "# The body was cut at 16 KB: this is not all of it.");

    /// <summary>What a screen reader calls the list of requests.</summary>
    public static readonly TextEntry DiagnosticsRequests = new("diagnostics.requests", "Requests, newest first", kind: TextKind.Label);

    /// <summary>The copy button.</summary>
    public static readonly TextEntry DiagnosticsCopy = new("diagnostics.copy", "Copy as curl", kind: TextKind.Label);

    /// <summary>Said once a request is copied.</summary>
    public static readonly TextEntry DiagnosticsCopied = new("diagnostics.copied", "Copied. Paste it in a shell with your token in TOKEN.");

    /// <summary>Said when the clipboard could not be written.</summary>
    public static readonly TextEntry DiagnosticsCopyFailed = new("diagnostics.copy.failed", "The clipboard was busy. Try again.");

    /// <summary>The address's label.</summary>
    public static readonly TextEntry DiagnosticsAddressLabel = new("diagnostics.label.address", "address", kind: TextKind.Label);

    /// <summary>The status's label.</summary>
    public static readonly TextEntry DiagnosticsStatusLabel = new("diagnostics.label.status", "status", kind: TextKind.Label);

    /// <summary>The request id's label.</summary>
    public static readonly TextEntry DiagnosticsRequestIdLabel = new("diagnostics.label.request.id", "request id", kind: TextKind.Label);

    /// <summary>The label of how it was reached.</summary>
    public static readonly TextEntry DiagnosticsReachedByLabel = new("diagnostics.label.reached.by", "how it was reached", kind: TextKind.Label);

    /// <summary>The body's label.</summary>
    public static readonly TextEntry DiagnosticsBodyLabel = new("diagnostics.label.body", "what was sent", kind: TextKind.Label);

    /// <summary>The status bar's count of requests since the app opened.</summary>
    public static readonly TextEntry DiagnosticsCount = new("diagnostics.count", "{count} request", "{count} requests");

    /// <summary>The status bar's count of requests, with how many failed.</summary>
    public static readonly TextEntry DiagnosticsCountFailed = new("diagnostics.count.failed", "{count} request, {failed} failed", "{count} requests, {failed} failed");

    /// <summary>The rail's note on failed requests not looked at yet.</summary>
    public static readonly TextEntry DiagnosticsUnseen = new("diagnostics.unseen", "{count} failed request not looked at yet", "{count} failed requests not looked at yet");
}
