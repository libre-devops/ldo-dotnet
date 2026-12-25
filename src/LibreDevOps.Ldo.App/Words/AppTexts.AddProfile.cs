using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the Settings page's profiles, and its form that adds one.</summary>
public static partial class AppTexts
{
    /// <summary>The Settings page's profiles heading.</summary>
    public static readonly TextEntry AddProfileHeading = new("settings.profiles", "profiles", kind: TextKind.Label);

    /// <summary>What the profiles part is for.</summary>
    public static readonly TextEntry AddProfileIntro = new("settings.profiles.intro", "The profiles in the settings file. Pages that can't run with Azure CLI sign-in need a profile with browser sign-in: add one here, beside the one you have.");

    /// <summary>A profile that signs in through a browser.</summary>
    public static readonly TextEntry AddProfileBrowser = new("settings.profiles.browser", "Browser sign-in");

    /// <summary>A profile that signs in through the Azure CLI.</summary>
    public static readonly TextEntry AddProfileAzureCli = new("settings.profiles.azure.cli", "Azure CLI sign-in");

    /// <summary>The mark on the profile that is open.</summary>
    public static readonly TextEntry AddProfileCurrent = new("settings.profiles.current", "open now");

    /// <summary>The button that opens the form.</summary>
    public static readonly TextEntry AddProfileOpen = new("settings.profiles.add", "Add a profile");

    /// <summary>The form's heading.</summary>
    public static readonly TextEntry AddProfileTitle = new("settings.profiles.new", "new profile", kind: TextKind.Label);

    /// <summary>What a browser sign-in needs first.</summary>
    public static readonly TextEntry AddProfileClientHint = new("settings.profiles.client.hint", "The Application (client) ID of an app registration in the tenant, made once by you or an admin. Docs: Profiles, Adding a browser sign-in later.");

    /// <summary>The form's button.</summary>
    public static readonly TextEntry AddProfileAdd = new("settings.profiles.save", "Add and reload");

    /// <summary>The form's cancel button.</summary>
    public static readonly TextEntry AddProfileCancel = new("settings.profiles.cancel", "Cancel");

    /// <summary>What adding does to the file.</summary>
    public static readonly TextEntry AddProfileNote = new("settings.profiles.note", "Adds the profile after the last one and leaves the rest of the file as it is. Then switch to it with Ctrl+P or the profile button.");

    /// <summary>A profile of that name is in the file already.</summary>
    public static readonly TextEntry AddProfileTaken = new("settings.profiles.taken", "A profile called {name} is in the settings file already.");

    /// <summary>What to do about a name that is taken.</summary>
    public static readonly TextEntry AddProfileTakenHint = new("settings.profiles.taken.hint", "Choose another name.");

    /// <summary>The file has no microsoft.profiles to add to, or would not be read with the profile added.</summary>
    public static readonly TextEntry AddProfileNowhere = new("settings.profiles.nowhere", "Couldn't find where to add the profile in {path}.");

    /// <summary>What to do when the form can't find microsoft.profiles.</summary>
    public static readonly TextEntry AddProfileNowhereHint = new("settings.profiles.nowhere.hint", "Add it under microsoft.profiles in the settings file yourself, then reload settings.");

    /// <summary>The file couldn't be read or written.</summary>
    public static readonly TextEntry AddProfileNotWritten = new("settings.profiles.not.written", "Couldn't add the profile to {path}: {reason}");

    /// <summary>What to do when the file couldn't be written.</summary>
    public static readonly TextEntry AddProfileNotWrittenHint = new("settings.profiles.not.written.hint", "Check you have write access to the file, or add the profile yourself.");

    /// <summary>The profile was added, but the settings weren't reloaded.</summary>
    public static readonly TextEntry AddProfileNotReloaded = new("settings.profiles.not.reloaded", "Added the profile, but couldn't reload settings: {reason}");

    /// <summary>What to do when the reload was refused.</summary>
    public static readonly TextEntry AddProfileNotReloadedHint = new("settings.profiles.not.reloaded.hint", "Reload settings from the status bar or the command palette (Ctrl+K) once it's done.");
}
