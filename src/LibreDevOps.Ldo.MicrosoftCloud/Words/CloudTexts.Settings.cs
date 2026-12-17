using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: the settings file's Microsoft profiles.</summary>
public static partial class CloudTexts
{
    /// <summary>A profile's name the app does not take.</summary>
    public static readonly TextEntry SettingsBadName = new("settings.microsoft.bad.name", "Invalid Microsoft profile name: {name}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsBadNameHint = new("settings.microsoft.bad.name.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A sign-in method only the CLI has.</summary>
    public static readonly TextEntry SettingsAuthNotHere = new("settings.microsoft.auth.not.here", "Profile {profile} uses {auth} sign-in, which the app doesn't support.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsAuthNotHereHint = new("settings.microsoft.auth.not.here.hint", "The app supports Azure CLI (azure-cli) and browser (interactive) sign-in. The CLI can still use this profile.");

    /// <summary>A browser sign-in without the app registration to go through.</summary>
    public static readonly TextEntry SettingsClientNeeded = new("settings.microsoft.client.needed", "Profile {profile} uses browser sign-in, so client_id is required.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsClientNeededHint = new("settings.microsoft.client.needed.hint", "Set client_id to an app registration's client ID, or use Azure CLI sign-in (azure-cli).");

    /// <summary>A profile's workspace that is none of a workspace's names.</summary>
    public static readonly TextEntry SettingsBadWorkspace = new("settings.microsoft.bad.workspace", "Profile {profile}: {key} is set to {value}, which isn't a Log Analytics Workspace ID, resource ID or workspace name.");

    /// <summary>A vault in a profile that is not one.</summary>
    public static readonly TextEntry SettingsBadVault = new("settings.microsoft.bad.vault", "Profile {profile}: {value} in vaults isn't a Key Vault name or URI in the profile's cloud.");

    /// <summary>A default that is not a profile.</summary>
    public static readonly TextEntry SettingsNoDefault = new("settings.microsoft.no.default", "microsoft.default_profile is set to {name}, but no profile with that name exists.");
}
