using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Who a profile is signed in as, read from a token it was given.</summary>
/// <param name="ObjectId">The person's object id in Entra ID.</param>
/// <param name="TenantId">The tenant the token is for.</param>
/// <param name="Name">The person's name, when the token carries it.</param>
public sealed record SignedInPrincipal(string ObjectId, string TenantId, string? Name)
{
    /// <summary>Reads who a token was issued to.</summary>
    /// <param name="token">The token.</param>
    /// <returns>Who, or null when the token does not say.</returns>
    public static SignedInPrincipal? From(BearerToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        string? objectId = token.Claim("oid");
        string? tenantId = token.Claim("tid");
        return objectId is null || tenantId is null ? null : new SignedInPrincipal(objectId, tenantId, token.Claim("name"));
    }
}
