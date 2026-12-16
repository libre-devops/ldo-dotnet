namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the settings file.</summary>
public static partial class CoreTexts
{
    /// <summary>The file's top level, when a problem is there.</summary>
    public static readonly TextEntry SettingsTopLevel = new("settings.top.level", "the top level", kind: TextKind.Label);

    /// <summary>A file that cannot be read, or is not JSON.</summary>
    public static readonly TextEntry SettingsUnreadable = new("settings.unreadable", "The settings file {path} cannot be read: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnreadableHint = new("settings.unreadable.hint", "Fix the file, or move it aside to start from none.");

    /// <summary>Something that should be an object and is not.</summary>
    public static readonly TextEntry SettingsNotTable = new("settings.not.table", "In the settings file {path}, {table} should be an object.");

    /// <summary>A key the app does not know.</summary>
    public static readonly TextEntry SettingsUnknownKey = new("settings.unknown.key", "The settings file {path} has a key the app does not know: {key}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnknownKeyHint = new("settings.unknown.key.hint", "Keys are the CLI's own, in snake_case: check the spelling.");

    /// <summary>A key given twice.</summary>
    public static readonly TextEntry SettingsTwice = new("settings.twice", "{key} is in the settings file twice.");

    /// <summary>A value of the wrong shape.</summary>
    public static readonly TextEntry SettingsBadField = new("settings.bad.field", "In the settings file, {key} should be {shape}.");

    /// <summary>A key a table must have.</summary>
    public static readonly TextEntry SettingsMissing = new("settings.missing", "In the settings file, {table} has no {key}.");

    /// <summary>What to do about any of these.</summary>
    public static readonly TextEntry SettingsFixHint = new("settings.fix.hint", "Fix the settings file, then open the app again.");

    /// <summary>Text a person wrote, such as a step's name in the settings file, shown as it is.</summary>
    public static readonly TextEntry Written = new("written", "{text}");
}
