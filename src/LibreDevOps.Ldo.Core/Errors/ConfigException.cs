using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>A profile or a setting cannot do what was asked.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
public sealed class ConfigException(Phrase what, Phrase? hint = null) : LdoException(what, hint, null);
