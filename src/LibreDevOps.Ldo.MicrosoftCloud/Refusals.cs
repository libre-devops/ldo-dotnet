using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud;

// What a refusal means, for each reader: the permission its read needs.
internal static class Refusals
{
    // A demand for a stronger sign-in, or a suspended service, says more than the permission.
    public static bool NeedsScopeHint(ApiException error) =>
        error.Status is 401 or 403 && error.Challenge is null && error.Hint?.Code is not "http.hint.suspended";

    // The hint that fits how the profile signs in: the Azure CLI's token, which a browser sign-in
    // is the way past, or the profile's own app registration, which is given the permission.
    public static TextEntry ScopeHint(SignInMethod signIn, TextEntry azureCli, TextEntry app) =>
        signIn == SignInMethod.AzureCli ? azureCli : app;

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
