using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>A token cannot be had without the person: they must sign in, or sign in again.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
public sealed class SignInNeededException(Phrase what, Phrase? hint = null) : AuthException(what, hint)
{
    /// <summary>The tenant the sign-in is for.</summary>
    public required string TenantId { get; init; }

    /// <summary>The scope that was asked for: Entra gives tokens for one resource at a time, so this says which one needs the person.</summary>
    public required string Scope { get; init; }

    /// <summary>Entra's own error code, when it gave one.</summary>
    public string? EntraCode { get; init; }

    /// <summary>Whether the app can run the sign-in itself. If not, it is done outside the app.</summary>
    public bool CanSignInHere { get; init; }
}
