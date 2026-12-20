using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using AccessToken = LibreDevOps.Ldo.Core.Http.AccessToken;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// Gets tokens from the Azure CLI's own sign-in. The app runs az login only when the person asks to
/// sign in, and only where it was given the means to (<see cref="ICliSignIn" />).
/// </summary>
internal sealed class AzureCliProfileCredential(TenantProfile profile, SignInOptions options, ICliSignIn? login = null) : IProfileCredential
{
    private readonly AzureCliCredential cli = new(new AzureCliCredentialOptions { TenantId = profile.TenantId, ProcessTimeout = options.CliProcessLimit });

    public async Task<AccessToken> GetTokenAsync(string scope, CancellationToken cancellationToken)
    {
        try
        {
            Azure.Core.AccessToken token = await cli.GetTokenAsync(Requests.For(scope, profile), cancellationToken).ConfigureAwait(false);
            return new AccessToken(token.Token, token.ExpiresOn);
        }
        catch (Exception error) when (error is AuthenticationFailedException or CredentialUnavailableException
            || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw CredentialErrors.FromCli(error, profile, scope, options.CliProcessLimit, canSignInHere: login is not null);
        }
    }

    public async Task SignInAsync(string scope, CancellationToken cancellationToken)
    {
        if (login is null)
        {
            throw new ConfigException(CloudTexts.SignInCliNotHere.With(new TextValue("name", profile.Name), new TextValue("tenant", profile.TenantId)));
        }

        // az's own sign-in is for Resource Manager. Any other scope is one a service said needs the
        // person again (a second factor for Graph, say), and az takes it by name.
        string? resource = string.Equals(scope, profile.Cloud.ResourceManagerScope, StringComparison.Ordinal) ? null : scope;
        CliSignInResult result = await login.RunAsync(profile.TenantId, resource, options.InteractiveLimit, cancellationToken).ConfigureAwait(false);
        if (result.End != CliSignInEnd.SignedIn)
        {
            throw CredentialErrors.FromCliSignIn(result, profile, options.InteractiveLimit);
        }
    }

    // The Azure CLI's sign-in is the person's, shared with their own az: the app leaves it be.
    public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
