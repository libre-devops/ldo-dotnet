using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the runbook page.</summary>
public static partial class AppTexts
{
    /// <summary>The name of the page shown when the settings file's runbooks can't be used.</summary>
    public static readonly TextEntry RunsName = new("runs.name", "Team runbooks");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry RunsPrompt = new("runs.prompt", "$ ldo run {id}", kind: TextKind.Decoration);

    /// <summary>The button that runs the whole runbook.</summary>
    public static readonly TextEntry RunsRun = new("runs.run", "Run {name}");

    /// <summary>The button that runs what did not finish: every step that failed or was cancelled, and the steps skipped behind them.</summary>
    public static readonly TextEntry RunsAgain = new("runs.again", "Re-run failed steps");

    /// <summary>The button that previews the runbook: every read runs, and each step that changes something only shows what it would send.</summary>
    public static readonly TextEntry RunsPreview = new("runs.preview", "Preview");

    /// <summary>What Preview does, as its tooltip says.</summary>
    public static readonly TextEntry RunsPreviewTip = new("runs.preview.tip", "Runs every read and shows what each change would send, without sending it.");

    /// <summary>The heading of the diagram.</summary>
    public static readonly TextEntry RunsDiagram = new("runs.diagram", "workflow", kind: TextKind.Label);

    /// <summary>A step that has not started.</summary>
    public static readonly TextEntry RunsStateWaiting = new("runs.state.waiting", "Pending");

    /// <summary>A step that is running.</summary>
    public static readonly TextEntry RunsStateRunning = new("runs.state.running", "Running");

    /// <summary>A step that succeeded.</summary>
    public static readonly TextEntry RunsStateSucceeded = new("runs.state.succeeded", "Succeeded");

    /// <summary>A step that failed.</summary>
    public static readonly TextEntry RunsStateFailed = new("runs.state.failed", "Failed");

    /// <summary>A step that was skipped.</summary>
    public static readonly TextEntry RunsStateSkipped = new("runs.state.skipped", "Skipped");

    /// <summary>A step's state: stopped by the person part way.</summary>
    public static readonly TextEntry RunsStateStopped = new("runs.state.stopped", "Cancelled");

    /// <summary>A step's state once a preview planned its change and sent nothing.</summary>
    public static readonly TextEntry RunsStatePlanned = new("runs.state.planned", "Preview");

    /// <summary>The line under a step whose change a preview planned and didn't send.</summary>
    public static readonly TextEntry RunsLinePlanned = new("runs.line.planned", "Preview, not sent");

    /// <summary>The line under a step whose change a preview planned, with something to look at.</summary>
    public static readonly TextEntry RunsLinePlannedAttention = new("runs.line.planned.attention", "Preview, warning");

    /// <summary>The line under a manual check in a preview, which asks nothing.</summary>
    public static readonly TextEntry RunsLinePlannedAsk = new("runs.line.planned.ask", "Preview, not asked");

    /// <summary>A manual check's state while it waits for the person's answer.</summary>
    public static readonly TextEntry RunsStateAsking = new("runs.state.asking", "Action required");

    /// <summary>The line under a step that succeeded.</summary>
    public static readonly TextEntry RunsLineSucceeded = new("runs.line.succeeded", "Succeeded in {seconds} s");

    /// <summary>A step's line once it has done its part and found something to look at.</summary>
    public static readonly TextEntry RunsLineAttention = new("runs.line.attention", "Warning after {seconds} s");

    /// <summary>The line under a step that failed.</summary>
    public static readonly TextEntry RunsLineFailed = new("runs.line.failed", "Failed after {seconds} s");

    /// <summary>The line under a manual check answered Done.</summary>
    public static readonly TextEntry RunsLineDone = new("runs.line.done", "Done");

    /// <summary>The line under a manual check answered Found something.</summary>
    public static readonly TextEntry RunsLineFound = new("runs.line.found", "Found something");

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

    /// <summary>A manual check's kind.</summary>
    public static readonly TextEntry RunsKindManual = new("runs.kind.manual", "Manual");

    /// <summary>What a step that has not run has to show.</summary>
    public static readonly TextEntry RunsWhyWaiting = new("runs.why.waiting", "This step hasn't run yet.");

    /// <summary>What a running step has to show.</summary>
    public static readonly TextEntry RunsWhyRunning = new("runs.why.running", "Running.");

    /// <summary>What a manual check waiting for its answer has to show.</summary>
    public static readonly TextEntry RunsWhyAsking = new("runs.why.asking", "Follow the instructions, then select Done, Found something or Skip.");

    /// <summary>Why a step was skipped.</summary>
    public static readonly TextEntry RunsWhySkipped = new("runs.why.skipped", "Skipped because an earlier step didn't succeed. No requests were sent.");

    /// <summary>Why a step stopped part way.</summary>
    public static readonly TextEntry RunsWhyStopped = new("runs.why.stopped", "Cancelled before it finished. Select Re-run failed steps to finish the run; completed steps are kept.");

    /// <summary>Why a step stopped part way through a preview, which offers no re-run.</summary>
    public static readonly TextEntry RunsWhyStoppedPreview = new("runs.why.stopped.preview", "Cancelled before it finished.");

    /// <summary>The button that stops a run.</summary>
    public static readonly TextEntry RunsStop = new("runs.stop", "Cancel run");

    /// <summary>The button that stops a preview.</summary>
    public static readonly TextEntry RunsStopPreview = new("runs.stop.preview", "Cancel preview");

    /// <summary>Said first in a preview's summary, and at the top of its report.</summary>
    public static readonly TextEntry RunsSummaryPreview = new("runs.summary.preview", "Preview: nothing was sent.");

    /// <summary>A preview's summary while it runs.</summary>
    public static readonly TextEntry RunsSummaryPreviewing = new("runs.summary.previewing", "Preview: {done} of {count} step complete.", "Preview: {done} of {count} steps complete.");

    /// <summary>The heading over what a preview shows a step would send, such as a comment: {label} names it.</summary>
    public static readonly TextEntry RunsDetailDraft = new("runs.detail.draft", "{label} (not sent)", kind: TextKind.Label);

    /// <summary>What to do about a step in a preview that needs a sign-in, in place of the run's advice to re-run.</summary>
    public static readonly TextEntry RunsPreviewSignInHint = new("runs.preview.sign.in.hint", "Sign in from the header, then select Preview again.");

    /// <summary>What to do about a Jira step in a preview with no API token, in place of the run's advice to re-run.</summary>
    public static readonly TextEntry RunsPreviewTokenHint = new("runs.preview.token.hint", "Add an API token on the Jira page, then select Preview again.");

    /// <summary>The run's summary once the person stopped it.</summary>
    public static readonly TextEntry RunsSummaryHalted = new("runs.summary.halted", "Cancelled: {done} of {count} step succeeded.", "Cancelled: {done} of {count} steps succeeded.");

    /// <summary>Said after a run's summary when the person stopped it: what to do.</summary>
    public static readonly TextEntry RunsSummaryFinish = new("runs.summary.finish", "Select Re-run failed steps to finish the run; completed steps are kept.");

    /// <summary>Said after a run's summary when a step failed: what to do.</summary>
    public static readonly TextEntry RunsSummaryFix = new("runs.summary.fix", "Fix the failed step, then select Re-run failed steps; completed steps are kept.");

    /// <summary>Said after a run's summary in place of what to do, when the inputs now differ from those the run was given.</summary>
    public static readonly TextEntry RunsSummaryInputsChanged = new("runs.summary.inputs.changed", "Re-run isn't available: the inputs changed since this run. Select Run to use the new values.");

    /// <summary>Said after a run's summary in place of what to do, when the run started on an earlier day.</summary>
    public static readonly TextEntry RunsSummaryEarlierDay = new("runs.summary.earlier.day", "Re-run isn't available: this run started {when}. Select Run to start a new run.");

    /// <summary>The run's summary when every step was disabled or skipped by its condition.</summary>
    public static readonly TextEntry RunsSummaryNoneRan = new("runs.summary.none.ran", "No steps ran.");

    /// <summary>A kept run that the person stopped.</summary>
    public static readonly TextEntry RunsHistoryStopped = new("runs.history.stopped", "cancelled");

    /// <summary>A kept run's badge when steps found something to look at.</summary>
    public static readonly TextEntry RunsHistoryLook = new("runs.history.look", "{looks} with warnings");

    /// <summary>A step stopped with an error that is not one of the app's own.</summary>
    public static readonly TextEntry RunsCrashed = new("runs.crashed", "This step failed with an unexpected error ({error}).");

    /// <summary>What to do about a step that stopped unexpectedly.</summary>
    public static readonly TextEntry RunsCrashedHint = new("runs.crashed.hint", "Other steps aren't affected. Select Re-run failed steps, and report a bug if it fails again.");

    /// <summary>What to do about a step that stopped unexpectedly in a preview, which offers no re-run.</summary>
    public static readonly TextEntry RunsCrashedHintPreview = new("runs.crashed.hint.preview", "Other steps aren't affected. Report a bug if it fails again.");

    /// <summary>The label over what a runbook asks for before it runs.</summary>
    public static readonly TextEntry RunsInputs = new("runs.inputs", "inputs", kind: TextKind.Label);

    /// <summary>Said under what a runbook asks for, before it runs.</summary>
    public static readonly TextEntry RunsInputsTip = new("runs.inputs.tip", "Steps in this runbook use these by name. Run is available once each required input is valid.");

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

    /// <summary>A note a runbook asks for: several lines of the person's own words.</summary>
    public static readonly TextEntry RunsInputNote = new("runs.input.note", "Note");

    /// <summary>What goes in a device field.</summary>
    public static readonly TextEntry RunsInputDeviceHint = new("runs.input.device.hint", "lt-con-0142");

    /// <summary>What goes in a user field.</summary>
    public static readonly TextEntry RunsInputUserHint = new("runs.input.user.hint", "a.fraser@contoso.example");

    /// <summary>What goes in an IP address field.</summary>
    public static readonly TextEntry RunsInputIpHint = new("runs.input.ip.hint", "203.0.113.42");

    /// <summary>What goes in an incident field.</summary>
    public static readonly TextEntry RunsInputIncidentHint = new("runs.input.incident.hint", "4127");

    /// <summary>What goes in a file hash field.</summary>
    public static readonly TextEntry RunsInputHashHint = new("runs.input.hash.hint", "MD5, SHA-1 or SHA-256 hash");

    /// <summary>What goes in a text field.</summary>
    public static readonly TextEntry RunsInputTextHint = new("runs.input.text.hint", "Up to 256 characters");

    /// <summary>What goes in a note field.</summary>
    public static readonly TextEntry RunsInputNoteHint = new("runs.input.note.hint", "Up to 4,000 characters, on several lines");

    /// <summary>Said when a device field holds something else.</summary>
    public static readonly TextEntry RunsInputDeviceProblem = new("runs.input.device.problem", "Enter a valid device name: letters, digits, hyphens and dots.");

    /// <summary>Said when a user field holds something else.</summary>
    public static readonly TextEntry RunsInputUserProblem = new("runs.input.user.problem", "Enter a UPN (name@domain) or an account name, with no spaces.");

    /// <summary>Said when an IP address field holds something else.</summary>
    public static readonly TextEntry RunsInputIpProblem = new("runs.input.ip.problem", "Enter a valid IPv4 or IPv6 address.");

    /// <summary>Said when an incident field holds something else.</summary>
    public static readonly TextEntry RunsInputIncidentProblem = new("runs.input.incident.problem", "Enter an incident ID (digits only).");

    /// <summary>Said when a file hash field holds something else.</summary>
    public static readonly TextEntry RunsInputHashProblem = new("runs.input.hash.problem", "Enter an MD5, SHA-1 or SHA-256 hash (32, 40 or 64 hex characters).");

    /// <summary>Said when a text field holds something it cannot.</summary>
    public static readonly TextEntry RunsInputTextProblem = new("runs.input.text.problem", "Enter up to 256 characters on a single line.");

    /// <summary>Said when a note field holds something it cannot.</summary>
    public static readonly TextEntry RunsInputNoteProblem = new("runs.input.note.problem", "Enter up to 4,000 characters of plain text.");

    /// <summary>The run's summary while it waits for what it asks for.</summary>
    public static readonly TextEntry RunsSummaryWaitsForInputs = new("runs.summary.inputs", "Enter the required inputs to run.");

    /// <summary>The run's summary before any run.</summary>
    public static readonly TextEntry RunsSummaryIdle = new("runs.summary.idle", "Not run yet.");

    /// <summary>The run's summary while it runs.</summary>
    public static readonly TextEntry RunsSummaryRunning = new("runs.summary.running", "Running: {done} of {count} step complete.", "Running: {done} of {count} steps complete.");

    /// <summary>The run's summary's clause while manual checks wait for their answers.</summary>
    public static readonly TextEntry RunsSummaryAsking = new("runs.summary.asking", "Action required: {steps}.");

    /// <summary>The note in the corner when a manual check waits for its answer while its page is not on show.</summary>
    public static readonly TextEntry RunsAskToast = new("runs.ask.toast", "{name}: {step} requires action.");

    /// <summary>The run's summary when every step succeeded.</summary>
    public static readonly TextEntry RunsSummaryDone = new("runs.summary.done", "{count} step succeeded in {seconds} s.", "All {count} steps succeeded in {seconds} s.");

    /// <summary>The summary once every step has done its part, some finding something to look at.</summary>
    public static readonly TextEntry RunsSummaryDoneLook = new("runs.summary.done.look", "{count} step succeeded in {seconds} s, with warnings.", "All {count} steps succeeded in {seconds} s, {looks} with warnings.");

    /// <summary>The note in the corner when a run ends while its page is not on show.</summary>
    public static readonly TextEntry RunsToast = new("runs.toast", "{name}: {summary}");

    /// <summary>The run's summary when a step did not succeed.</summary>
    public static readonly TextEntry RunsSummaryStopped = new("runs.summary.stopped", "{done} of {count} step succeeded.", "{done} of {count} steps succeeded.");

    /// <summary>The run's summary before any run this session, when the last kept run was today.</summary>
    public static readonly TextEntry RunsSummaryToday = new("runs.summary.today", "Last run today at {time}: {done} of {count} step succeeded.", "Last run today at {time}: {done} of {count} steps succeeded.");

    /// <summary>The run's summary before any run this session, when the last kept run was before today.</summary>
    public static readonly TextEntry RunsSummaryNotToday = new("runs.summary.earlier", "Not run today. Last run {when}: {done} of {count} step succeeded.", "Not run today. Last run {when}: {done} of {count} steps succeeded.");

    /// <summary>Heading of the list of kept runs.</summary>
    public static readonly TextEntry RunsHistory = new("runs.history", "run history", kind: TextKind.Label);

    /// <summary>The list of kept runs, empty.</summary>
    public static readonly TextEntry RunsHistoryNone = new("runs.history.none", "No run history. The last 30 runs are kept on this device.");

    /// <summary>A run could not be kept.</summary>
    public static readonly TextEntry RunsHistoryNotKept = new("runs.history.unkept", "Couldn't save this run to the history: {problem}");

    /// <summary>When a kept run started, today.</summary>
    public static readonly TextEntry RunsWhenToday = new("runs.when.today", "today {time}");

    /// <summary>When a kept run started, yesterday.</summary>
    public static readonly TextEntry RunsWhenYesterday = new("runs.when.yesterday", "yesterday {time}");

    /// <summary>When a kept run started, before yesterday.</summary>
    public static readonly TextEntry RunsWhenDate = new("runs.when.date", "{date} {time}");

    /// <summary>A kept run in which every step succeeded.</summary>
    public static readonly TextEntry RunsHistoryAllDone = new("runs.history.done", "{count} step succeeded", "All {count} steps succeeded");

    /// <summary>A kept run in which some step did not succeed.</summary>
    public static readonly TextEntry RunsHistorySomeDone = new("runs.history.partial", "{done} of {count} step succeeded", "{done} of {count} steps succeeded");

    /// <summary>A kept run in which every step was disabled or skipped by its condition.</summary>
    public static readonly TextEntry RunsHistoryNoneRan = new("runs.history.none.ran", "No steps ran");

    /// <summary>How long a kept run took, and whether it ran again what was left over.</summary>
    public static readonly TextEntry RunsHistoryTook = new("runs.history.took", "{seconds} s");

    /// <summary>A kept run that ran again only what was left over.</summary>
    public static readonly TextEntry RunsHistoryAgain = new("runs.history.again", "re-run");

    /// <summary>A step that failed in a kept run, and why.</summary>
    public static readonly TextEntry RunsHistoryFailed = new("runs.history.failed", "{step} failed: {problem}");

    /// <summary>Heading in a step's detail: its purpose.</summary>
    public static readonly TextEntry RunsDetailPurpose = new("runs.detail.purpose", "description", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what it will send.</summary>
    public static readonly TextEntry RunsDetailPlan = new("runs.detail.plan", "request", kind: TextKind.Label);

    /// <summary>Heading in a step's detail: what came back.</summary>
    public static readonly TextEntry RunsDetailResult = new("runs.detail.result", "result", kind: TextKind.Label);

    /// <summary>Heading in a manual check's detail: what to do.</summary>
    public static readonly TextEntry RunsDetailInstructions = new("runs.detail.instructions", "instructions", kind: TextKind.Label);

    /// <summary>A manual check's link, as its fact names it.</summary>
    public static readonly TextEntry RunsManualLink = new("runs.manual.link", "Link", kind: TextKind.Label);

    /// <summary>What a manual check's link opens, for its button: Open link.</summary>
    public static readonly TextEntry RunsManualLinkName = new("runs.manual.link.name", "link");

    /// <summary>Label: the person's note on a manual check.</summary>
    public static readonly TextEntry RunsManualNote = new("runs.manual.note", "Note", kind: TextKind.Label);

    /// <summary>The placeholder in a manual check's note: an example.</summary>
    public static readonly TextEntry RunsManualNoteHint = new("runs.manual.note.hint", "2 reports, both spam.");

    /// <summary>What a manual check's note is for.</summary>
    public static readonly TextEntry RunsManualNoteTip = new("runs.manual.note.tip", "Required for Found something, and added to the run report and the Jira record.");

    /// <summary>The button that answers a manual check: done.</summary>
    public static readonly TextEntry RunsManualDone = new("runs.manual.done", "Done");

    /// <summary>What Done does.</summary>
    public static readonly TextEntry RunsManualDoneTip = new("runs.manual.done.tip", "Marks the check done, with the note as its result when there is one.");

    /// <summary>The button that answers a manual check: found something.</summary>
    public static readonly TextEntry RunsManualFound = new("runs.manual.found", "Found something");

    /// <summary>What Found something does.</summary>
    public static readonly TextEntry RunsManualFoundTip = new("runs.manual.found.tip", "Marks the check with a warning and the note as its result; a note is required.");

    /// <summary>The button that answers a manual check: skip.</summary>
    public static readonly TextEntry RunsManualSkip = new("runs.manual.skip", "Skip");

    /// <summary>What Skip does.</summary>
    public static readonly TextEntry RunsManualSkipTip = new("runs.manual.skip.tip", "Skips the check; later steps run as normal.");

    /// <summary>A step's state once the person has turned it off.</summary>
    public static readonly TextEntry RunsStateTurnedOff = new("runs.state.off", "Disabled");

    /// <summary>Why a turned-off step was not run.</summary>
    public static readonly TextEntry RunsWhyTurnedOff = new("runs.why.off", "Disabled on this device. Runs skip it, and later steps run with your current access. The team runbook isn't changed.");

    /// <summary>A step's state when what it runs only if was not so.</summary>
    public static readonly TextEntry RunsStateNotNeeded = new("runs.state.not.needed", "Condition not met");

    /// <summary>Why a step was not needed.</summary>
    public static readonly TextEntry RunsWhyNotNeeded = new("runs.why.not.needed", "Condition not met: runs only if {condition}. Later steps ran as normal.");

    /// <summary>The label of what a step runs only if.</summary>
    public static readonly TextEntry RunsOnlyIf = new("runs.only.if", "run condition", kind: TextKind.Label);

    /// <summary>A condition: the step asked about found rows.</summary>
    public static readonly TextEntry RunsOnlyIfFoundSome = new("runs.only.if.found.some", "{step} has results");

    /// <summary>A condition: the step asked about found no rows.</summary>
    public static readonly TextEntry RunsOnlyIfFoundNone = new("runs.only.if.found.none", "{step} has no results");

    /// <summary>A condition: the step asked about found something to look at.</summary>
    public static readonly TextEntry RunsOnlyIfNeedsLook = new("runs.only.if.needs.look", "{step} has a warning");

    /// <summary>A condition: the step asked about found nothing to look at.</summary>
    public static readonly TextEntry RunsOnlyIfLooksFine = new("runs.only.if.looks.fine", "{step} passed");

    /// <summary>A condition over several steps: any of them found rows.</summary>
    public static readonly TextEntry RunsOnlyIfAnyFoundSome = new("runs.only.if.any.found.some", "any of {steps} has results");

    /// <summary>A condition over several steps: none of them found rows, and each gave a full answer.</summary>
    public static readonly TextEntry RunsOnlyIfAllFoundNone = new("runs.only.if.all.found.none", "none of {steps} has results");

    /// <summary>A condition over several steps: any of them found something to look at.</summary>
    public static readonly TextEntry RunsOnlyIfAnyNeedsLook = new("runs.only.if.any.needs.look", "any of {steps} has a warning");

    /// <summary>A condition over several steps: each of them succeeded with nothing to look at.</summary>
    public static readonly TextEntry RunsOnlyIfAllLookFine = new("runs.only.if.all.looks.fine", "each of {steps} passed");

    /// <summary>The checks a condition over several steps asks about, counted.</summary>
    public static readonly TextEntry RunsOnlyIfChecks = new("runs.only.if.checks", "{count} checks");

    /// <summary>The steps a condition over several steps asks about, counted, when they aren't all checks.</summary>
    public static readonly TextEntry RunsOnlyIfSteps = new("runs.only.if.steps", "{count} steps");

    /// <summary>The summary's clause for steps not needed.</summary>
    public static readonly TextEntry RunsSummaryNotNeeded = new("runs.summary.not.needed", "{count} skipped (condition not met).");

    /// <summary>The summary's clause for manual checks the person skipped.</summary>
    public static readonly TextEntry RunsSummarySkippedChecks = new("runs.summary.skipped.checks", "{count} manual check skipped.", "{count} manual checks skipped.");

    /// <summary>A kept run's badge when steps were not needed.</summary>
    public static readonly TextEntry RunsHistoryNotNeeded = new("runs.history.not.needed", "{count} condition not met");

    /// <summary>A kept run's badge when the person skipped manual checks.</summary>
    public static readonly TextEntry RunsHistorySkippedChecks = new("runs.history.skipped.checks", "{count} manual check skipped", "{count} manual checks skipped");

    /// <summary>The button that copies what a step found as a table.</summary>
    public static readonly TextEntry RunsCopyTable = new("runs.copy.table", "Copy table");

    /// <summary>Said once a step's table is on the clipboard.</summary>
    public static readonly TextEntry RunsTableCopied = new("runs.table.copied", "Copied {count} row with column headers.", "Copied {count} rows with column headers.");

    /// <summary>Said when the clipboard could not take a step's table.</summary>
    public static readonly TextEntry RunsTableCopyFailed = new("runs.table.copy.failed", "Couldn't copy: the clipboard is in use. Try again.");

    /// <summary>The button that copies a run's report.</summary>
    public static readonly TextEntry RunsCopyReport = new("runs.copy.report", "Copy report");

    /// <summary>The button that saves a run's report as a file.</summary>
    public static readonly TextEntry RunsSaveReport = new("runs.save.report", "Save report...");

    /// <summary>Said once a run's report is on the clipboard.</summary>
    public static readonly TextEntry RunsReportCopied = new("runs.report.copied", "Copied the run report as Markdown.");

    /// <summary>Said once a run's report is saved.</summary>
    public static readonly TextEntry RunsReportSaved = new("runs.report.saved", "Saved the run report as Markdown.");

    /// <summary>Said when a run's report could not be written where the person chose.</summary>
    public static readonly TextEntry RunsReportSaveFailed = new("runs.report.save.failed", "Couldn't save the file. Choose another location.");

    /// <summary>A run's report: when the run began and how long it took.</summary>
    public static readonly TextEntry RunsReportWhen = new("runs.report.when", "Started {when}, duration {seconds} s.");

    /// <summary>A run's report: the heading over the steps' names.</summary>
    public static readonly TextEntry RunsReportStep = new("runs.report.step", "Step");

    /// <summary>A run's report: the heading over how each step went.</summary>
    public static readonly TextEntry RunsReportHow = new("runs.report.how", "Status");

    /// <summary>A run's report: the heading over what each step found.</summary>
    public static readonly TextEntry RunsReportFound = new("runs.report.found", "Result");

    /// <summary>A run's report: under a step's table, when it holds only the first rows.</summary>
    public static readonly TextEntry RunsReportRowsShown = new("runs.report.rows.shown", "Showing the first {shown} of {count} rows.");

    /// <summary>The button that opens a hunt step's query on the Hunting page.</summary>
    public static readonly TextEntry RunsOpenInHunting = new("runs.open.hunting", "Open in Hunting");

    /// <summary>A button that opens the page showing what a check read, to act on it.</summary>
    public static readonly TextEntry RunsOpenPage = new("runs.open.page", "Open {page}");

    /// <summary>The button and menu item that turn a step off.</summary>
    public static readonly TextEntry RunsTurnOff = new("runs.turn.off", "Disable on this device");

    /// <summary>The button and menu item that turn a step back on.</summary>
    public static readonly TextEntry RunsTurnOn = new("runs.turn.on", "Enable");

    /// <summary>The summary's clause for steps turned off.</summary>
    public static readonly TextEntry RunsSummaryOff = new("runs.summary.off", "{off} disabled on this device.");

    /// <summary>A kept run's badge when steps were turned off.</summary>
    public static readonly TextEntry RunsHistoryOff = new("runs.history.off", "{off} disabled");

    /// <summary>Said when the steps turned off could not be kept for next time.</summary>
    public static readonly TextEntry RunsOffNotKept = new("runs.off.unkept", "{step} is disabled until the app closes: couldn't save the setting on this device.");

    /// <summary>Said when a step is turned off.</summary>
    public static readonly TextEntry RunsTurnedOff = new("runs.turned.off", "{step} disabled on this device. Runs skip it; the team runbook isn't changed.");

    /// <summary>Said when a step is turned back on.</summary>
    public static readonly TextEntry RunsTurnedOn = new("runs.turned.on", "{step} enabled.");

    /// <summary>Said on one of the person's own runbooks, and in the builder with it open, once the team runbook it was copied from has changed.</summary>
    public static readonly TextEntry RunsCopiedChanged = new("runs.copied.changed", "Copied from {name}, which has changed since.");

    /// <summary>Said on one of the person's own runbooks, and in the builder with it open, once the team runbook it was copied from is no longer in the settings file.</summary>
    public static readonly TextEntry RunsCopiedGone = new("runs.copied.gone", "Copied from {name}, which has been removed from Team runbooks.");

    /// <summary>The button that hides the note about the team runbook a runbook was copied from.</summary>
    public static readonly TextEntry RunsCopiedDismiss = new("runs.copied.dismiss", "Dismiss");

    /// <summary>The tip of Dismiss on a note about a team runbook that has changed.</summary>
    public static readonly TextEntry RunsCopiedDismissTip = new("runs.copied.dismiss.tip", "Hides this note until the team runbook changes again.");

    /// <summary>The tip of Dismiss on a note about a team runbook that has been removed.</summary>
    public static readonly TextEntry RunsCopiedDismissGoneTip = new("runs.copied.dismiss.gone.tip", "Hides this note permanently.");

    /// <summary>Said when the note can't be dismissed, as the person's own runbooks file couldn't be written.</summary>
    public static readonly TextEntry RunsCopiedNotKept = new("runs.copied.unkept", "Couldn't dismiss the note: the file couldn't be written. Try again.");

    /// <summary>Why a scheduled runbook waits for a person to select Run: it changes something.</summary>
    public static readonly TextEntry ScheduleWaitsForChanges = new("runs.schedule.waits.changes", "makes changes (PIM activation, Jira comment or issue)");

    /// <summary>Why a scheduled runbook waits for a person to select Run: it asks for something.</summary>
    public static readonly TextEntry ScheduleWaitsForInputs = new("runs.schedule.waits.inputs", "requires inputs");

    /// <summary>Why a scheduled runbook waits for a person to select Run: a step left on asks for their answer.</summary>
    public static readonly TextEntry ScheduleWaitsForManual = new("runs.schedule.waits.manual", "includes manual checks");

    /// <summary>The note when a scheduled runbook runs by itself.</summary>
    public static readonly TextEntry ScheduleRunning = new("runs.schedule.running", "Scheduled runbook: running {name}.");

    /// <summary>The note when a scheduled runbook waits for the person.</summary>
    public static readonly TextEntry ScheduleReady = new("runs.schedule.ready", "Scheduled runbook: {name} is ready. It {why}, so select Run on its page to start it.");

    /// <summary>The note when a scheduled runbook is gone, naming it by its id.</summary>
    public static readonly TextEntry ScheduleGone = new("runs.schedule.gone", "Couldn't run scheduled runbook {runbook}: it was deleted or renamed. Edit or remove its schedule in Settings.");
}
