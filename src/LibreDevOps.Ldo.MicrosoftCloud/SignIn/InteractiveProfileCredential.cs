using Azure.Identity;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using AccessToken = LibreDevOps.Ldo.Core.Http.AccessToken;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// Gets tokens through an app registered in the tenant, signing in in the system browser. It never
/// opens the browser by itself: a token that needs the person is a sign-in needed, and the person
/// starts the sign-in.
/// </summary>
internal sealed class InteractiveProfileCredential(TenantProfile profile, SignInRecords records, SignInOptions options, TimeProvider clock) : IProfileCredential
{
    /// <summary>The name of the encrypted token cache Azure.Identity keeps for the app.</summary>
    public const string CacheName = "ldo-dotnet";

    private readonly Lock gate = new();
    private Task<InteractiveBrowserCredential>? credential;

    public async Task<AccessToken> GetTokenAsync(string scope, CancellationToken cancellationToken)
    {
        InteractiveBrowserCredential browser = await CredentialAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Azure.Core.AccessToken token = await browser.GetTokenAsync(Requests.For(scope, profile), cancellationToken).ConfigureAwait(false);
            return new AccessToken(token.Token, token.ExpiresOn);
        }
        catch (Exception error) when (error is AuthenticationFailedException or CredentialUnavailableException)
        {
            throw CredentialErrors.FromInteractive(error, profile, scope, options.InteractiveLimit);
        }
    }

    public async Task SignInAsync(string scope, CancellationToken cancellationToken)
    {
        InteractiveBrowserCredential browser = await CredentialAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        using CancellationTokenSource limit = new(options.InteractiveLimit, clock);
        using CancellationTokenSource both = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        try
        {
            AuthenticationRecord record = await browser.AuthenticateAsync(Requests.For(scope, profile), both.Token).ConfigureAwait(false);
            await records.SaveAsync(profile.Name, record, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (error is AuthenticationFailedException or CredentialUnavailableException
            || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw CredentialErrors.FromInteractive(error, profile, scope, options.InteractiveLimit);
        }
    }

    // Azure.Identity cannot take an account out of its cache; forgetting the record means the next
    // start does not find it, and a new credential starts with none.
    public Task SignOutAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            records.Delete(profile.Name);
            credential = null;
        }

        return Task.CompletedTask;
    }

    // Made once, with the record kept from the last sign-in, so the first token needs no browser.
    private Task<InteractiveBrowserCredential> CredentialAsync()
    {
        lock (gate)
        {
            return credential ??= MakeAsync();
        }
    }

    private async Task<InteractiveBrowserCredential> MakeAsync() =>
        new(Options(await records.LoadAsync(profile.Name, CancellationToken.None).ConfigureAwait(false)));

    /// <summary>The options the credential is made with.</summary>
    internal InteractiveBrowserCredentialOptions Options(AuthenticationRecord? record)
    {
        InteractiveBrowserCredentialOptions made = new()
        {
            ClientId = profile.ClientId,
            TenantId = profile.TenantId,
            AuthorityHost = new Uri(profile.Cloud.Login.AbsoluteUri.TrimEnd('/') + "/"),
            RedirectUri = new Uri("http://localhost"),
            AuthenticationRecord = record,

            // A browser opens only when the person asks to sign in.
            DisableAutomaticAuthentication = true,
            BrowserCustomization = new BrowserCustomizationOptions { SuccessMessage = "<h1>Signed in</h1><p>You can close this tab and go back to the app.</p>" },
        };
        if (profile.KeepSignIn)
        {
            // Encrypted for the Windows user by Azure.Identity: without it, every start opens the browser.
            made.TokenCachePersistenceOptions = new TokenCachePersistenceOptions { Name = CacheName };
        }

        return made;
    }
}
