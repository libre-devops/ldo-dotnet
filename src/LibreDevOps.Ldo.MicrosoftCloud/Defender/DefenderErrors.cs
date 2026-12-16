using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

// What Defender for Endpoint's refusals mean, for each of its readers.
internal static class DefenderErrors
{
    // A demand for a stronger sign-in, or a suspended service, says more than the permission.
    public static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403 && error.Challenge is null && error.Hint?.Code is not "http.hint.suspended";

    // The same refusal, with a hint saying what this read needs.
    public static ApiException Explained(ApiException error, Phrase hint) =>
        new(error.What, hint, error)
        {
            Api = error.Api,
            Status = error.Status,
            ServiceCode = error.ServiceCode,
            RequestId = error.RequestId,
        };
}
