using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>Signing in, or getting a token, did not work.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
/// <param name="inner">The error underneath, if there was one.</param>
public class AuthException(Phrase what, Phrase? hint = null, Exception? inner = null) : LdoException(what, hint, inner);
