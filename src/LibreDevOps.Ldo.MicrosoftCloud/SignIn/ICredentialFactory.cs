using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Makes the credential a profile signs in with.</summary>
public interface ICredentialFactory
{
    /// <summary>Makes the credential.</summary>
    /// <param name="profile">The profile.</param>
    /// <returns>The credential. Nothing is signed in until a token is asked for.</returns>
    IProfileCredential Create(TenantProfile profile);
}
