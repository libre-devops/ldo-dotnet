using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud;

/// <summary>One session for each profile the app has used, made when first asked for.</summary>
/// <param name="parts">What every session is made with.</param>
public sealed class ProfileSessions(EngineParts parts) : IDisposable
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, ProfileSession> sessions = new(StringComparer.Ordinal);

    /// <summary>Gives a profile's session: the one kept, or a new one when the profile is new or changed.</summary>
    /// <param name="profile">The profile.</param>
    /// <returns>The session.</returns>
    public ProfileSession For(TenantProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (gate)
        {
            if (sessions.TryGetValue(profile.Name, out ProfileSession? kept))
            {
                if (kept.Profile == profile)
                {
                    return kept;
                }

                // A changed profile (another tenant, cloud or app) must not reuse the old one's tokens.
                kept.Dispose();
            }

            ProfileSession made = new(profile, parts);
            sessions[profile.Name] = made;
            return made;
        }
    }

    /// <summary>Forgets a profile's session and its tokens.</summary>
    /// <param name="profileName">The profile's name.</param>
    public void Forget(string profileName)
    {
        lock (gate)
        {
            if (sessions.Remove(profileName, out ProfileSession? gone))
            {
                gone.Dispose();
            }
        }
    }

    /// <summary>Forgets every session.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            foreach (ProfileSession session in sessions.Values)
            {
                session.Dispose();
            }

            sessions.Clear();
        }
    }
}
