using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>Something a person gave cannot be used.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
public sealed class InputException(Phrase what, Phrase? hint = null) : LdoException(what, hint, null);
