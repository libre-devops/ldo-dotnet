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
}
