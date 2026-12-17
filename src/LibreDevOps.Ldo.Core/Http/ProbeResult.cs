using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>How trying the way out to a service went: whether it was reached, which way, and what to try when not.</summary>
/// <param name="Target">What was tried.</param>
/// <param name="Via">The proxy it went through (host and port, never a password), or that it went direct.</param>
/// <param name="Reached">Whether the service gave an answer it gives.</param>
/// <param name="Status">The HTTP status that came back, or null when nothing did.</param>
/// <param name="Detail">What happened.</param>
/// <param name="Hint">What to try, or null when there is nothing to.</param>
/// <param name="Took">How long it took.</param>
public sealed record ProbeResult(ProbeTarget Target, string Via, bool Reached, int? Status, Phrase Detail, Phrase? Hint, TimeSpan Took);
