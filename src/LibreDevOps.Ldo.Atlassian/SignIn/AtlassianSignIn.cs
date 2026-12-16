using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;

namespace LibreDevOps.Ldo.Atlassian.SignIn;

/// <summary>
/// An Atlassian profile's sign-in: whether an API token is kept for it, and whether the site takes
/// it. A token the site refuses is forgotten, so it is never sent again; one that could not be
/// checked, because the site could not be reached, is kept.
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

    /// <summary>Whether a token is kept for the profile. It says nothing of whether the site takes it.</summary>
    public bool HasToken => secrets.Read(profile.SecretName) is { Length: > 0 };

    /// <summary>Asks the site who the kept token reads as.</summary>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>Where the sign-in stands.</returns>
    public async Task<AtlassianStatus> CheckAsync(CancellationToken cancellationToken)
    {
        if (!HasToken)
        {
            return Set(new AtlassianStatus(AtlassianState.NoToken, null, null));
        }

        _ = Set(new AtlassianStatus(AtlassianState.Checking, null, null));
        try
        {
            JiraPerson who = await jira.MyselfAsync(cancellationToken).ConfigureAwait(false);
            return Set(new AtlassianStatus(AtlassianState.SignedIn, who, null));
        }
        catch (ApiException refused) when (refused.Status == 401)
        {
            secrets.Delete(profile.SecretName);
            return Set(new AtlassianStatus(AtlassianState.Refused, null, Problem.From(refused)));
        }
        catch (OperationCanceledException)
        {
            return Set(AtlassianStatus.NotChecked);
        }
        catch (LdoException error)
        {
            return Set(new AtlassianStatus(AtlassianState.Failed, null, Problem.From(error)));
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
        secrets.Write(profile.SecretName, profile.Email, token.Trim());
        return CheckAsync(cancellationToken);
    }

    /// <summary>Forgets the profile's token.</summary>
    public void Forget()
    {
        secrets.Delete(profile.SecretName);
        _ = Set(new AtlassianStatus(AtlassianState.NoToken, null, null));
    }

    private AtlassianStatus Set(AtlassianStatus next)
    {
        Volatile.Write(ref status, next);
        StatusChanged?.Invoke(this, EventArgs.Empty);
        return next;
    }
}
