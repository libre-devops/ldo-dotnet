using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The profile picker's heading.</summary>
    public static readonly TextEntry ProfilesTitle = new("profiles.title", "profiles", kind: TextKind.Label);

    /// <summary>The hint in the profile picker's filter box.</summary>
    public static readonly TextEntry ProfilesFilter = new("profiles.filter", "Filter profiles");

    /// <summary>No profile matches what was typed.</summary>
    public static readonly TextEntry ProfilesNone = new("profiles.none", "No profile matches.");

    /// <summary>The keys the profile picker takes.</summary>
    public static readonly TextEntry ProfilesKeys = new("profiles.keys", "Enter to switch, Esc to close", kind: TextKind.Label);

    /// <summary>A profile that signs in through the Azure CLI.</summary>
    public static readonly TextEntry ProfilesMethodCli = new("profiles.method.cli", "Azure CLI");

    /// <summary>A profile that signs in through the browser.</summary>
    public static readonly TextEntry ProfilesMethodInteractive = new("profiles.method.interactive", "Interactive");

    /// <summary>A profile pinned to a subscription, as the CLI writes it.</summary>
    public static readonly TextEntry ProfilesSubscription = new("profiles.subscription", "subscription {id}");

    /// <summary>A profile's tenant, as the CLI writes it.</summary>
    public static readonly TextEntry ProfilesTenant = new("profiles.tenant", "tenant {id}");

    /// <summary>A profile's target in a cloud other than the public one.</summary>
    public static readonly TextEntry ProfilesInCloud = new("profiles.in.cloud", "{target} ({cloud})");

    /// <summary>The profile the app is open on.</summary>
    public static readonly TextEntry ProfilesCurrent = new("profiles.current", "open now", kind: TextKind.Label);

    /// <summary>A switch refused while a runbook runs.</summary>
    public static readonly TextEntry ProfilesBusyRun = new("profiles.busy.run", "{name} is running. Stop it, or let it finish, then switch.");

    /// <summary>A switch refused while a PIM request is open.</summary>
    public static readonly TextEntry ProfilesBusyPim = new("profiles.busy.pim", "A PIM request is open. Send it or close it, then switch.");

    /// <summary>The button and palette line that read the settings file again.</summary>
    public static readonly TextEntry SettingsReload = new("settings.reload", "Read the settings file again");

    /// <summary>The palette's group for the app's own commands.</summary>
    public static readonly TextEntry PaletteApp = new("palette.app", "App");

    /// <summary>A reload refused while something runs.</summary>
    public static readonly TextEntry SettingsReloadBusy = new("settings.reload.busy", "Not read again: {reason}");

    /// <summary>The status bar's line when the settings file has changed since it was read.</summary>
    public static readonly TextEntry SettingsChanged = new("settings.changed", "The settings file has changed.");

    /// <summary>The status bar's button that reads the changed file.</summary>
    public static readonly TextEntry SettingsReadAgain = new("settings.read.again", "Read it again");

    /// <summary>The note in the corner once the settings file has been read again.</summary>
    public static readonly TextEntry SettingsReloaded = new("settings.reloaded", "Read the settings file again.");

    /// <summary>The palette's group for the profiles.</summary>
    public static readonly TextEntry PaletteProfiles = new("palette.profiles", "Profiles");

    /// <summary>The palette's line that switches to a profile.</summary>
    public static readonly TextEntry PaletteSwitch = new("palette.switch", "Switch to {name}");
}
