namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the settings file.</summary>
public static partial class CoreTexts
{
    /// <summary>The file's top level, when a problem is there.</summary>
    public static readonly TextEntry SettingsTopLevel = new("settings.top.level", "the top level", kind: TextKind.Label);

    /// <summary>A file that cannot be read, or is not JSON.</summary>
    public static readonly TextEntry SettingsUnreadable = new("settings.unreadable", "Couldn't read the settings file {path}: {problem}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnreadableHint = new("settings.unreadable.hint", "Fix the file, or rename it to start with default settings.");

    /// <summary>Something that should be an object and is not.</summary>
    public static readonly TextEntry SettingsNotTable = new("settings.not.table", "Settings file {path}: {table} must be an object.");

    /// <summary>A key the app does not know.</summary>
    public static readonly TextEntry SettingsUnknownKey = new("settings.unknown.key", "Settings file {path}: unknown key {key}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsUnknownKeyHint = new("settings.unknown.key.hint", "Keys use the CLI's snake_case names. Check the spelling.");

    /// <summary>A key given twice.</summary>
    public static readonly TextEntry SettingsTwice = new("settings.twice", "Duplicate key in the settings file: {key}.");

    /// <summary>A value of the wrong shape.</summary>
    public static readonly TextEntry SettingsBadField = new("settings.bad.field", "Settings file: {key} must be {shape}.");

    /// <summary>A key a table must have.</summary>
    public static readonly TextEntry SettingsMissing = new("settings.missing", "Settings file: {table} is missing {key}.");

    /// <summary>What to do about any of these.</summary>
    public static readonly TextEntry SettingsFixHint = new("settings.fix.hint", "Fix the settings file, then restart the app.");

    /// <summary>Text a person wrote, such as a step's name in the settings file, shown as it is.</summary>
    public static readonly TextEntry Written = new("written", "{text}");
}
