using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.MicrosoftCloud;

/// <summary>
/// One profile's sign-in and services, for as long as the app uses the profile. Its clients share
/// one token cache. Making it signs nothing in: the credential is made when a token is first needed.
/// </summary>
public sealed class ProfileSession : IDisposable
{
    private readonly TokenCache tokens;

    internal ProfileSession(TenantProfile profile, EngineParts parts)
    {
        Profile = profile;
        Lazy<IProfileCredential> credential = new(() => parts.Credentials.Create(profile));
        tokens = new TokenCache(credential, parts.Clock, parts.SignInLimits);
        SignIn = new ProfileSignIn(profile, tokens, credential);
        Graph = new ApiClient(GraphApi.Options(profile.Cloud.Graph, parts.UserAgent) with { Limits = parts.Http }, parts.Transport, tokens.For(profile.Cloud.GraphScope), parts.Clock);
        Hunts = new GraphHuntRunner(Graph, parts.Clock);
    }

    /// <summary>The profile.</summary>
    public TenantProfile Profile { get; }

    /// <summary>Its sign-in.</summary>
    public ProfileSignIn SignIn { get; }

    /// <summary>Its Microsoft Graph client.</summary>
    public ApiClient Graph { get; }

    /// <summary>Runs hunting queries in its tenant.</summary>
    public IHuntRunner Hunts { get; }

    /// <summary>Forgets its tokens.</summary>
    public void Dispose()
    {
        tokens.Clear();
        tokens.Dispose();
    }
}
