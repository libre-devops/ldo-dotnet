using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.SignIn;

/// <summary>Makes the real credentials, over Azure.Identity.</summary>
/// <param name="records">Where browser profiles' sign-in records are kept.</param>
/// <param name="options">The time limits.</param>
/// <param name="clock">Tells the time.</param>
/// <param name="cli">Runs the Azure CLI's own sign-in when the person asks; null where the app cannot, and then says how to do it by hand.</param>
public sealed class AzureIdentityCredentials(SignInRecords records, SignInOptions options, TimeProvider clock, ICliSignIn? cli = null) : ICredentialFactory
{
    /// <inheritdoc />
    /// <exception cref="ConfigException">A browser profile names no app.</exception>
    public IProfileCredential Create(TenantProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return profile.Auth switch
        {
            SignInMethod.AzureCli => new AzureCliProfileCredential(profile, options, cli),
            SignInMethod.Interactive when string.IsNullOrWhiteSpace(profile.ClientId) =>
                throw new ConfigException(CloudTexts.SignInNoClient.With(new TextValue("name", profile.Name)), CloudTexts.SignInNoClientHint.With()),
            SignInMethod.Interactive => new InteractiveProfileCredential(profile, records, options, clock),
            _ => throw new ArgumentOutOfRangeException(nameof(profile), profile.Auth, "Not a way to sign in."),
        };
    }
}
