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
    public static readonly TextEntry SettingsIntro = new("settings.intro", "How the app looks, the keys it answers to, and what it is. A change applies at once and is kept for next time.");

    /// <summary>The heading over how the app looks.</summary>
    public static readonly TextEntry SettingsLook = new("settings.look", "look", kind: TextKind.Label);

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
    public static readonly TextEntry SettingsThemeSystem = new("settings.theme.system", "As Windows");

    /// <summary>The light theme.</summary>
    public static readonly TextEntry SettingsThemeLight = new("settings.theme.light", "Light");

    /// <summary>The dark theme.</summary>
    public static readonly TextEntry SettingsThemeDark = new("settings.theme.dark", "Dark");

    /// <summary>The label of the choice of time zone.</summary>
    public static readonly TextEntry SettingsTimes = new("settings.times", "Times");

    /// <summary>Times shown in this computer's time zone.</summary>
    public static readonly TextEntry SettingsTimesSystem = new("settings.times.system", "As Windows");

    /// <summary>Times shown in UTC.</summary>
    public static readonly TextEntry SettingsTimesUtc = new("settings.times.utc", "UTC");

    /// <summary>What the choice of time zone does.</summary>
    public static readonly TextEntry SettingsTimesAbout = new(
        "settings.times.about",
        "As Windows is this computer's time zone: {zone}. The pages, a runbook's tables and a hunt's results show times in the one chosen, a page from its next read. A runbook's report and a table copied or saved keep times as the service gave them, in UTC. The shift start's time is always this computer's.");

    /// <summary>Said while Windows' contrast theme is on, when neither choice makes a difference.</summary>
    public static readonly TextEntry SettingsThemeContrast = new("settings.theme.contrast", "Windows' contrast theme is on, so the app is drawn in its colours. These choices come back when it is off.");

    /// <summary>The code colours' label.</summary>
    public static readonly TextEntry SettingsCode = new("settings.code", "Code colours");

    /// <summary>The app's own code colours.</summary>
    public static readonly TextEntry SettingsCodeApp = new("settings.code.app", "The app's");

    /// <summary>A line on the app's own code colours.</summary>
    public static readonly TextEntry SettingsCodeAppAbout = new("settings.code.app.about", "Bright, as the app first came.");

    /// <summary>Quieter code colours.</summary>
    public static readonly TextEntry SettingsCodeSoft = new("settings.code.soft", "Soft");

    /// <summary>A line on the quieter code colours.</summary>
    public static readonly TextEntry SettingsCodeSoftAbout = new("settings.code.soft.about", "Quieter colours, easier on the eyes over a long day.");

    /// <summary>Code colours told apart with colour blindness.</summary>
    public static readonly TextEntry SettingsCodeColourSafe = new("settings.code.colour.safe", "Colour-blind safe");

    /// <summary>A line on the colour-blind safe code colours.</summary>
    public static readonly TextEntry SettingsCodeColourSafeAbout = new("settings.code.colour.safe.about", "Colours told apart with any common colour blindness.");

    /// <summary>Code in one colour.</summary>
    public static readonly TextEntry SettingsCodePlain = new("settings.code.plain", "Plain");

    /// <summary>A line on code in one colour.</summary>
    public static readonly TextEntry SettingsCodePlainAbout = new("settings.code.plain.about", "One colour, with comments quieter.");

    /// <summary>The words' font's label.</summary>
    public static readonly TextEntry SettingsTextFont = new("settings.text.font", "Text font");

    /// <summary>The code's font's label.</summary>
    public static readonly TextEntry SettingsCodeFont = new("settings.code.font", "Code font");

    /// <summary>The app's own font, first in each list of fonts.</summary>
    public static readonly TextEntry SettingsFontApp = new("settings.font.app", "The app's ({font})");

    /// <summary>The text size's label.</summary>
    public static readonly TextEntry SettingsTextSize = new("settings.text.size", "Text size");

    /// <summary>The button that makes words larger.</summary>
    public static readonly TextEntry SettingsTextLarger = new("settings.text.larger", "Larger text");

    /// <summary>The button that makes words smaller.</summary>
    public static readonly TextEntry SettingsTextSmaller = new("settings.text.smaller", "Smaller text");

    /// <summary>The button that has the text size follow Windows' own again, with what that gives.</summary>
    public static readonly TextEntry SettingsTextSizeWindows = new("settings.text.size.windows", "As Windows ({percent}%)");

    /// <summary>The heading over the KQL parser's switch.</summary>
    public static readonly TextEntry KqlParserHeading = new("settings.kql", "checking kql", kind: TextKind.Label);

    /// <summary>The switch that turns Microsoft's KQL parser on.</summary>
    public static readonly TextEntry KqlParserSwitch = new("settings.kql.switch", "Check queries with Microsoft's KQL parser");

    /// <summary>What the parser does, and what the app does without it.</summary>
    public static readonly TextEntry KqlParserWhat = new("settings.kql.what", "Checks each query as you type it with Kusto.Language, the parser behind Microsoft's own KQL editors. It finds every mistake in the text, such as an operator with nothing after it, and in Defender XDR it checks tables, columns and types against the app's copy of Defender's tables. Off, a query gets the app's own lighter checks of its strings, brackets and pipes.");

    /// <summary>Why what it says about tables and columns does not stop a run.</summary>
    public static readonly TextEntry KqlParserWarnings = new("settings.kql.warnings", "A mistake in the text stops the query being run. What it says about tables and columns is a warning only: Defender has the last word, and its tables may have moved on from the app's copy.");

    /// <summary>Whose code it is and under what licence: the person accepts it by turning the parser on.</summary>
    public static readonly TextEntry KqlParserWhose = new("settings.kql.whose", "This is Microsoft's code, included in the app. It is built from Microsoft's open source (github.com/microsoft/Kusto-Query-Language) under the Apache License 2.0, not taken from Microsoft's Microsoft.Azure.Kusto.Language package, which comes under other terms. By turning it on you accept the Apache License 2.0 for it.");

    /// <summary>That it sends nothing.</summary>
    public static readonly TextEntry KqlParserOffline = new("settings.kql.offline", "It runs inside the app and sends nothing anywhere: its source has no code that reaches the network. A query still goes to Defender or a workspace only when you run it.");

    /// <summary>Shows or hides the licence.</summary>
    public static readonly TextEntry KqlParserShowLicence = new("settings.kql.licence.show", "Show its licence");

    /// <summary>What the box holding the licence is called.</summary>
    public static readonly TextEntry KqlParserLicence = new("settings.kql.licence", "The Apache License 2.0, for Kusto.Language");

    /// <summary>Said in place of the licence when the file shipped with the app cannot be read.</summary>
    public static readonly TextEntry KqlParserLicenceMissing = new("settings.kql.licence.missing", "The licence could not be read here. It is the Apache License 2.0: licenses/Kusto.Language/LICENSE.txt beside the app, and apache.org/licenses/LICENSE-2.0.");

    /// <summary>The heading over the keyboard shortcuts.</summary>
    public static readonly TextEntry SettingsKeys = new("settings.keys", "keys", kind: TextKind.Label);

    /// <summary>The keys that work on any page.</summary>
    public static readonly TextEntry SettingsKeysEverywhere = new("settings.keys.everywhere", "everywhere", kind: TextKind.Label);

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
    public static readonly TextEntry SettingsFileNone = new("settings.file.none", "None: the demo reads no settings.");

    /// <summary>The button that copies what the app is, for a bug report.</summary>
    public static readonly TextEntry SettingsCopyAbout = new("settings.copy.about", "Copy for a bug report");

    /// <summary>Said once it is copied.</summary>
    public static readonly TextEntry SettingsCopied = new("settings.copied", "Copied.");

    /// <summary>Said when the clipboard was busy.</summary>
    public static readonly TextEntry SettingsCopyFailed = new("settings.copy.failed", "The clipboard was busy. Try again.");

    /// <summary>A shortcut: the command palette.</summary>
    public static readonly TextEntry KeysPalette = new("keys.palette", "Search the commands and pages");

    /// <summary>A shortcut: the profile picker.</summary>
    public static readonly TextEntry KeysProfiles = new("keys.profiles", "Switch to another profile");

    /// <summary>A shortcut: zoom in.</summary>
    public static readonly TextEntry KeysZoomIn = new("keys.zoom.in", "Zoom in");

    /// <summary>A shortcut: zoom out.</summary>
    public static readonly TextEntry KeysZoomOut = new("keys.zoom.out", "Zoom out");

    /// <summary>A shortcut: actual size.</summary>
    public static readonly TextEntry KeysZoomReset = new("keys.zoom.reset", "Back to the actual size");

    /// <summary>A shortcut: run the hunt.</summary>
    public static readonly TextEntry KeysHuntRun = new("keys.hunt.run", "Run the query");

    /// <summary>What Ctrl+O does on the hunting page.</summary>
    public static readonly TextEntry KeysHuntPick = new("keys.hunt.pick", "Open a hunt from the library or from earlier");

    /// <summary>A shortcut: the PIM tabs.</summary>
    public static readonly TextEntry KeysPimTabs = new("keys.pim.tabs", "The Eligible, Active and Pending tabs");

    /// <summary>A shortcut: ticking the PIM role with the focus.</summary>
    public static readonly TextEntry KeysPimTick = new("keys.pim.tick", "Tick the role with the focus");

    /// <summary>A shortcut: ticking every PIM role showing.</summary>
    public static readonly TextEntry KeysPimTickAll = new("keys.pim.tick.all", "Tick every role showing");

    /// <summary>A shortcut: the selection bar's button.</summary>
    public static readonly TextEntry KeysPimActOnTicked = new("keys.pim.act", "Activate or deactivate the roles ticked");

    /// <summary>A shortcut: copying the ticked roles.</summary>
    public static readonly TextEntry KeysPimCopy = new("keys.pim.copy", "Copy the roles ticked, tab-separated");

    /// <summary>A shortcut: clearing the PIM filter.</summary>
    public static readonly TextEntry KeysPimClear = new("keys.pim.clear", "Clear the filter");

    /// <summary>A shortcut: the PIM filter.</summary>
    public static readonly TextEntry KeysPimFilter = new("keys.pim.filter", "Filter the roles");

    /// <summary>A shortcut: closing and clearing.</summary>
    public static readonly TextEntry KeysEscape = new("keys.escape", "Close the palette or the profile picker");

    /// <summary>The heading of the shift start's part of Settings.</summary>
    public static readonly TextEntry ShiftHeading = new("settings.shift", "shift start", kind: TextKind.Label);

    /// <summary>The label of the runbook run at the start of a shift.</summary>
    public static readonly TextEntry ShiftRunbook = new("settings.shift.runbook", "Runbook", kind: TextKind.Label);

    /// <summary>The label of the time a shift starts.</summary>
    public static readonly TextEntry ShiftAt = new("settings.shift.at", "From", kind: TextKind.Label);

    /// <summary>An example of a time of day.</summary>
    public static readonly TextEntry ShiftAtHint = new("settings.shift.at.hint", "08:00");

    /// <summary>The chip for no runbook at the start of a shift.</summary>
    public static readonly TextEntry ShiftOff = new("settings.shift.off", "Off");

    /// <summary>A time typed that is not one.</summary>
    public static readonly TextEntry ShiftAtBad = new("settings.shift.at.bad", "Give a time of day, such as 08:00.");

    /// <summary>What the shift start does when it is off.</summary>
    public static readonly TextEntry ShiftExplainOff = new("settings.shift.explain.off", "Off. Choose a runbook to run, or to be offered, each day at the start of your shift.");

    /// <summary>What the shift start does for a runbook that only reads.</summary>
    public static readonly TextEntry ShiftExplainRuns = new("settings.shift.explain.runs", "{name} only reads, so it runs by itself once a day from {at}. Next: {next}.");

    /// <summary>What the shift start does for a runbook that waits for a person.</summary>
    public static readonly TextEntry ShiftExplainOffered = new("settings.shift.explain.offered", "{name} {why}, so from {at} a note offers it once a day, and it runs when you press Run. Next: {next}.");

    /// <summary>The shift start's runbook is not among those the app has now.</summary>
    public static readonly TextEntry ShiftExplainGone = new("settings.shift.explain.gone", "The runbook chosen is no longer here: choose another, or Off.");

    /// <summary>The next shift start, today.</summary>
    public static readonly TextEntry ShiftNextToday = new("settings.shift.next.today", "today at {at}");

    /// <summary>The next shift start, tomorrow.</summary>
    public static readonly TextEntry ShiftNextTomorrow = new("settings.shift.next.tomorrow", "tomorrow at {at}");

    /// <summary>What the shift start needs.</summary>
    public static readonly TextEntry ShiftNote = new("settings.shift.note", "It happens only while the app is open on this computer, opened later than that or left open: it is not a scheduled task, and the run's sign-in step never signs you in by itself.");
}
