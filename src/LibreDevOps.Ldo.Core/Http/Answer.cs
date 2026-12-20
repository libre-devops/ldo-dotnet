using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>What one attempt came back with: the answer, or why there was none.</summary>
/// <param name="Result">What the rules for sending again look at.</param>
/// <param name="Status">The HTTP status, or 0 when there was no answer.</param>
/// <param name="Reason">The status's reason phrase.</param>
/// <param name="Body">The answer's bytes.</param>
/// <param name="RequestId">The service's id for the request, from its headers.</param>
/// <param name="Challenge">The service's demand for a stronger sign-in, if it made one.</param>
/// <param name="Why">Why there was no answer, or null when there was one.</param>
internal sealed record Answer(AttemptResult Result, int Status, string? Reason, byte[] Body, string? RequestId, ClaimsChallenge? Challenge, Phrase? Why)
{
    /// <summary>Where a redirect pointed, read against the request's address; null for any other answer.</summary>
    public Uri? Location { get; init; }

    /// <summary>Makes the record of an attempt that got no answer.</summary>
    public static Answer None(AttemptResult result, Phrase why) => new(result, 0, null, [], null, null, why);
}
