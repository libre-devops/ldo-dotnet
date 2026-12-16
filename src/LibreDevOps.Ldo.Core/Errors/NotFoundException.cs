using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>The thing asked for is not there.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
public sealed class NotFoundException(Phrase what, Phrase? hint = null) : LdoException(what, hint, null);
