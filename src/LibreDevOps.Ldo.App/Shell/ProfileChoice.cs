using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Shell;

/// <summary>One profile in the profile picker.</summary>
/// <param name="Name">The profile's name.</param>
/// <param name="MethodText">How it signs in.</param>
/// <param name="TargetText">What it points at, as the CLI writes it: the subscription when pinned to one, else the tenant, and the cloud when not the public one.</param>
/// <param name="Description">What the settings file says it is for, or nothing.</param>
/// <param name="IsCurrent">Whether the app is open on it.</param>
public sealed record ProfileChoice(string Name, string MethodText, string TargetText, string Description, bool IsCurrent)
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Name;

    /// <summary>Whether it has a description to show.</summary>
    public bool HasDescription => Description.Length > 0;

    /// <summary>Makes the choice for a profile.</summary>
    /// <param name="profile">The profile.</param>
    /// <param name="isCurrent">Whether the app is open on it.</param>
    /// <returns>The choice.</returns>
    public static ProfileChoice Of(TenantProfile profile, bool isCurrent)
    {
        ArgumentNullException.ThrowIfNull(profile);
        string method = profile.Auth == SignInMethod.AzureCli ? AppTexts.ProfilesMethodCli.Format() : AppTexts.ProfilesMethodInteractive.Format();
        string target = profile.SubscriptionId is { } subscription
            ? AppTexts.ProfilesSubscription.Format(new TextValue("id", subscription))
            : AppTexts.ProfilesTenant.Format(new TextValue("id", profile.TenantId));
        if (profile.Cloud != Cloud.Public)
        {
            target = AppTexts.ProfilesInCloud.Format(new TextValue("target", target), new TextValue("cloud", profile.Cloud.Name));
        }

        return new ProfileChoice(profile.Name, method, target, profile.Description ?? string.Empty, isCurrent);
    }
}
