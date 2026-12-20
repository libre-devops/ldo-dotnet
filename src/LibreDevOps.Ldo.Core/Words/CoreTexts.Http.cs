namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: talking to a service over HTTP.</summary>
public static partial class CoreTexts
{
    /// <summary>A service refused a request and gave no code.</summary>
    public static readonly TextEntry HttpRefused = new("http.refused", "{api}: {method} {path} failed with HTTP {status}: {message}");

    /// <summary>A service refused a request and gave its own code.</summary>
    public static readonly TextEntry HttpRefusedCode = new("http.refused.code", "{api}: {method} {path} failed with HTTP {status} ({code}): {message}");

    /// <summary>Stands in for a refusal's reason when the service gave none.</summary>
    public static readonly TextEntry HttpNoReason = new("http.no.reason", "no error message");

    /// <summary>A read got no answer, however many times it was sent.</summary>
    public static readonly TextEntry HttpNoAnswerAfter = new("http.no.answer.after", "{api}: {method} {path} failed after {sends} attempts: {why}.");

    /// <summary>A long question, such as a hunting query, got no answer in the time it is given, and was not asked again.</summary>
    public static readonly TextEntry HttpTimedOut = new("http.timed.out", "{api}: {method} {path} timed out after {seconds} s.");

    /// <summary>A change got no answer, and was not sent again.</summary>
    public static readonly TextEntry HttpNoAnswer = new("http.no.answer", "{api}: {method} {path} failed: {why}.");

    /// <summary>What to do about a change that got no answer.</summary>
    public static readonly TextEntry HttpNotSentAgainHint = new("http.not.sent.again.hint", "The request wasn't retried because it may have been applied. Check the current state before you retry.");

    /// <summary>Why there was no answer: the time ran out.</summary>
    public static readonly TextEntry HttpWhyTimedOut = new("http.why.timed.out", "timed out");

    /// <summary>Why there was no answer: no connection could be made.</summary>
    public static readonly TextEntry HttpWhyConnection = new("http.why.connection", "connection failed");

    /// <summary>Why there was no answer: the service's name could not be looked up.</summary>
    public static readonly TextEntry HttpWhyName = new("http.why.name", "DNS lookup failed");

    /// <summary>Why there was no answer: the proxy would not pass the request on.</summary>
    public static readonly TextEntry HttpWhyProxy = new("http.why.proxy", "proxy tunnel failed");

    /// <summary>Why there was no answer: the answer stopped part-way.</summary>
    public static readonly TextEntry HttpWhyCutOff = new("http.why.cut.off", "response ended early");

    /// <summary>Why there was no answer, for any other failure: its name.</summary>
    public static readonly TextEntry HttpWhyOther = new("http.why.other", "{error}");

    /// <summary>The service's certificate was not trusted, so nothing was sent.</summary>
    public static readonly TextEntry HttpCertificate = new("http.certificate", "{api}: {method} {path} wasn't sent: the server's certificate isn't trusted.");

    /// <summary>What to do about a certificate that is not trusted.</summary>
    public static readonly TextEntry HttpCertificateHint = new("http.certificate.hint", "If your network inspects TLS traffic, the proxy's root certificate must be in the Windows Trusted Root Certification Authorities store.");

    /// <summary>A sign-in would have gone to an address that is not the service's own.</summary>
    public static readonly TextEntry HttpRefusedOrigin = new("http.refused.origin", "{api}: blocked a request to {scheme}://{host}. Tokens are only sent to the service's own address.");

    /// <summary>A sign-in would have gone to an address that cannot be read.</summary>
    public static readonly TextEntry HttpRefusedUnreadable = new("http.refused.unreadable", "{api}: blocked a request to an invalid address.");

    /// <summary>An answer that is not JSON.</summary>
    public static readonly TextEntry HttpNotJson = new("http.not.json", "{api}: {method} {path} returned a response that isn't JSON.");

    /// <summary>An answer that is JSON, but not an object.</summary>
    public static readonly TextEntry HttpNotObject = new("http.not.object", "{api}: {method} {path} returned JSON that isn't an object.");

    /// <summary>A change was taken, but what came back could not be read.</summary>
    public static readonly TextEntry HttpAcceptedUnread = new("http.accepted.unread", "{api}: {method} {path} succeeded, but the response couldn't be read.");

    /// <summary>What to do about a change whose answer could not be read.</summary>
    public static readonly TextEntry HttpAcceptedUnreadHint = new("http.accepted.unread.hint", "The change was applied. Check the current state before you retry.");

    /// <summary>A page of a list had no list in it.</summary>
    public static readonly TextEntry HttpNoValue = new("http.no.value", "{api}: {path} returned a page with no 'value' array.");

    /// <summary>A list's next page was one already read.</summary>
    public static readonly TextEntry HttpLinkRepeated = new("http.link.repeated", "{api}: {path} returned the same next link twice. Paging stopped.");

    /// <summary>A list went on too long.</summary>
    public static readonly TextEntry HttpTooManyPages = new("http.too.many.pages", "{api}: {path} has more than {pages} pages. Paging stopped.");

    /// <summary>Hint: the service wants a fresh or stronger sign-in.</summary>
    public static readonly TextEntry HintClaims = new("http.hint.claims", "The session was revoked or doesn't meet a Conditional Access policy. Sign in again.");

    /// <summary>Hint: the service is switched off in the tenant.</summary>
    public static readonly TextEntry HintSuspended = new("http.hint.suspended", "The service is suspended in this tenant, usually because its licence or trial has expired.");

    /// <summary>Hint: a firewall keeps this machine out.</summary>
    public static readonly TextEntry HintFirewall = new("http.hint.firewall", "The resource's firewall doesn't allow this device's IP address.");

    /// <summary>Hint: signed in, but without the permission the call needs.</summary>
    public static readonly TextEntry HintPermission = new("http.hint.permission", "The token is valid but doesn't have the required permission.");

    /// <summary>Hint: the service would not take the sign-in.</summary>
    public static readonly TextEntry HintToken = new("http.hint.token", "The token was rejected. Check the profile's tenant and sign in again.");

    /// <summary>Hint: the signed-in account lacks a role.</summary>
    public static readonly TextEntry HintRole = new("http.hint.role", "The signed-in account doesn't have the required role or permission. If you're eligible for one, activate it in PIM.");
}
