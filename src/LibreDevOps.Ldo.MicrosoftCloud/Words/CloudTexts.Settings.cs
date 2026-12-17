using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: the settings file's Microsoft profiles.</summary>
public static partial class CloudTexts
{
    /// <summary>A profile's name the app does not take.</summary>
    public static readonly TextEntry SettingsBadName = new("settings.microsoft.bad.name", "A Microsoft profile is named {name}, which the app does not take.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsBadNameHint = new("settings.microsoft.bad.name.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A sign-in method only the CLI has.</summary>
    public static readonly TextEntry SettingsAuthNotHere = new("settings.microsoft.auth.not.here", "Profile {profile} signs in with {auth}, which the app does not do.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsAuthNotHereHint = new("settings.microsoft.auth.not.here.hint", "The app signs in through the Azure CLI (azure-cli) or a browser (interactive). The CLI can still use the profile.");

    /// <summary>A browser sign-in without the app registration to go through.</summary>
    public static readonly TextEntry SettingsClientNeeded = new("settings.microsoft.client.needed", "Profile {profile} signs in through a browser, so it needs a client_id.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsClientNeededHint = new("settings.microsoft.client.needed.hint", "Give it the app registration to sign in through, or sign in with the Azure CLI (azure-cli).");

    /// <summary>A profile's workspace that is none of a workspace's names.</summary>
    public static readonly TextEntry SettingsBadWorkspace = new("settings.microsoft.bad.workspace", "The profile {profile} has {key} {value}, which is not a Log Analytics workspace's Workspace ID, resource id or name.");

    /// <summary>A vault in a profile that is not one.</summary>
    public static readonly TextEntry SettingsBadVault = new("settings.microsoft.bad.vault", "The profile {profile} has {value} in its vaults, which is not a Key Vault's name or address in its cloud.");

    /// <summary>A default that is not a profile.</summary>
    public static readonly TextEntry SettingsNoDefault = new("settings.microsoft.no.default", "microsoft.default_profile names {name}, which is not a profile in the file.");
}
