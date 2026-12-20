namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>
/// The Azure CLI's own sign-in, run for the person when they ask for it: az login for one tenant,
/// which shows Microsoft's sign-in page in their browser. The app never sees what is typed there,
/// and takes nothing from az but how it ended.
/// </summary>
public interface ICliSignIn
{
    /// <summary>Runs az login for a tenant and waits until the person has signed in, or it has failed, or the limit has passed.</summary>
    /// <param name="tenantId">The tenant's id, a GUID.</param>
    /// <param name="scope">The one resource the sign-in is for, when a service asked for more than az's own sign-in gives (a second factor, say); null for az's own.</param>
    /// <param name="limit">The longest the person is given to finish.</param>
    /// <param name="cancellationToken">Stops it: the person gave up. az is ended.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="OperationCanceledException">It was stopped.</exception>
    Task<CliSignInResult> RunAsync(string tenantId, string? scope, TimeSpan limit, CancellationToken cancellationToken);
}
