using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the Settings page.</summary>
public static partial class AppTexts
{
    /// <summary>The Settings page's name in the list of pages.</summary>
    public static readonly TextEntry SettingsName = new("settings.name", "Settings");

    /// <summary>The Settings page's prompt line.</summary>
    public static readonly TextEntry SettingsPrompt = new("settings.prompt", "$ ldo config show", kind: TextKind.Decoration);

    /// <summary>The Settings page's title.</summary>
    public static readonly TextEntry SettingsTitle = new("settings.title", "Settings");

    /// <summary>What the Settings page holds.</summary>
    public static readonly TextEntry SettingsIntro = new("settings.intro", "Appearance, keyboard shortcuts, shift start and app information. Changes apply immediately and are saved.");

    /// <summary>The heading over how the app looks.</summary>
    public static readonly TextEntry SettingsLook = new("settings.look", "appearance", kind: TextKind.Label);

    /// <summary>The zoom's label.</summary>
    public static readonly TextEntry SettingsZoom = new("settings.zoom", "Zoom");

    /// <summary>The zoom, as a percentage.</summary>
    public static readonly TextEntry SettingsZoomLevel = new("settings.zoom.level", "{percent}%");

    /// <summary>The button that makes everything smaller.</summary>
    public static readonly TextEntry SettingsZoomOut = new("settings.zoom.out", "Zoom out");

    /// <summary>The button that makes everything larger.</summary>
    public static readonly TextEntry SettingsZoomIn = new("settings.zoom.in", "Zoom in");

    /// <summary>The button that puts the zoom back to its actual size.</summary>
    public static readonly TextEntry SettingsZoomReset = new("settings.zoom.reset", "Actual size");

    /// <summary>The theme's label.</summary>
    public static readonly TextEntry SettingsTheme = new("settings.theme", "Theme");

    /// <summary>The theme that follows Windows' own setting for apps.</summary>
    public static readonly TextEntry SettingsThemeSystem = new("settings.theme.system", "Use system setting");

    /// <summary>The light theme.</summary>
    public static readonly TextEntry SettingsThemeLight = new("settings.theme.light", "Light");

    /// <summary>The dark theme.</summary>
    public static readonly TextEntry SettingsThemeDark = new("settings.theme.dark", "Dark");

    /// <summary>The label of the choice of time zone.</summary>
    public static readonly TextEntry SettingsTimes = new("settings.times", "Times");

    /// <summary>Times shown in this computer's time zone.</summary>
    public static readonly TextEntry SettingsTimesSystem = new("settings.times.system", "Local time");

    /// <summary>Times shown in UTC.</summary>
    public static readonly TextEntry SettingsTimesUtc = new("settings.times.utc", "UTC");

    /// <summary>What the choice of time zone does.</summary>
    public static readonly TextEntry SettingsTimesAbout = new(
        "settings.times.about",
        "Local time uses this device's time zone: {zone}. Pages, runbook tables and hunting results show times in the selected zone; a page updates on its next refresh. Run reports and copied or saved tables always use UTC, as the service returns them. Jira records are dated in the selected zone. Shift start always uses local time.");

    /// <summary>Said while Windows' contrast theme is on, when neither choice makes a difference.</summary>
    public static readonly TextEntry SettingsThemeContrast = new("settings.theme.contrast", "A Windows contrast theme is on, so the app uses its colours. These settings apply when it's off.");

    /// <summary>The code colours' label.</summary>
    public static readonly TextEntry SettingsCode = new("settings.code", "Code colours");

    /// <summary>The app's own code colours.</summary>
    public static readonly TextEntry SettingsCodeApp = new("settings.code.app", "Default");

    /// <summary>A line on the app's own code colours.</summary>
    public static readonly TextEntry SettingsCodeAppAbout = new("settings.code.app.about", "Bright colours.");

    /// <summary>Quieter code colours.</summary>
    public static readonly TextEntry SettingsCodeSoft = new("settings.code.soft", "Soft");

    /// <summary>A line on the quieter code colours.</summary>
    public static readonly TextEntry SettingsCodeSoftAbout = new("settings.code.soft.about", "Muted colours for less eye strain.");

    /// <summary>Code colours told apart with colour blindness.</summary>
    public static readonly TextEntry SettingsCodeColourSafe = new("settings.code.colour.safe", "Colour-blind safe");

    /// <summary>A line on the colour-blind safe code colours.</summary>
    public static readonly TextEntry SettingsCodeColourSafeAbout = new("settings.code.colour.safe.about", "Colours distinguishable with common types of colour blindness.");

    /// <summary>Code in one colour.</summary>
    public static readonly TextEntry SettingsCodePlain = new("settings.code.plain", "Plain");

    /// <summary>A line on code in one colour.</summary>
    public static readonly TextEntry SettingsCodePlainAbout = new("settings.code.plain.about", "Single colour, with comments dimmed.");

    /// <summary>The words' font's label.</summary>
    public static readonly TextEntry SettingsTextFont = new("settings.text.font", "Text font");

    /// <summary>The code's font's label.</summary>
    public static readonly TextEntry SettingsCodeFont = new("settings.code.font", "Code font");

    /// <summary>The app's own font, first in each list of fonts.</summary>
    public static readonly TextEntry SettingsFontApp = new("settings.font.app", "Default ({font})");

    /// <summary>The text size's label.</summary>
    public static readonly TextEntry SettingsTextSize = new("settings.text.size", "Text size");

    /// <summary>The button that makes words larger.</summary>
    public static readonly TextEntry SettingsTextLarger = new("settings.text.larger", "Larger text");

    /// <summary>The button that makes words smaller.</summary>
    public static readonly TextEntry SettingsTextSmaller = new("settings.text.smaller", "Smaller text");

    /// <summary>The button that has the text size follow Windows' own again, with what that gives.</summary>
    public static readonly TextEntry SettingsTextSizeWindows = new("settings.text.size.windows", "Use system size ({percent}%)");

    /// <summary>The heading over the KQL parser's switch.</summary>
    public static readonly TextEntry KqlParserHeading = new("settings.kql", "kql validation", kind: TextKind.Label);

    /// <summary>The switch that turns Microsoft's KQL parser on.</summary>
    public static readonly TextEntry KqlParserSwitch = new("settings.kql.switch", "Validate queries with Microsoft's KQL parser");

    /// <summary>What the parser does, and what the app does without it.</summary>
    public static readonly TextEntry KqlParserWhat = new("settings.kql.what", "Validates queries as you type with Kusto.Language, the parser used by Microsoft's KQL editors. It reports syntax errors and, for Defender XDR, checks tables, columns and types against the app's copy of the Defender schema. When off, the app runs its own basic checks of strings, brackets and pipes.");

    /// <summary>Why what it says about tables and columns does not stop a run.</summary>
    public static readonly TextEntry KqlParserWarnings = new("settings.kql.warnings", "Syntax errors block a query from running. Table and column issues are warnings only, because Defender's schema may be newer than the app's copy.");

    /// <summary>Whose code it is and under what licence: the person accepts it by turning the parser on.</summary>
    public static readonly TextEntry KqlParserWhose = new("settings.kql.whose", "Kusto.Language is Microsoft's code, built into the app from Microsoft's open source repository (github.com/microsoft/Kusto-Query-Language) under the Apache License 2.0. It isn't the Microsoft.Azure.Kusto.Language package, which has different terms. By turning it on, you accept the Apache License 2.0 for this component.");

    /// <summary>That it sends nothing.</summary>
    public static readonly TextEntry KqlParserOffline = new("settings.kql.offline", "It runs locally and makes no network calls. Queries are sent to Defender or a workspace only when you run them.");

    /// <summary>Shows or hides the licence.</summary>
    public static readonly TextEntry KqlParserShowLicence = new("settings.kql.licence.show", "Show licence");

    /// <summary>What the box holding the licence is called.</summary>
    public static readonly TextEntry KqlParserLicence = new("settings.kql.licence", "Apache License 2.0 for Kusto.Language");

    /// <summary>Said in place of the licence when the file shipped with the app cannot be read.</summary>
    public static readonly TextEntry KqlParserLicenceMissing = new("settings.kql.licence.missing", "Couldn't load the licence. It's the Apache License 2.0: see licenses/Kusto.Language/LICENSE.txt in the app folder, or apache.org/licenses/LICENSE-2.0.");

    /// <summary>The heading over the keyboard shortcuts.</summary>
    public static readonly TextEntry SettingsKeys = new("settings.keys", "keyboard shortcuts", kind: TextKind.Label);

    /// <summary>The keys that work on any page.</summary>
    public static readonly TextEntry SettingsKeysEverywhere = new("settings.keys.everywhere", "global", kind: TextKind.Label);

    /// <summary>The keys of the hunting page.</summary>
    public static readonly TextEntry SettingsKeysHunting = new("settings.keys.hunting", "hunting", kind: TextKind.Label);

    /// <summary>The keys of the PIM page.</summary>
    public static readonly TextEntry SettingsKeysPim = new("settings.keys.pim", "pim", kind: TextKind.Label);

    /// <summary>The heading over what the app is.</summary>
    public static readonly TextEntry SettingsAbout = new("settings.about", "about", kind: TextKind.Label);

    /// <summary>The app's name and version.</summary>
    public static readonly TextEntry SettingsVersion = new("settings.version", "ldo-dotnet {version}");

    /// <summary>What the app runs on.</summary>
    public static readonly TextEntry SettingsRuntime = new("settings.runtime", "{runtime} on {os}");

    /// <summary>The label of where the settings file is.</summary>
    public static readonly TextEntry SettingsFileLabel = new("settings.file", "Settings file");

    /// <summary>Where the settings file is, in the demo.</summary>
    public static readonly TextEntry SettingsFileNone = new("settings.file.none", "None (demo mode)");

    /// <summary>The button that copies what the app is, for a bug report.</summary>
    public static readonly TextEntry SettingsCopyAbout = new("settings.copy.about", "Copy version info");

    /// <summary>Said once it is copied.</summary>
    public static readonly TextEntry SettingsCopied = new("settings.copied", "Copied.");

    /// <summary>Said when the clipboard was busy.</summary>
    public static readonly TextEntry SettingsCopyFailed = new("settings.copy.failed", "Couldn't copy: the clipboard is in use. Try again.");

    /// <summary>A shortcut: the command palette.</summary>
    public static readonly TextEntry KeysPalette = new("keys.palette", "Search pages and commands");

    /// <summary>A shortcut: the profile picker.</summary>
    public static readonly TextEntry KeysProfiles = new("keys.profiles", "Switch profile");

    /// <summary>A shortcut: zoom in.</summary>
    public static readonly TextEntry KeysZoomIn = new("keys.zoom.in", "Zoom in");

    /// <summary>A shortcut: zoom out.</summary>
    public static readonly TextEntry KeysZoomOut = new("keys.zoom.out", "Zoom out");

    /// <summary>A shortcut: actual size.</summary>
    public static readonly TextEntry KeysZoomReset = new("keys.zoom.reset", "Actual size");

    /// <summary>A shortcut: run the hunt.</summary>
    public static readonly TextEntry KeysHuntRun = new("keys.hunt.run", "Run query");

    /// <summary>What Ctrl+O does on the hunting page.</summary>
    public static readonly TextEntry KeysHuntPick = new("keys.hunt.pick", "Open hunt from library or history");

    /// <summary>A shortcut: the PIM tabs.</summary>
    public static readonly TextEntry KeysPimTabs = new("keys.pim.tabs", "Switch between Eligible, Active and Pending tabs");

    /// <summary>A shortcut: ticking the PIM role with the focus.</summary>
    public static readonly TextEntry KeysPimTick = new("keys.pim.tick", "Select the focused role");

    /// <summary>A shortcut: ticking every PIM role showing.</summary>
    public static readonly TextEntry KeysPimTickAll = new("keys.pim.tick.all", "Select all visible roles");

    /// <summary>A shortcut: the selection bar's button.</summary>
    public static readonly TextEntry KeysPimActOnTicked = new("keys.pim.act", "Activate or deactivate selected roles");

    /// <summary>A shortcut: copying the ticked roles.</summary>
    public static readonly TextEntry KeysPimCopy = new("keys.pim.copy", "Copy selected roles as tab-separated text");

    /// <summary>A shortcut: clearing the PIM filter.</summary>
    public static readonly TextEntry KeysPimClear = new("keys.pim.clear", "Clear the filter");

    /// <summary>A shortcut: the PIM filter.</summary>
    public static readonly TextEntry KeysPimFilter = new("keys.pim.filter", "Filter the roles");

    /// <summary>A shortcut: closing and clearing.</summary>
    public static readonly TextEntry KeysEscape = new("keys.escape", "Close the command palette or profile picker");

    /// <summary>The heading of the shift start's part of Settings.</summary>
    public static readonly TextEntry ShiftHeading = new("settings.shift", "shift start", kind: TextKind.Label);

    /// <summary>The label of the runbook run at the start of a shift.</summary>
    public static readonly TextEntry ShiftRunbook = new("settings.shift.runbook", "Runbook", kind: TextKind.Label);

    /// <summary>The label of the time a shift starts.</summary>
    public static readonly TextEntry ShiftAt = new("settings.shift.at", "Start time", kind: TextKind.Label);

    /// <summary>An example of a time of day.</summary>
    public static readonly TextEntry ShiftAtHint = new("settings.shift.at.hint", "08:00");

    /// <summary>The chip for no runbook at the start of a shift.</summary>
    public static readonly TextEntry ShiftOff = new("settings.shift.off", "Off");

    /// <summary>A time typed that is not one.</summary>
    public static readonly TextEntry ShiftAtBad = new("settings.shift.at.bad", "Enter a time, such as 08:00.");

    /// <summary>What the shift start does when it is off.</summary>
    public static readonly TextEntry ShiftExplainOff = new("settings.shift.explain.off", "Off. Select a runbook to run at the start of each shift.");

    /// <summary>What the shift start does for a runbook that only reads.</summary>
    public static readonly TextEntry ShiftExplainRuns = new("settings.shift.explain.runs", "{name} is read-only, so it runs automatically once a day from {at}. Next run: {next}.");

    /// <summary>What the shift start does for a runbook that waits for a person.</summary>
    public static readonly TextEntry ShiftExplainOffered = new("settings.shift.explain.offered", "{name} {why}, so from {at} a notification prompts you to run it once a day. Next run: {next}.");

    /// <summary>The shift start's runbook is not among those the app has now.</summary>
    public static readonly TextEntry ShiftExplainGone = new("settings.shift.explain.gone", "The selected runbook no longer exists. Choose another, or Off.");

    /// <summary>The next shift start, today.</summary>
    public static readonly TextEntry ShiftNextToday = new("settings.shift.next.today", "today at {at}");

    /// <summary>The next shift start, tomorrow.</summary>
    public static readonly TextEntry ShiftNextTomorrow = new("settings.shift.next.tomorrow", "tomorrow at {at}");

    /// <summary>What the shift start needs.</summary>
    public static readonly TextEntry ShiftNote = new("settings.shift.note", "Shift start works only while the app is open on this device; if the app opens after the start time, it runs then. It isn't a scheduled task, and a sign-in step never signs you in automatically.");
}
