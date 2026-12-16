using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: the settings file's profiles.</summary>
public static partial class CloudTexts
{
    /// <summary>The whole file, when it is not an object.</summary>
    public static readonly TextEntry SettingsWhole = new("settings.whole", "the file", kind: TextKind.Label);

    /// <summary>A file that cannot be read, or is not JSON.</summary>
    public static readonly TextEntry SettingsUnreadable = new("settings.unreadable", "The settings file {path} cannot be read: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnreadableHint = new("settings.unreadable.hint", "Fix the file, or move it aside to start from none.");

    /// <summary>Something that should be an object and is not.</summary>
    public static readonly TextEntry SettingsNotObject = new("settings.not.object", "In the settings file {path}, {what} should be an object.");

    /// <summary>A key the app does not know.</summary>
    public static readonly TextEntry SettingsUnknownKey = new("settings.unknown.key", "The settings file {path} has a key the app does not know: {key}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnknownKeyHint = new("settings.unknown.key.hint", "Keys are the CLI's own, in snake_case: check the spelling.");

    /// <summary>A profile's name the app does not take.</summary>
    public static readonly TextEntry SettingsBadName = new("settings.bad.name", "A profile is named {name}, which the app does not take.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsBadNameHint = new("settings.bad.name.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A profile named twice.</summary>
    public static readonly TextEntry SettingsTwice = new("settings.twice", "Profile {profile} is in the settings file twice.");

    /// <summary>A value of the wrong shape.</summary>
    public static readonly TextEntry SettingsBadField = new("settings.bad.field", "Profile {profile}: {key} should be {shape}.");

    /// <summary>A key a profile must have.</summary>
    public static readonly TextEntry SettingsMissing = new("settings.missing", "Profile {profile} has no {key}.");

    /// <summary>A sign-in method only the CLI has.</summary>
    public static readonly TextEntry SettingsAuthNotHere = new("settings.auth.not.here", "Profile {profile} signs in with {auth}, which the app does not do.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsAuthNotHereHint = new("settings.auth.not.here.hint", "The app signs in through the Azure CLI (azure-cli) or a browser (interactive). The CLI can still use the profile.");

    /// <summary>A browser sign-in without the app registration to go through.</summary>
    public static readonly TextEntry SettingsClientNeeded = new("settings.client.needed", "Profile {profile} signs in through a browser, so it needs a client_id.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsClientNeededHint = new("settings.client.needed.hint", "Give it the app registration to sign in through, or sign in with the Azure CLI (azure-cli).");

    /// <summary>A default that is not a profile.</summary>
    public static readonly TextEntry SettingsNoDefault = new("settings.no.default", "default_profile names {name}, which is not a profile in the file.");

    /// <summary>What to do about any of these.</summary>
    public static readonly TextEntry SettingsFixHint = new("settings.fix.hint", "Fix the settings file, then open the app again.");
}
