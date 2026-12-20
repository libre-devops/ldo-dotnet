namespace LibreDevOps.Ldo.Core.Http;

/// <summary>What one attempt came back with: all that the retry decision needs.</summary>
/// <param name="Kind">How the attempt ended.</param>
/// <param name="Status">The HTTP status, when there was an answer.</param>
/// <param name="HasClaimsChallenge">Whether the answer demanded a stronger sign-in.</param>
/// <param name="RetryAfter">The wait the service asked for, when it asked.</param>
internal readonly record struct AttemptResult(AttemptKind Kind, int Status, bool HasClaimsChallenge, TimeSpan? RetryAfter)
{
    public static AttemptResult NoAnswer => new(AttemptKind.NoAnswer, 0, false, null);

    public static AttemptResult TimedOut => new(AttemptKind.TimedOut, 0, false, null);

    public static AttemptResult CertificateFailure => new(AttemptKind.CertificateFailure, 0, false, null);

    public static AttemptResult Answered(int status, bool hasClaimsChallenge = false, TimeSpan? retryAfter = null) =>
        new(AttemptKind.Answered, status, hasClaimsChallenge, retryAfter);
}
