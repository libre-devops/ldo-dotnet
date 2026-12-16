using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;

namespace LibreDevOps.Ldo.Atlassian.SignIn;

/// <summary>
/// An Atlassian profile's sign-in: whether an API token is kept for it, and whether the site takes
/// it. A token the site refuses is forgotten, so it is never sent again; one that could not be
/// checked, because the site could not be reached, is kept. A secret store that cannot be used
/// leaves the sign-in failed, saying why; it never throws.
/// </summary>
/// <param name="profile">The profile.</param>
/// <param name="secrets">Where its token is kept.</param>
/// <param name="jira">The client that asks the site who the token reads as.</param>
public sealed class AtlassianSignIn(AtlassianProfile profile, ISecretStore secrets, JiraClient jira)
{
    private AtlassianStatus status = AtlassianStatus.NotChecked;

    /// <summary>Raised when the status changes, on whichever thread changed it.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>Where the sign-in stands.</summary>
    public AtlassianStatus Status => Volatile.Read(ref status);

    /// <summary>Whether a token is kept for the profile, as far as the secret store can say. It says nothing of whether the site takes it.</summary>
    public bool HasToken
    {
        get
        {
            try
            {
                return secrets.Read(profile.SecretName) is { Length: > 0 };
            }
            catch (LdoException)
            {
                return false;
            }
        }
    }

    /// <summary>Asks the site who the kept token reads as.</summary>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>Where the sign-in stands.</returns>
    public async Task<AtlassianStatus> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (secrets.Read(profile.SecretName) is not { Length: > 0 })
            {
                return Set(new AtlassianStatus(AtlassianState.NoToken, null, null));
            }

            _ = Set(new AtlassianStatus(AtlassianState.Checking, null, null) { TokenKept = true });
            JiraPerson who = await jira.MyselfAsync(cancellationToken).ConfigureAwait(false);
            return Set(new AtlassianStatus(AtlassianState.SignedIn, who, null) { TokenKept = true });
        }
        catch (ApiException refused) when (refused.Status == 401)
        {
            return Forgotten(new AtlassianStatus(AtlassianState.Refused, null, Problem.From(refused)));
        }
        catch (OperationCanceledException)
        {
            return Set(AtlassianStatus.NotChecked with { TokenKept = Status.TokenKept });
        }
        catch (LdoException error)
        {
            // A site that could not be asked leaves the token kept; a store that could not be read does not say.
            return Set(new AtlassianStatus(AtlassianState.Failed, null, Problem.From(error)) { TokenKept = Status.TokenKept });
        }
    }

    /// <summary>Keeps a token for the profile, in place of any kept before, and checks it.</summary>
    /// <param name="token">The API token, as the person pasted it.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>Where the sign-in stands.</returns>
    /// <exception cref="ArgumentException">The token is empty.</exception>
    public Task<AtlassianStatus> UseTokenAsync(string token, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        try
        {
            secrets.Write(profile.SecretName, profile.Email, token.Trim());
        }
        catch (LdoException error)
        {
            return Task.FromResult(Set(new AtlassianStatus(AtlassianState.Failed, null, Problem.From(error))));
        }

        return CheckAsync(cancellationToken);
    }

    /// <summary>Forgets the profile's token.</summary>
    public void Forget() => _ = Forgotten(new AtlassianStatus(AtlassianState.NoToken, null, null));

    // The token is forgotten before the new status is set, so a token the store would not let go
    // of is never said to be gone.
    private AtlassianStatus Forgotten(AtlassianStatus next)
    {
        try
        {
            secrets.Delete(profile.SecretName);
        }
        catch (LdoException error)
        {
            // The store would not let go of it, so it is still there.
            return Set(new AtlassianStatus(AtlassianState.Failed, null, Problem.From(error)) { TokenKept = true });
        }

        return Set(next);
    }

    private AtlassianStatus Set(AtlassianStatus next)
    {
        Volatile.Write(ref status, next);
        StatusChanged?.Invoke(this, EventArgs.Empty);
        return next;
    }
}
