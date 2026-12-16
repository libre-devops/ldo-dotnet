using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Says who a request is for: the object id in the token sent to that area's API. Behind an interface, as it rests on reading a token.</summary>
internal interface IPrincipals
{
    /// <summary>Gives the signed-in person's object id, in lower case.</summary>
    /// <exception cref="ConfigException">The sign-in is an app's, or names nobody.</exception>
    Task<string> ForAsync(PimArea area, CancellationToken cancellationToken);
}

/// <summary>Reads the principal from the token each area's API is sent: Resource Manager's for Azure roles, Graph's for the rest.</summary>
internal sealed class TokenPrincipals(ITokenSource resourceManager, ITokenSource graph) : IPrincipals
{
    public async Task<string> ForAsync(PimArea area, CancellationToken cancellationToken)
    {
        AccessToken token = await (area == PimArea.Azure ? resourceManager : graph).GetAsync(cancellationToken).ConfigureAwait(false);
        if (IsApp(token))
        {
            throw new ConfigException(CloudTexts.PimPrincipalApp.With(), CloudTexts.PimPrincipalHint.With());
        }

        string objectId = token.Claim("oid") ?? string.Empty;
        return Guids.IsGuid(objectId)
            ? Guids.Require(objectId, "an object id")
            : throw new ConfigException(CloudTexts.PimPrincipalNone.With(), CloudTexts.PimPrincipalHint.With());
    }

    // The idtyp claim when there is one; else a token with no delegated scopes but app roles is an app's.
    private static bool IsApp(AccessToken token)
    {
        string? kind = token.Claim("idtyp");
        return kind is { Length: > 0 }
            ? string.Equals(kind, "app", StringComparison.OrdinalIgnoreCase)
            : string.IsNullOrWhiteSpace(token.Claim("scp")) && token.HasClaim("roles");
    }
}
