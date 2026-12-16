using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>A request that changes something was accepted, but the answer could not be read.</summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
/// <param name="inner">The error underneath, if there was one.</param>
public sealed class AcceptedUnreadException(Phrase what, Phrase? hint = null, Exception? inner = null) : ApiException(what, hint, inner);
