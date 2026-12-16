using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Gets tokens for one profile. No Azure type crosses it, so a test or the demo can stand in.</summary>
public interface IProfileCredential
{
    /// <summary>Gets a token without a person: it never opens a browser.</summary>
    /// <param name="scope">The scope, such as https://graph.microsoft.com/.default.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The token.</returns>
    /// <exception cref="Core.Errors.SignInNeededException">A person has to sign in first.</exception>
    Task<BearerToken> GetTokenAsync(string scope, CancellationToken cancellationToken);

    /// <summary>Has the person sign in, in a browser, for a scope. Only when they asked to.</summary>
    /// <param name="scope">The scope that needed it.</param>
    /// <param name="cancellationToken">Stops the wait: the person gave up.</param>
    /// <returns>A task that ends when they have signed in.</returns>
    /// <exception cref="Core.Errors.ConfigException">The profile signs in some other way.</exception>
    Task SignInAsync(string scope, CancellationToken cancellationToken);

    /// <summary>Forgets the profile's sign-in, as far as the app can.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>A task that ends when it is forgotten.</returns>
    Task SignOutAsync(CancellationToken cancellationToken);
}
