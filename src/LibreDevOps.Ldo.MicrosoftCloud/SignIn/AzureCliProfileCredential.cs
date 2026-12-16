using Azure.Identity;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using AccessToken = LibreDevOps.Ldo.Core.Http.AccessToken;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Gets tokens from the Azure CLI's own sign-in. The app never runs az login: the person does.</summary>
internal sealed class AzureCliProfileCredential(TenantProfile profile, SignInOptions options) : IProfileCredential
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
            throw CredentialErrors.FromCli(error, profile, scope, options.CliProcessLimit);
        }
    }

    public Task SignInAsync(string scope, CancellationToken cancellationToken) =>
        Task.FromException(new ConfigException(CloudTexts.SignInCliNotHere.With(new TextValue("name", profile.Name), new TextValue("tenant", profile.TenantId))));

    // The Azure CLI's sign-in is the person's, shared with their own az: the app leaves it be.
    public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
