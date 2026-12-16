namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: talking to a service over HTTP.</summary>
public static partial class CoreTexts
{
    /// <summary>A service refused a request and gave no code.</summary>
    public static readonly TextEntry HttpRefused = new("http.refused", "{api} refused {method} {path} (HTTP {status}): {message}");

    /// <summary>A service refused a request and gave its own code.</summary>
    public static readonly TextEntry HttpRefusedCode = new("http.refused.code", "{api} refused {method} {path} (HTTP {status} {code}): {message}");

    /// <summary>Stands in for a refusal's reason when the service gave none.</summary>
    public static readonly TextEntry HttpNoReason = new("http.no.reason", "no reason given");

    /// <summary>A read got no answer, however many times it was sent.</summary>
    public static readonly TextEntry HttpNoAnswerAfter = new("http.no.answer.after", "{api}: {method} {path} got no answer after {sends} tries ({why}).");

    /// <summary>A change got no answer, and was not sent again.</summary>
    public static readonly TextEntry HttpNoAnswer = new("http.no.answer", "{api}: {method} {path} got no answer ({why}).");

    /// <summary>What to do about a change that got no answer.</summary>
    public static readonly TextEntry HttpNotSentAgainHint = new("http.not.sent.again.hint", "It was not sent again, in case it was carried out: look at what changed before you try it again.");

    /// <summary>Why there was no answer: the time ran out.</summary>
    public static readonly TextEntry HttpWhyTimedOut = new("http.why.timed.out", "timed out");

    /// <summary>Why there was no answer: no connection could be made.</summary>
    public static readonly TextEntry HttpWhyConnection = new("http.why.connection", "could not connect");

    /// <summary>Why there was no answer: the service's name could not be looked up.</summary>
    public static readonly TextEntry HttpWhyName = new("http.why.name", "the name could not be looked up");

    /// <summary>Why there was no answer: the proxy would not pass the request on.</summary>
    public static readonly TextEntry HttpWhyProxy = new("http.why.proxy", "the proxy would not pass it on");

    /// <summary>Why there was no answer: the answer stopped part-way.</summary>
    public static readonly TextEntry HttpWhyCutOff = new("http.why.cut.off", "the answer was cut off");

    /// <summary>Why there was no answer, for any other failure: its name.</summary>
    public static readonly TextEntry HttpWhyOther = new("http.why.other", "{error}");

    /// <summary>The service's certificate was not trusted, so nothing was sent.</summary>
    public static readonly TextEntry HttpCertificate = new("http.certificate", "{api}: {method} {path} was not sent, because the service's certificate is not trusted.");

    /// <summary>What to do about a certificate that is not trusted.</summary>
    public static readonly TextEntry HttpCertificateHint = new("http.certificate.hint", "If this network inspects encrypted traffic, Windows has to trust the certificate it uses.");

    /// <summary>A sign-in would have gone to an address that is not the service's own.</summary>
    public static readonly TextEntry HttpRefusedOrigin = new("http.refused.origin", "{api}: refusing to send a sign-in to {scheme}://{host}.");

    /// <summary>A sign-in would have gone to an address that cannot be read.</summary>
    public static readonly TextEntry HttpRefusedUnreadable = new("http.refused.unreadable", "{api}: refusing to send a sign-in to an address that cannot be read.");

    /// <summary>An answer that is not JSON.</summary>
    public static readonly TextEntry HttpNotJson = new("http.not.json", "{api}: {method} {path} did not answer with JSON.");

    /// <summary>An answer that is JSON, but not an object.</summary>
    public static readonly TextEntry HttpNotObject = new("http.not.object", "{api}: {method} {path} did not answer with a JSON object.");

    /// <summary>A change was taken, but what came back could not be read.</summary>
    public static readonly TextEntry HttpAcceptedUnread = new("http.accepted.unread", "{api}: {method} {path} was accepted, but its answer could not be read.");

    /// <summary>What to do about a change whose answer could not be read.</summary>
    public static readonly TextEntry HttpAcceptedUnreadHint = new("http.accepted.unread.hint", "It was carried out: look at what changed before you try it again.");

    /// <summary>A page of a list had no list in it.</summary>
    public static readonly TextEntry HttpNoValue = new("http.no.value", "{api}: {path} gave a page with no list of values.");

    /// <summary>A list's next page was one already read.</summary>
    public static readonly TextEntry HttpLinkRepeated = new("http.link.repeated", "{api}: {path} gave the same next page twice, so reading it stopped.");

    /// <summary>A list went on too long.</summary>
    public static readonly TextEntry HttpTooManyPages = new("http.too.many.pages", "{api}: {path} went on past {pages} pages, so reading it stopped.");

    /// <summary>Hint: the service wants a fresh or stronger sign-in.</summary>
    public static readonly TextEntry HintClaims = new("http.hint.claims", "The service ended the sign-in, or wants one that meets a Conditional Access policy. Sign in again.");

    /// <summary>Hint: the service is switched off in the tenant.</summary>
    public static readonly TextEntry HintSuspended = new("http.hint.suspended", "The service is suspended in this tenant, usually because its licence or trial has ended.");

    /// <summary>Hint: a firewall keeps this machine out.</summary>
    public static readonly TextEntry HintFirewall = new("http.hint.firewall", "The resource's firewall does not let this machine's address in.");

    /// <summary>Hint: signed in, but without the permission the call needs.</summary>
    public static readonly TextEntry HintPermission = new("http.hint.permission", "The sign-in was accepted, but it does not carry the permission this needs.");

    /// <summary>Hint: the service would not take the sign-in.</summary>
    public static readonly TextEntry HintToken = new("http.hint.token", "The service would not take the sign-in. Check that it is for the right tenant, and sign in again.");

    /// <summary>Hint: the signed-in account lacks a role.</summary>
    public static readonly TextEntry HintRole = new("http.hint.role", "The signed-in account does not have a role or permission this needs. If it is eligible for one, activate it in PIM.");
}
