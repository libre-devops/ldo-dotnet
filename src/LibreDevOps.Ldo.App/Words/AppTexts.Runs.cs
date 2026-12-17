using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the runbook page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name in the list of pages.</summary>
    public static readonly TextEntry RunsName = new("runs.name", "Daily checks");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry RunsPrompt = new("runs.prompt", "$ ldo run {id}", kind: TextKind.Decoration);

    /// <summary>The button that runs the whole runbook.</summary>
    public static readonly TextEntry RunsRun = new("runs.run", "Run {name}");

    /// <summary>The button that runs what did not finish.</summary>
    public static readonly TextEntry RunsAgain = new("runs.again", "Run again from this step");

    /// <summary>The heading of the diagram.</summary>
    public static readonly TextEntry RunsDiagram = new("runs.diagram", "workflow", kind: TextKind.Label);

    /// <summary>A step that has not started.</summary>
    public static readonly TextEntry RunsStateWaiting = new("runs.state.waiting", "Waiting");

    /// <summary>A step that is running.</summary>
    public static readonly TextEntry RunsStateRunning = new("runs.state.running", "Running");

    /// <summary>A step that succeeded.</summary>
    public static readonly TextEntry RunsStateSucceeded = new("runs.state.succeeded", "Done");

    /// <summary>A step that failed.</summary>
    public static readonly TextEntry RunsStateFailed = new("runs.state.failed", "Failed");

    /// <summary>A step that was skipped.</summary>
    public static readonly TextEntry RunsStateSkipped = new("runs.state.skipped", "Skipped");

    /// <summary>A step's state: stopped by the person part way.</summary>
    public static readonly TextEntry RunsStateStopped = new("runs.state.stopped", "Stopped");

    /// <summary>The line under a step that succeeded.</summary>
    public static readonly TextEntry RunsLineSucceeded = new("runs.line.succeeded", "Done in {seconds} s");

    /// <summary>A step's line once it has done its part and found something to look at.</summary>
    public static readonly TextEntry RunsLineAttention = new("runs.line.attention", "Needs a look, {seconds} s");

    /// <summary>The line under a step that failed.</summary>
    public static readonly TextEntry RunsLineFailed = new("runs.line.failed", "Failed after {seconds} s");

    /// <summary>The kind of step that checks a sign-in.</summary>
    public static readonly TextEntry RunsKindSignIn = new("runs.kind.signin", "Sign-in");

    /// <summary>The kind of step that activates a role.</summary>
    public static readonly TextEntry RunsKindElevate = new("runs.kind.elevate", "PIM");

    /// <summary>The kind of a step that reads and weighs what it finds: a hunt, the incidents, the alerts, the devices, what ends soon.</summary>
    public static readonly TextEntry RunsKindQuery = new("runs.kind.query", "Check");

    /// <summary>The kind of step that records findings.</summary>
    public static readonly TextEntry RunsKindRecord = new("runs.kind.record", "Record");

    /// <summary>A network step's kind.</summary>
    public static readonly TextEntry RunsKindNetwork = new("runs.kind.network", "Network");

    /// <summary>A posture step's kind.</summary>
    public static readonly TextEntry RunsKindPosture = new("runs.kind.posture", "Posture");

    /// <summary>What a step that has not run has to show.</summary>
    public static readonly TextEntry RunsWhyWaiting = new("runs.why.waiting", "This step has not run yet.");

    /// <summary>What a running step has to show.</summary>
    public static readonly TextEntry RunsWhyRunning = new("runs.why.running", "Running now.");

    /// <summary>Why a step was skipped.</summary>
    public static readonly TextEntry RunsWhySkipped = new("runs.why.skipped", "Skipped, because a step before it did not finish. Nothing was sent.");

    /// <summary>Why a step stopped part way.</summary>
    public static readonly TextEntry RunsWhyStopped = new("runs.why.stopped", "Stopped by you before it finished. Run again to finish it: what is done is kept.");

    /// <summary>The button that stops a run.</summary>
    public static readonly TextEntry RunsStop = new("runs.stop", "Stop");

    /// <summary>The run's summary once the person stopped it.</summary>
    public static readonly TextEntry RunsSummaryHalted = new("runs.summary.halted", "Stopped: {done} of {count} steps done. Run again to finish the rest: what is done is kept.");

    /// <summary>A kept run that the person stopped.</summary>
    public static readonly TextEntry RunsHistoryStopped = new("runs.history.stopped", "stopped");

    /// <summary>A kept run's badge when steps found something to look at.</summary>
    public static readonly TextEntry RunsHistoryLook = new("runs.history.look", "{looks} to look at");

    /// <summary>A step stopped with an error that is not one of the app's own.</summary>
    public static readonly TextEntry RunsCrashed = new("runs.crashed", "This step stopped with an error the app did not expect ({error}).");

    /// <summary>What to do about a step that stopped unexpectedly.</summary>
    public static readonly TextEntry RunsCrashedHint = new("runs.crashed.hint", "The other steps are not affected. Run again from this step; if it stops again, report it.");

    /// <summary>The label over what a runbook asks for before it runs.</summary>
    public static readonly TextEntry RunsInputs = new("runs.inputs", "asks for", kind: TextKind.Label);

    /// <summary>Said under what a runbook asks for, before it runs.</summary>
    public static readonly TextEntry RunsInputsTip = new("runs.inputs.tip", "Its hunts are given these by name. Run waits until each is filled in as it should be.");

    /// <summary>One thing a runbook asks for, as a screen reader says it.</summary>
    public static readonly TextEntry RunsInputSpoken = new("runs.input.spoken", "{name}, {kind}");

    /// <summary>What a runbook asks for that may be left empty.</summary>
    public static readonly TextEntry RunsInputOptional = new("runs.input.optional", "{kind}, optional");

    /// <summary>A device a runbook asks for.</summary>
    public static readonly TextEntry RunsInputDevice = new("runs.input.device", "Device");

    /// <summary>A user a runbook asks for.</summary>
    public static readonly TextEntry RunsInputUser = new("runs.input.user", "User");

    /// <summary>An IP address a runbook asks for.</summary>
    public static readonly TextEntry RunsInputIp = new("runs.input.ip", "IP address");

    /// <summary>An incident a runbook asks for.</summary>
    public static readonly TextEntry RunsInputIncident = new("runs.input.incident", "Incident");

    /// <summary>A file hash a runbook asks for.</summary>
    public static readonly TextEntry RunsInputHash = new("runs.input.hash", "File hash");

    /// <summary>Some text a runbook asks for.</summary>
    public static readonly TextEntry RunsInputText = new("runs.input.text", "Text");

    /// <summary>What goes in a device field.</summary>
    public static readonly TextEntry RunsInputDeviceHint = new("runs.input.device.hint", "A device name, such as lt-con-0142");

    /// <summary>What goes in a user field.</summary>
    public static readonly TextEntry RunsInputUserHint = new("runs.input.user.hint", "A sign-in name, such as a.fraser@contoso.example");

    /// <summary>What goes in an IP address field.</summary>
    public static readonly TextEntry RunsInputIpHint = new("runs.input.ip.hint", "An IPv4 or IPv6 address, such as 203.0.113.42");

    /// <summary>What goes in an incident field.</summary>
    public static readonly TextEntry RunsInputIncidentHint = new("runs.input.incident.hint", "An incident number, such as 4127");

    /// <summary>What goes in a file hash field.</summary>
    public static readonly TextEntry RunsInputHashHint = new("runs.input.hash.hint", "An MD5, SHA-1 or SHA-256 hash");

    /// <summary>What goes in a text field.</summary>
    public static readonly TextEntry RunsInputTextHint = new("runs.input.text.hint", "Up to 256 letters, on one line");

    /// <summary>Said when a device field holds something else.</summary>
    public static readonly TextEntry RunsInputDeviceProblem = new("runs.input.device.problem", "A device name is letters, digits and hyphens, with dots between parts.");

    /// <summary>Said when a user field holds something else.</summary>
    public static readonly TextEntry RunsInputUserProblem = new("runs.input.user.problem", "A sign-in name is name@domain, or an account name alone, with no spaces.");

    /// <summary>Said when an IP address field holds something else.</summary>
    public static readonly TextEntry RunsInputIpProblem = new("runs.input.ip.problem", "That is not an IPv4 or IPv6 address.");

    /// <summary>Said when an incident field holds something else.</summary>
    public static readonly TextEntry RunsInputIncidentProblem = new("runs.input.incident.problem", "An incident number is digits alone.");

    /// <summary>Said when a file hash field holds something else.</summary>
    public static readonly TextEntry RunsInputHashProblem = new("runs.input.hash.problem", "A hash is 32, 40 or 64 hex digits (MD5, SHA-1 or SHA-256).");

    /// <summary>Said when a text field holds something it cannot.</summary>
    public static readonly TextEntry RunsInputTextProblem = new("runs.input.text.problem", "Up to 256 letters, on one line.");

    /// <summary>The run's summary while it waits for what it asks for.</summary>
    public static readonly TextEntry RunsSummaryWaitsForInputs = new("runs.summary.inputs", "Fill in what it asks for to run it.");

    /// <summary>The run's summary before any run.</summary>
    public static readonly TextEntry RunsSummaryIdle = new("runs.summary.idle", "Not run yet.");

    /// <summary>The run's summary while it runs.</summary>
    public static readonly TextEntry RunsSummaryRunning = new("runs.summary.running", "Running: {done} of {count} steps done.");

    /// <summary>The run's summary when every step succeeded.</summary>
    public static readonly TextEntry RunsSummaryDone = new("runs.summary.done", "All {count} steps done in {seconds} s.");

    /// <summary>The summary once every step has done its part, some finding something to look at.</summary>
    public static readonly TextEntry RunsSummaryDoneLook = new("runs.summary.done.look", "All {count} steps done in {seconds} s, with {looks} to look at.");

    /// <summary>The run's summary when a step did not finish.</summary>
    /// <summary>The note in the corner when a run ends while its page is not on show.</summary>
    public static readonly TextEntry RunsToast = new("runs.toast", "{name}: {summary}");

    /// <summary>The summary when a run was stopped.</summary>
    public static readonly TextEntry RunsSummaryStopped = new("runs.summary.stopped", "{done} of {count} steps done. Put right what failed, then run again from that step: the rest is kept.");

    /// <summary>The run's summary before any run this session, when the last kept run was today.</summary>
    public static readonly TextEntry RunsSummaryToday = new("runs.summary.today", "Ran today at {time}: {done} of {count} steps done.");

    /// <summary>The run's summary before any run this session, when the last kept run was before today.</summary>
    public static readonly TextEntry RunsSummaryNotToday = new("runs.summary.earlier", "Not run today. Last run {when}: {done} of {count} steps done.");

    /// <summary>Heading of the list of kept runs.</summary>
    public static readonly TextEntry RunsHistory = new("runs.history", "last runs", kind: TextKind.Label);

    /// <summary>The list of kept runs, empty.</summary>
    public static readonly TextEntry RunsHistoryNone = new("runs.history.none", "No runs kept yet. Each run is kept on this computer, the last 30 of them.");

    /// <summary>A run could not be kept.</summary>
    public static readonly TextEntry RunsHistoryNotKept = new("runs.history.unkept", "This run could not be kept in the history: {problem}");

    /// <summary>When a kept run started, today.</summary>
    public static readonly TextEntry RunsWhenToday = new("runs.when.today", "today {time}");

    /// <summary>When a kept run started, yesterday.</summary>
    public static readonly TextEntry RunsWhenYesterday = new("runs.when.yesterday", "yesterday {time}");

    /// <summary>When a kept run started, before yesterday.</summary>
    public static readonly TextEntry RunsWhenDate = new("runs.when.date", "{date} {time}");

    /// <summary>A kept run in which every step succeeded.</summary>
    public static readonly TextEntry RunsHistoryAllDone = new("runs.history.done", "All {count} steps done");

    /// <summary>A kept run in which some step did not succeed.</summary>
    public static readonly TextEntry RunsHistorySomeDone = new("runs.history.partial", "{done} of {count} steps done");

    /// <summary>How long a kept run took, and whether it ran again what was left over.</summary>
    public static readonly TextEntry RunsHistoryTook = new("runs.history.took", "{seconds} s");

    /// <summary>A kept run that ran again only what was left over.</summary>
    public static readonly TextEntry RunsHistoryAgain = new("runs.history.again", "run again");

    /// <summary>A step that failed in a kept run, and why.</summary>
    public static readonly TextEntry RunsHistoryFailed = new("runs.history.failed", "{step} failed: {problem}");

    /// <summary>Heading in a step's detail: its purpose.</summary>
    public static readonly TextEntry RunsDetailPurpose = new("runs.detail.purpose", "what this step does", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what it will send.</summary>
    public static readonly TextEntry RunsDetailPlan = new("runs.detail.plan", "what it sends", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what came back.</summary>
    public static readonly TextEntry RunsDetailResult = new("runs.detail.result", "what came back", kind: TextKind.Label);

    /// <summary>A step's state once the person has turned it off.</summary>
    public static readonly TextEntry RunsStateTurnedOff = new("runs.state.off", "Turned off");

    /// <summary>Why a turned-off step was not run.</summary>
    public static readonly TextEntry RunsWhyTurnedOff = new("runs.why.off", "Turned off on this computer, so a run passes over it, and the steps after it run with the access you already have. The team's runbook is not changed.");

    /// <summary>A step's state when what it runs only if was not so.</summary>
    public static readonly TextEntry RunsStateNotNeeded = new("runs.state.not.needed", "Not needed");

    /// <summary>Why a step was not needed.</summary>
    public static readonly TextEntry RunsWhyNotNeeded = new("runs.why.not.needed", "Not needed this time: it runs only if {condition}. The steps after it ran as if it had done its part.");

    /// <summary>The label of what a step runs only if.</summary>
    public static readonly TextEntry RunsOnlyIf = new("runs.only.if", "only if", kind: TextKind.Label);

    /// <summary>A condition: the step asked about found rows.</summary>
    public static readonly TextEntry RunsOnlyIfFoundSome = new("runs.only.if.found.some", "{step} found some");

    /// <summary>A condition: the step asked about found no rows.</summary>
    public static readonly TextEntry RunsOnlyIfFoundNone = new("runs.only.if.found.none", "{step} found none");

    /// <summary>A condition: the step asked about found something to look at.</summary>
    public static readonly TextEntry RunsOnlyIfNeedsLook = new("runs.only.if.needs.look", "{step} needs a look");

    /// <summary>A condition: the step asked about found nothing to look at.</summary>
    public static readonly TextEntry RunsOnlyIfLooksFine = new("runs.only.if.looks.fine", "{step} looks fine");

    /// <summary>The summary's clause for steps not needed.</summary>
    public static readonly TextEntry RunsSummaryNotNeeded = new("runs.summary.not.needed", "{count} not needed.");

    /// <summary>A kept run's badge when steps were not needed.</summary>
    public static readonly TextEntry RunsHistoryNotNeeded = new("runs.history.not.needed", "{count} not needed");

    /// <summary>The button that copies what a step found as a table.</summary>
    public static readonly TextEntry RunsCopyTable = new("runs.copy.table", "Copy table");

    /// <summary>Said once a step's table is on the clipboard.</summary>
    public static readonly TextEntry RunsTableCopied = new("runs.table.copied", "Copied {count} row, with its column names.", "Copied {count} rows, with their column names.");

    /// <summary>Said when the clipboard could not take a step's table.</summary>
    public static readonly TextEntry RunsTableCopyFailed = new("runs.table.copy.failed", "The clipboard is busy with another program. Try again.");

    /// <summary>The button that copies a run's report.</summary>
    public static readonly TextEntry RunsCopyReport = new("runs.copy.report", "Copy report");

    /// <summary>The button that saves a run's report as a file.</summary>
    public static readonly TextEntry RunsSaveReport = new("runs.save.report", "Save report");

    /// <summary>Said once a run's report is on the clipboard.</summary>
    public static readonly TextEntry RunsReportCopied = new("runs.report.copied", "Copied the run's report as Markdown, to paste into a ticket, a chat or a handover note.");

    /// <summary>Said once a run's report is saved.</summary>
    public static readonly TextEntry RunsReportSaved = new("runs.report.saved", "Saved the run's report as Markdown.");

    /// <summary>Said when a run's report could not be written where the person chose.</summary>
    public static readonly TextEntry RunsReportSaveFailed = new("runs.report.save.failed", "The file could not be written there. Choose another place.");

    /// <summary>A run's report: when the run began and how long it took.</summary>
    public static readonly TextEntry RunsReportWhen = new("runs.report.when", "Run at {when}, taking {seconds} s.");

    /// <summary>A run's report: the heading over the steps' names.</summary>
    public static readonly TextEntry RunsReportStep = new("runs.report.step", "Step");

    /// <summary>A run's report: the heading over how each step went.</summary>
    public static readonly TextEntry RunsReportHow = new("runs.report.how", "How it went");

    /// <summary>A run's report: the heading over what each step found.</summary>
    public static readonly TextEntry RunsReportFound = new("runs.report.found", "What came back");

    /// <summary>A run's report: under a step's table, when it holds only the first rows.</summary>
    public static readonly TextEntry RunsReportRowsShown = new("runs.report.rows.shown", "The first {shown} of {count} rows.");

    /// <summary>Under a step's table, when it shows only the first rows.</summary>
    public static readonly TextEntry RunsRowsShown = new("runs.rows.shown", "The first {shown} of {count} rows. Copy table copies them all.");

    /// <summary>The button that opens a hunt step's query on the Hunting page.</summary>
    public static readonly TextEntry RunsOpenInHunting = new("runs.open.hunting", "Open in Hunting");

    /// <summary>A button that opens the page showing what a check read, to act on it.</summary>
    public static readonly TextEntry RunsOpenPage = new("runs.open.page", "Open {page}");

    /// <summary>The button and menu item that turn a step off.</summary>
    public static readonly TextEntry RunsTurnOff = new("runs.turn.off", "Turn off here");

    /// <summary>The button and menu item that turn a step back on.</summary>
    public static readonly TextEntry RunsTurnOn = new("runs.turn.on", "Turn back on");

    /// <summary>The summary's clause for steps turned off.</summary>
    public static readonly TextEntry RunsSummaryOff = new("runs.summary.off", "{off} turned off here.");

    /// <summary>A kept run's badge when steps were turned off.</summary>
    public static readonly TextEntry RunsHistoryOff = new("runs.history.off", "{off} turned off");

    /// <summary>Said when the steps turned off could not be kept for next time.</summary>
    public static readonly TextEntry RunsOffNotKept = new("runs.off.unkept", "{step} is turned off for now, but that could not be kept on this computer for next time.");

    /// <summary>Said when a step is turned off.</summary>
    public static readonly TextEntry RunsTurnedOff = new("runs.turned.off", "{step} is turned off on this computer. Runs pass over it; the team's runbook is not changed.");

    /// <summary>Said when a step is turned back on.</summary>
    public static readonly TextEntry RunsTurnedOn = new("runs.turned.on", "{step} is turned back on.");

    /// <summary>Why a runbook waits for a person at the start of a shift: it changes something.</summary>
    public static readonly TextEntry ShiftWaitsForChanges = new("runs.shift.waits.changes", "changes something (a PIM role, a Jira comment or issue)");

    /// <summary>Why a runbook waits for a person at the start of a shift: it asks for something.</summary>
    public static readonly TextEntry ShiftWaitsForInputs = new("runs.shift.waits.inputs", "asks for something at Run");

    /// <summary>The note when the shift start's runbook runs by itself.</summary>
    public static readonly TextEntry ShiftRunning = new("runs.shift.running", "Shift start: running {name}.");

    /// <summary>The note when the shift start's runbook waits for the person.</summary>
    public static readonly TextEntry ShiftReady = new("runs.shift.ready", "Shift start: {name} is ready. It {why}, so it waits for you to press Run on its page.");

    /// <summary>The note when the shift start's runbook is gone.</summary>
    public static readonly TextEntry ShiftGone = new("runs.shift.gone", "Shift start: its runbook is no longer here. Choose another in Settings.");
}
