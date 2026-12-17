using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the hunting page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name in the list of pages.</summary>
    public static readonly TextEntry HuntName = new("hunt.name", "Hunting");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry HuntPrompt = new("hunt.prompt", "$ ldo xdr hunt", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry HuntTitle = new("hunt.title", "Advanced hunting");

    /// <summary>What a screen reader calls the box the query is typed in.</summary>
    public static readonly TextEntry HuntQueryName = new("hunt.query.name", "KQL query", kind: TextKind.Label);

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry HuntIntro = new("hunt.intro", "Write KQL, have its shape checked as you type, and run it against Defender XDR or a Log Analytics workspace.");

    /// <summary>The label before where a hunt runs.</summary>
    public static readonly TextEntry HuntRunIn = new("hunt.run.in", "Run in", kind: TextKind.Label);

    /// <summary>Running in Defender XDR's advanced hunting.</summary>
    public static readonly TextEntry HuntInDefender = new("hunt.in.defender", "Defender XDR");

    /// <summary>Running in a Log Analytics workspace.</summary>
    public static readonly TextEntry HuntInWorkspace = new("hunt.in.workspace", "Log Analytics workspace");

    /// <summary>The workspace box's hint.</summary>
    public static readonly TextEntry HuntWorkspaceHint = new("hunt.workspace.hint", "Workspace ID, resource id or name");

    /// <summary>The tip on running in a workspace.</summary>
    public static readonly TextEntry HuntInWorkspaceTip = new("hunt.in.workspace.tip", "Run the query in a Log Analytics or Microsoft Sentinel workspace. That needs Log Analytics Reader on it in Azure, not a Graph permission.");

    /// <summary>The button that runs the query.</summary>
    public static readonly TextEntry HuntRun = new("hunt.run", "Run query");

    /// <summary>The keys that run the query.</summary>
    public static readonly TextEntry HuntRunKeys = new("hunt.run.keys", "Ctrl+Enter", kind: TextKind.Label);

    /// <summary>The name on the editor's title bar.</summary>
    public static readonly TextEntry HuntFile = new("hunt.file", "query.kql", kind: TextKind.Label);

    /// <summary>The heading of the list of findings.</summary>
    public static readonly TextEntry HuntProblems = new("hunt.problems", "problems", kind: TextKind.Label);

    /// <summary>The checks found nothing.</summary>
    public static readonly TextEntry HuntProblemsNone = new("hunt.problems.none", "No problems found.");

    /// <summary>How many findings there are.</summary>
    public static readonly TextEntry HuntProblemsCount = new("hunt.problems.count", "{count} problem", "{count} problems");

    /// <summary>Where a finding is: its line and column.</summary>
    public static readonly TextEntry HuntPosition = new("hunt.position", "{line}:{column}", kind: TextKind.Label);

    /// <summary>The heading of the results.</summary>
    public static readonly TextEntry HuntResults = new("hunt.results", "results", kind: TextKind.Label);

    /// <summary>The button that stops a running query.</summary>
    public static readonly TextEntry HuntStop = new("hunt.stop", "Stop");

    /// <summary>What the results card says while a query runs.</summary>
    public static readonly TextEntry HuntRunning = new("hunt.running", "Running the query");

    /// <summary>A run stopped by the person.</summary>
    public static readonly TextEntry HuntStopped = new("hunt.stopped", "Stopped before it finished.");

    /// <summary>Shown where the results will be, before the query has been run.</summary>
    public static readonly TextEntry HuntResultsNone = new("hunt.results.none", "Run the query to see its results.");

    /// <summary>How many rows came back.</summary>
    public static readonly TextEntry HuntResultsCount = new("hunt.results.count", "{count} row", "{count} rows");

    /// <summary>How many rows came back, and how long the service took.</summary>
    public static readonly TextEntry HuntResultsTimed = new("hunt.results.timed", "{count} row in {seconds} s", "{count} rows in {seconds} s");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry HuntCopy = new("hunt.copy", "Copy");

    /// <summary>The save button.</summary>
    public static readonly TextEntry HuntSave = new("hunt.save", "Save as CSV...");

    /// <summary>The results were copied.</summary>
    public static readonly TextEntry HuntCopied = new("hunt.copied", "Copied {count} row, with its column names.", "Copied {count} rows, with their column names.");

    /// <summary>The clipboard was busy.</summary>
    public static readonly TextEntry HuntCopyFailed = new("hunt.copy.failed", "The clipboard is busy with another program. Try again.");

    /// <summary>The results were saved.</summary>
    public static readonly TextEntry HuntSaved = new("hunt.saved", "Saved {count} row as CSV.", "Saved {count} rows as CSV.");

    /// <summary>The file could not be written.</summary>
    public static readonly TextEntry HuntSaveFailed = new("hunt.save.failed", "The file could not be written there. Choose another place.");

    /// <summary>The button that opens the picker.</summary>
    public static readonly TextEntry HuntPick = new("hunt.pick", "Open a hunt");

    /// <summary>The button that puts the query in the runbook builder as a hunt step.</summary>
    public static readonly TextEntry HuntUseInRunbook = new("hunt.use.in.runbook", "Use in a runbook");

    /// <summary>The picker's filter hint.</summary>
    public static readonly TextEntry HuntPickHint = new("hunt.pick.hint", "Type to find a hunt by name, purpose or query");

    /// <summary>The picker's keys.</summary>
    public static readonly TextEntry HuntPickKeys = new("hunt.pick.keys", "Up and Down to choose, Enter to open, Esc to close", kind: TextKind.Label);

    /// <summary>No hunts at all.</summary>
    public static readonly TextEntry HuntPickNone = new("hunt.pick.none", "No hunts yet. A team's hunts go in the settings file's hunts table, and each query you run is kept here for the session.");

    /// <summary>No hunt holds every word.</summary>
    public static readonly TextEntry HuntPickNoMatch = new("hunt.pick.no.match", "No hunt holds all of those words.");

    /// <summary>The hunts table could not be read.</summary>
    public static readonly TextEntry HuntPickProblem = new("hunt.pick.problem", "The settings file's hunts could not be read: {problem}");

    /// <summary>One of the team's hunts.</summary>
    public static readonly TextEntry HuntFromTeam = new("hunt.from.team", "Team hunt", kind: TextKind.Label);

    /// <summary>A hunt in a runbook.</summary>
    public static readonly TextEntry HuntFromRunbook = new("hunt.from.runbook", "In {runbook}", kind: TextKind.Label);

    /// <summary>A query from earlier.</summary>
    public static readonly TextEntry HuntEarlierFrom = new("hunt.earlier.from", "Earlier, {time}, {outcome}", kind: TextKind.Label);

    /// <summary>How many rows an earlier run gave.</summary>
    public static readonly TextEntry HuntEarlierRows = new("hunt.earlier.rows", "{count} row", "{count} rows", TextKind.Label);

    /// <summary>An earlier run failed.</summary>
    public static readonly TextEntry HuntEarlierFailed = new("hunt.earlier.failed", "failed", kind: TextKind.Label);

    /// <summary>An earlier run was stopped.</summary>
    public static readonly TextEntry HuntEarlierStopped = new("hunt.earlier.stopped", "stopped", kind: TextKind.Label);

    /// <summary>A query put aside by opening another.</summary>
    public static readonly TextEntry HuntEarlierPutAside = new("hunt.earlier.put.aside", "not run", kind: TextKind.Label);

    /// <summary>The find box's hint.</summary>
    public static readonly TextEntry HuntFind = new("hunt.find", "Find in the results");

    /// <summary>How many rows the find box leaves.</summary>
    public static readonly TextEntry HuntShown = new("hunt.shown", "{shown} of {count} rows shown", kind: TextKind.Label);

    /// <summary>A heading's tooltip.</summary>
    public static readonly TextEntry HuntSortTip = new("hunt.sort.tip", "Sort by this column; click again to turn it round");

    /// <summary>A cell's menu: keep only the rows holding its value.</summary>
    public static readonly TextEntry HuntShowOnly = new("hunt.show.only", "Show only rows with this value");

    /// <summary>A cell's menu: leave out the rows holding its value.</summary>
    public static readonly TextEntry HuntLeaveOutValue = new("hunt.leave.out.value", "Leave out rows with this value");

    /// <summary>A cell's menu: copy its value.</summary>
    public static readonly TextEntry HuntCopyValue = new("hunt.copy.value", "Copy value");

    /// <summary>A value copied.</summary>
    public static readonly TextEntry HuntValueCopied = new("hunt.value.copied", "Copied the value.");

    /// <summary>What a right-click on a cell does, under the results.</summary>
    public static readonly TextEntry HuntCellTip = new("hunt.cell.tip", "Right-click a value to show only its rows or leave them out: a where line is added to the query, which runs again.");

    /// <summary>The window chip for the last hour.</summary>
    public static readonly TextEntry HuntWindowHour = new("hunt.window.hour", "1h");

    /// <summary>The window chip for the last 24 hours.</summary>
    public static readonly TextEntry HuntWindowDay = new("hunt.window.day", "24h");

    /// <summary>The window chip for the last 7 days.</summary>
    public static readonly TextEntry HuntWindowWeek = new("hunt.window.week", "7d");

    /// <summary>The window chip for the last 30 days.</summary>
    public static readonly TextEntry HuntWindowMonth = new("hunt.window.month", "30d");

    /// <summary>A window chip's tooltip.</summary>
    public static readonly TextEntry HuntWindowTip = new("hunt.window.tip", "Look back over {span}");

    /// <summary>The default window chip's tooltip.</summary>
    public static readonly TextEntry HuntWindowDefaultTip = new("hunt.window.default.tip", "Look back over {span}, as Defender does when no window is given. A time filter in the query of its own still applies: the shorter one wins");

    /// <summary>The results card's button to record them in Jira.</summary>
    public static readonly TextEntry HuntRecord = new("hunt.record", "Record in Jira...");

    /// <summary>The record overlay's heading.</summary>
    public static readonly TextEntry HuntRecordHeading = new("hunt.record.heading", "Record these results in Jira");

    /// <summary>The issue field's label.</summary>
    public static readonly TextEntry HuntRecordIssue = new("hunt.record.issue", "Issue", kind: TextKind.Label);

    /// <summary>The issue field's hint.</summary>
    public static readonly TextEntry HuntRecordIssueHint = new("hunt.record.issue.hint", "SOC-1042");

    /// <summary>The comment preview's label.</summary>
    public static readonly TextEntry HuntRecordPreview = new("hunt.record.preview", "The comment, as it will be added", kind: TextKind.Label);

    /// <summary>The comment's title, before the date.</summary>
    public static readonly TextEntry HuntRecordTitle = new("hunt.record.title", "Hunt results");

    /// <summary>The comment's line saying how far back the hunt looked.</summary>
    public static readonly TextEntry HuntRecordWindow = new("hunt.record.window", "Looked back over {span}.");

    /// <summary>The comment's line before the query.</summary>
    public static readonly TextEntry HuntRecordQuery = new("hunt.record.query", "Query:");

    /// <summary>The comment's line saying how many rows the hunt gave.</summary>
    public static readonly TextEntry HuntRecordRows = new("hunt.record.rows", "{count} row.", "{count} rows.");

    /// <summary>The comment's line saying how many rows were shown, narrowed by the find box.</summary>
    public static readonly TextEntry HuntRecordRowsFound = new("hunt.record.rows.found", "{shown} rows holding \"{find}\".");

    /// <summary>A plan that adds the comment.</summary>
    public static readonly TextEntry HuntRecordWill = new("hunt.record.will", "This adds the comment to {issue} on {site}.");

    /// <summary>What adding it means.</summary>
    public static readonly TextEntry HuntRecordOnce = new("hunt.record.once", "It is sent once, and cannot be taken back here.");

    /// <summary>A plan with nothing to add.</summary>
    public static readonly TextEntry HuntRecordAlready = new("hunt.record.already", "{issue} has a comment saying exactly this already: nothing is sent.");

    /// <summary>The comment added.</summary>
    public static readonly TextEntry HuntRecorded = new("hunt.recorded", "Added the comment to {issue}.");

    /// <summary>The review button.</summary>
    public static readonly TextEntry HuntRecordReview = new("hunt.record.review", "Review");

    /// <summary>What a screen reader calls the box holding the issue's address once the comment is on it.</summary>
    public static readonly TextEntry HuntRecordLink = new("hunt.record.link", "The issue's address");

    /// <summary>The send button.</summary>
    public static readonly TextEntry HuntRecordSend = new("hunt.record.send", "Add the comment");

    /// <summary>The back button.</summary>
    public static readonly TextEntry HuntRecordBack = new("hunt.record.back", "Change the issue");

    /// <summary>The close button.</summary>
    public static readonly TextEntry HuntRecordClose = new("hunt.record.close", "Close");

    /// <summary>Said while the issue's comments are read or the comment is sent.</summary>
    public static readonly TextEntry HuntRecordReading = new("hunt.record.reading", "Reading the issue's comments...");
}
