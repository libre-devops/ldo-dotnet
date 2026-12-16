using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.SignIn;

/// <summary>Gives each request the profile's email and the API token kept for it, as HTTP Basic.</summary>
/// <param name="profile">The profile.</param>
/// <param name="secrets">Where its token is kept.</param>
internal sealed class ApiTokenSource(AtlassianProfile profile, ISecretStore secrets) : ITokenSource
{
    /// <inheritdoc />
    /// <exception cref="AuthException">No token is kept for the profile.</exception>
    public Task<AccessToken> GetAsync(CancellationToken cancellationToken) => secrets.Read(profile.SecretName) is { Length: > 0 } token
        ? Task.FromResult(AccessToken.Basic(profile.Email, token))
        : throw new AuthException(AtlassianTexts.TokenNone.With(new TextValue("profile", profile.Name)), AtlassianTexts.TokenNoneHint.With());

    /// <inheritdoc />
    /// <remarks>An API token does not lapse by itself, so there is nothing to fetch again: a refusal is the person's to fix.</remarks>
    public void Drop(AccessToken used)
    {
    }
}
