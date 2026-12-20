using System.Diagnostics;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>
/// Decides what happens after one attempt at a request. It is a pure function: it reads no clock and
/// draws no number, so every row of the rules can be tested as a table.
/// </summary>
/// <remarks>
/// <para>A read may be sent up to <see cref="HttpLimits.MaxSends"/> times: after 408, 429, 500, 502,
/// 503 or 504, and after no answer at all. An attempt that ran out of time is the one exception a
/// client may make (<see cref="HttpLimits.SendAgainAfterTimeout"/>): a long question is not asked twice.</para>
/// <para>A write is sent again only when the service said it did not take it: after a 429, and once
/// after a 401. After anything else it is not sent again, because sending twice could do the thing
/// twice.</para>
/// <para>The first 401 is answered, in both cases, by dropping the token and sending once more with a
/// new one: no wait, and it does not count as a send. A demand for a stronger sign-in is never
/// answered, and a certificate that is not trusted fails at once.</para>
/// </remarks>
internal static class RetryRules
{
    /// <summary>Decides the next step.</summary>
    /// <param name="mode">Whether the request is a read or a write.</param>
    /// <param name="sendsSoFar">How many sends have been counted, this one included.</param>
    /// <param name="tokenAlreadyRenewed">Whether a 401 has already been answered with a new token.</param>
    /// <param name="result">What the attempt came back with.</param>
    /// <param name="limits">The limits in force.</param>
    /// <param name="jitter">A small random extra for a backoff wait, drawn by the caller. Not added to a wait the service asked for.</param>
    /// <returns>The next step, and the wait before it.</returns>
    public static RetryDecision Decide(Resend mode, int sendsSoFar, bool tokenAlreadyRenewed, AttemptResult result, HttpLimits limits, TimeSpan jitter)
    {
        bool maySendAgain = sendsSoFar < limits.MaxSends;
        return result.Kind switch
        {
            AttemptKind.Answered => AfterAnswer(mode, sendsSoFar, maySendAgain, tokenAlreadyRenewed, result, limits, jitter),
            AttemptKind.NoAnswer => mode == Resend.WhenSafe && maySendAgain
                ? Backoff(sendsSoFar, limits, jitter)
                : RetryDecision.Fail,
            AttemptKind.TimedOut => mode == Resend.WhenSafe && maySendAgain && limits.SendAgainAfterTimeout
                ? Backoff(sendsSoFar, limits, jitter)
                : RetryDecision.Fail,
            AttemptKind.CertificateFailure => RetryDecision.Fail,
            _ => throw new UnreachableException(),
        };
    }

    private static RetryDecision AfterAnswer(Resend mode, int sendsSoFar, bool maySendAgain, bool tokenAlreadyRenewed, AttemptResult result, HttpLimits limits, TimeSpan jitter)
    {
        if (result.Status is >= 200 and < 300)
        {
            return RetryDecision.Done;
        }

        if (result.HasClaimsChallenge)
        {
            return RetryDecision.Fail;
        }

        if (result.Status == 401)
        {
            return tokenAlreadyRenewed ? RetryDecision.Fail : RetryDecision.NewToken;
        }

        bool refusedForNow = result.Status == 429;
        bool mayPass = mode == Resend.WhenSafe && result.Status is 408 or 500 or 502 or 503 or 504;
        if (!maySendAgain || !(refusedForNow || mayPass))
        {
            return RetryDecision.Fail;
        }

        if (result.RetryAfter is TimeSpan asked)
        {
            return RetryDecision.WaitFor(Capped(asked, limits.MaxRetryAfter));
        }

        return Backoff(sendsSoFar, limits, jitter);
    }

    private static RetryDecision Backoff(int sendsSoFar, HttpLimits limits, TimeSpan jitter)
    {
        double doubled = limits.Backoff.TotalSeconds * Math.Pow(2, sendsSoFar - 1);
        double seconds = Math.Min(limits.MaxBackoff.TotalSeconds, doubled);
        return RetryDecision.WaitFor(TimeSpan.FromSeconds(seconds) + jitter);
    }

    private static TimeSpan Capped(TimeSpan asked, TimeSpan longest)
    {
        if (asked < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        return asked > longest ? longest : asked;
    }
}
