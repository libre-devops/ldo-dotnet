using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>
/// A query that had no answer in the time a query is given, in Defender XDR or in a workspace:
/// the same failure in both, with the same thing to do about it.
/// </summary>
internal static class HuntTimeouts
{
    /// <summary>Whether an error is a query that ran out of time and was not sent again.</summary>
    /// <param name="error">The error.</param>
    /// <returns>True if it is.</returns>
    public static bool IsOne(ApiException error) => string.Equals(error.Code, CoreTexts.HttpTimedOut.Id, StringComparison.Ordinal);

    /// <summary>Gives the error again with what to do: a narrower query, run again.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The error, with its hint.</returns>
    public static ApiException WithHint(ApiException error) => new(error.What, CloudTexts.HuntingHintTimedOut.With(), error) { Api = error.Api };
}
