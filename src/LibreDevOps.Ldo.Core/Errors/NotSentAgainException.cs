using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Errors;

/// <summary>
/// A request that changes something was sent once and got no answer. It may have been carried out, so
/// it is not sent again: sending twice could do the thing twice.
/// </summary>
/// <param name="what">What went wrong.</param>
/// <param name="hint">What to do about it.</param>
/// <param name="inner">The error underneath, if there was one.</param>
public sealed class NotSentAgainException(Phrase what, Phrase? hint = null, Exception? inner = null) : ApiException(what, hint, inner);
