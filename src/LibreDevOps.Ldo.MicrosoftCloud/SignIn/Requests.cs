using Azure.Core;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Makes the one kind of token request the app sends.</summary>
internal static class Requests
{
    // The app does not answer claims challenges yet, so it does not tell Entra ID that it can.
    public static TokenRequestContext For(string scope, TenantProfile profile) =>
        new(scopes: [scope], tenantId: profile.TenantId, isCaeEnabled: false);
}
