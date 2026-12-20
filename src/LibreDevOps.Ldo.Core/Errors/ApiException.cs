using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>A service refused a request, or gave no answer.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
/// <param name="inner">The error underneath, if there was one.</param>
public class ApiException(Phrase what, Phrase? hint = null, Exception? inner = null) : LdoException(what, hint, inner)
{
    /// <summary>The name of the API that was called, such as Microsoft Graph.</summary>
    public required string Api { get; init; }

    /// <summary>The HTTP status, or null when there was no answer.</summary>
    public int? Status { get; init; }

    /// <summary>The service's own error code, when it gave one.</summary>
    public string? ServiceCode { get; init; }

    /// <summary>The service's id for the request, for a support case.</summary>
    public string? RequestId { get; init; }

    /// <summary>The service's demand for a stronger sign-in, when the refusal carried one. Kept, never shown.</summary>
    public ClaimsChallenge? Challenge { get; init; }

    /// <summary>Where a redirect (a 3xx answer) pointed, as the service said it, read against the request's address; null for any other answer. A redirect is never followed.</summary>
    public Uri? Location { get; init; }
}
