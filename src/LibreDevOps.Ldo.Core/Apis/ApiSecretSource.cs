using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// Gives each request to an API what it is signed in with: nothing, the user and the password kept
/// for it as HTTP Basic, or the token kept for it as a bearer token. The store is read for each
/// request, so a password set or removed in Settings counts from the next one, and nothing is held
/// in between.
/// </summary>
/// <param name="api">The API.</param>
/// <param name="secrets">Where its password or token is kept.</param>
internal sealed class ApiSecretSource(HttpApi api, ISecretStore secrets) : ITokenSource
{
    /// <inheritdoc />
    /// <exception cref="AuthException">No password or token is kept for the API.</exception>
    public Task<AccessToken> GetAsync(CancellationToken cancellationToken)
    {
        if (api.Auth == ApiAuth.None)
        {
            return Task.FromResult(AccessToken.None);
        }

        if (secrets.Read(api.SecretName) is not { Length: > 0 } secret)
        {
            TextEntry none = api.Auth == ApiAuth.Basic ? CoreTexts.ApisNoPassword : CoreTexts.ApisNoToken;
            throw new AuthException(none.With(new TextValue("api", api.Name)), CoreTexts.ApisNoSecretHint.With());
        }

        return Task.FromResult(api.Auth == ApiAuth.Basic ? AccessToken.Basic(api.User!, secret) : new AccessToken(secret, DateTimeOffset.MaxValue));
    }

    /// <inheritdoc />
    /// <remarks>A password or a token kept by the person does not lapse by itself, so there is nothing to fetch again: a refusal is theirs to fix.</remarks>
    public void Drop(AccessToken used)
    {
    }

    /// <inheritdoc />
    /// <remarks>No: the store would give the same password or token again, so a refused one is sent once only.</remarks>
    public bool CanRenew => false;
}
