using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The builder's name on the rail.</summary>
    public static readonly TextEntry BuilderName = new("builder.name", "My runbooks");

    /// <summary>The line above its title: the file it writes.</summary>
    public static readonly TextEntry BuilderPrompt = new("builder.prompt", "# my-runbooks.json", kind: TextKind.Decoration);

    /// <summary>Its title.</summary>
    public static readonly TextEntry BuilderTitle = new("builder.title", "Runbook builder");

    /// <summary>What it is for.</summary>
    public static readonly TextEntry BuilderIntro = new("builder.intro", "Build a runbook from steps and save it to My runbooks on the rail. Your runbooks are private to you and use the same JSON format as team runbooks.");

    /// <summary>The label over the person's own runbooks.</summary>
    public static readonly TextEntry BuilderMineLabel = new("builder.mine.label", "My runbooks", kind: TextKind.Label);

    /// <summary>None of their own yet.</summary>
    public static readonly TextEntry BuilderMineNone = new("builder.mine.none", "No runbooks yet.");

    /// <summary>How many steps a runbook has.</summary>
    public static readonly TextEntry BuilderStepsCount = new("builder.steps.count", "{count} step", "{count} steps");

    /// <summary>The button for a new runbook.</summary>
    public static readonly TextEntry BuilderNew = new("builder.new", "New runbook");

    /// <summary>The label over the team's runbooks.</summary>
    public static readonly TextEntry BuilderTeamLabel = new("builder.team.label", "Copy a team runbook", kind: TextKind.Label);

    /// <summary>A team runbook's tip.</summary>
    public static readonly TextEntry BuilderTeamTip = new("builder.team.tip", "Copies {name} to My runbooks to edit; the team runbook isn't changed.");

    /// <summary>What a screen reader says for a team's runbook in the list, which is copied when pressed.</summary>
    public static readonly TextEntry BuilderTeamCopy = new("builder.team.copy", "Copy {name}");

    /// <summary>A copy's name.</summary>
    public static readonly TextEntry BuilderCopyName = new("builder.copy.name", "{name} (copy)");

    /// <summary>The menu item on one of the person's own runbooks that opens a copy of it, not saved.</summary>
    public static readonly TextEntry BuilderCopyMine = new("builder.copy.mine", "Make a copy");

    /// <summary>The title of a runbook not named yet.</summary>
    public static readonly TextEntry BuilderUntitled = new("builder.untitled", "New runbook");

    /// <summary>The name label.</summary>
    public static readonly TextEntry BuilderNameLabel = new("builder.name.label", "Name", kind: TextKind.Label);

    /// <summary>The name box's hint.</summary>
    public static readonly TextEntry BuilderNameHint = new("builder.name.hint", "Morning MDE check");

    /// <summary>The purpose label.</summary>
    public static readonly TextEntry BuilderPurposeLabel = new("builder.purpose.label", "Description", kind: TextKind.Label);

    /// <summary>The purpose box's hint.</summary>
    public static readonly TextEntry BuilderPurposeHint = new("builder.purpose.hint", "Optional");

    /// <summary>The label over the runbook drawn as it will run, a box for each step, as a runbook's page draws it.</summary>
    public static readonly TextEntry BuilderWorkflow = new("builder.workflow", "Workflow", kind: TextKind.Label);

    /// <summary>The steps label.</summary>
    public static readonly TextEntry BuilderStepsLabel = new("builder.steps.label", "Steps", kind: TextKind.Label);

    /// <summary>No steps yet.</summary>
    public static readonly TextEntry BuilderEmpty = new("builder.empty", "No steps. Drag a step here, or select one on the right.");

    /// <summary>The label over the runbooks a new, empty runbook can start from.</summary>
    public static readonly TextEntry BuilderStartsLabel = new("builder.starts.label", "Start from", kind: TextKind.Label);

    /// <summary>What a screen reader says for a step's card heading: its number, its name and what it is set up to do.</summary>
    public static readonly TextEntry BuilderStepSpoken = new("builder.step.spoken", "{number}. {title}, {summary}");

    /// <summary>How the steps wait for each other.</summary>
    public static readonly TextEntry BuilderOrderNote = new("builder.order.note", "Steps after a sign-in or PIM step wait for it to finish, then checks run in parallel. Jira steps wait for every hunt and check before them, and can add their results.");

    /// <summary>Beside Save, when steps of a runbook that came in (copied, imported, opened or typed as JSON) waited for other steps than their order gives.</summary>
    public static readonly TextEntry BuilderWaitsChanged = new("builder.waits.changed", "Saving changes what step {steps} waits for, to follow the order of the steps.", "Saving changes what steps {steps} wait for, to follow the order of the steps.");

    /// <summary>On a step's card, when it waited for other steps than its order gives: what it will wait for, and what it waited for.</summary>
    public static readonly TextEntry BuilderWaitsStep = new("builder.waits.step", "Waits for {now} once saved, not {was}.");

    /// <summary>On a step's card, when it waited for no step and its order gives one.</summary>
    public static readonly TextEntry BuilderWaitsAdded = new("builder.waits.added", "Waits for {now} once saved.");

    /// <summary>On a step's card, when it waited for steps and its order gives none.</summary>
    public static readonly TextEntry BuilderWaitsDropped = new("builder.waits.dropped", "Doesn't wait for {was} once saved.");

    /// <summary>The steps a step waits for, by number, on its card.</summary>
    public static readonly TextEntry BuilderWaitsSteps = new("builder.waits.steps", "step {steps}", "steps {steps}");

    /// <summary>The last two of a list, such as 3 and 4, or 2, 3 and 5.</summary>
    public static readonly TextEntry BuilderListAnd = new("builder.list.and", "{rest} and {last}");

    /// <summary>The label over the steps to add.</summary>
    public static readonly TextEntry BuilderBlocksLabel = new("builder.blocks.label", "Available steps", kind: TextKind.Label);

    /// <summary>How to add one.</summary>
    public static readonly TextEntry BuilderBlocksHint = new("builder.blocks.hint", "Drag a step into the runbook, or select it to add it after the selected step.");

    /// <summary>Under a Jira step to add, on a profile with no Jira site.</summary>
    public static readonly TextEntry BuilderBlockNoJira = new("builder.block.no.jira", "Add a Jira site in Settings to run this step.");

    /// <summary>A sign-in step.</summary>
    public static readonly TextEntry BlockSignInName = new("block.sign.in.name", "Sign in");

    /// <summary>What a sign-in step does.</summary>
    public static readonly TextEntry BlockSignInPurpose = new("block.sign.in.purpose", "Checks the profile is signed in before later steps run.");

    /// <summary>A PIM step.</summary>
    public static readonly TextEntry BlockPimName = new("block.pim.name", "Activate PIM role");

    /// <summary>What a PIM step does.</summary>
    public static readonly TextEntry BlockPimPurpose = new("block.pim.purpose", "Activates an eligible role if it isn't already active, with a warning if you aren't eligible.");

    /// <summary>A PIM read step.</summary>
    public static readonly TextEntry BlockPimReadName = new("block.pim.read.name", "List PIM roles");

    /// <summary>What a PIM read step does.</summary>
    public static readonly TextEntry BlockPimReadPurpose = new("block.pim.read.purpose", "Lists your eligible and active roles. Read-only.");

    /// <summary>An alerts step.</summary>
    public static readonly TextEntry BlockAlertsName = new("block.alerts.name", "Check alerts");

    /// <summary>What an alerts step does.</summary>
    public static readonly TextEntry BlockAlertsPurpose = new("block.alerts.purpose", "Lists alerts from Defender for Endpoint or every Defender XDR service, and can warn when any are found. Read-only.");

    /// <summary>An approvals step.</summary>
    public static readonly TextEntry BlockApprovalsName = new("block.approvals.name", "Check approvals");

    /// <summary>What an approvals step does.</summary>
    public static readonly TextEntry BlockApprovalsPurpose = new("block.approvals.purpose", "Lists PIM requests pending your approval and warns when any are found. Read-only.");

    /// <summary>An expiry step.</summary>
    public static readonly TextEntry BlockExpiryName = new("block.expiry.name", "Check expiry");

    /// <summary>What an expiry step does.</summary>
    public static readonly TextEntry BlockExpiryPurpose = new("block.expiry.purpose", "Finds expired and expiring app secrets, certificates and the profile's Key Vault items. Read-only.");

    /// <summary>The label of the row that sets what a step runs only if.</summary>
    public static readonly TextEntry BuilderOnlyIf = new("builder.only.if", "Run condition", kind: TextKind.Label);

    /// <summary>What the Only if row is for.</summary>
    public static readonly TextEntry BuilderOnlyIfTip = new("builder.only.if.tip", "Runs this step only when earlier steps have the selected result; otherwise it's skipped as Condition not met.");

    /// <summary>The label of the row that gives a hunt columns of earlier steps.</summary>
    public static readonly TextEntry BuilderUses = new("builder.uses", "Columns from earlier steps", kind: TextKind.Label);

    /// <summary>The label over what the runbook asks for at Run.</summary>
    public static readonly TextEntry BuilderAsks = new("builder.asks", "Inputs", kind: TextKind.Label);

    /// <summary>What asking for something at Run does.</summary>
    public static readonly TextEntry BuilderAsksTip = new("builder.asks.tip", "Asks for values before each run, checks each by its type, and passes each to the hunt queries as a string by name, for example where DeviceName =~ device. A note goes only in Jira text and the run report.");

    /// <summary>One thing the runbook asks for at Run, as its line shows it.</summary>
    public static readonly TextEntry BuilderAskWhat = new("builder.ask.what", "{name}: {kind}");

    /// <summary>The field for the name hunts call what is asked for.</summary>
    public static readonly TextEntry BuilderAskName = new("builder.ask.name", "Input name");

    /// <summary>The example shown in the input's name box while it is empty.</summary>
    public static readonly TextEntry BuilderAskNameHint = new("builder.ask.name.hint", "device");

    /// <summary>What a screen reader says before each chip for the kind of input.</summary>
    public static readonly TextEntry BuilderAskKind = new("builder.ask.kind", "Input type", kind: TextKind.Label);

    /// <summary>Under Add while a runbook already asks for as much as it may.</summary>
    public static readonly TextEntry BuilderAskFull = new("builder.ask.full", "A runbook has at most {count} inputs.");

    /// <summary>Under Add while the name typed is not one a query can call.</summary>
    public static readonly TextEntry BuilderNameShape = new("builder.name.shape", "Use letters, digits and underscores, starting with a letter. KQL keywords can't be used.");

    /// <summary>Under Add while the name typed is an input's or a list's already.</summary>
    public static readonly TextEntry BuilderNameTaken = new("builder.name.taken", "{name} is already used in this runbook.");

    /// <summary>The switch that lets a run start without it.</summary>
    public static readonly TextEntry BuilderAskOptional = new("builder.ask.optional", "Optional");

    /// <summary>Opens the form for something more the runbook asks for at Run.</summary>
    public static readonly TextEntry BuilderAskOpen = new("builder.ask.open", "Add input");

    /// <summary>Closes the form for something the runbook asks for, adding nothing.</summary>
    public static readonly TextEntry BuilderAskCancel = new("builder.ask.cancel", "Cancel");

    /// <summary>Adds what is set up to what the runbook asks for.</summary>
    public static readonly TextEntry BuilderAskAdd = new("builder.ask.add", "Add");

    /// <summary>What the Uses row is for.</summary>
    public static readonly TextEntry BuilderUsesTip = new("builder.uses.tip", "Passes a column from an earlier step's results to the query as a named list, for example where DeviceName in (alerts_Device).");

    /// <summary>The hint in the box for a column of a hunt, whose columns are its query's.</summary>
    public static readonly TextEntry BuilderUseColumnHint = new("builder.use.column.hint", "DeviceName");

    /// <summary>What a screen reader says for the column box.</summary>
    public static readonly TextEntry BuilderUseColumn = new("builder.use.column", "Column");

    /// <summary>What a screen reader says for the box naming the list.</summary>
    public static readonly TextEntry BuilderUseName = new("builder.use.name", "List name");

    /// <summary>The example shown in the list's name box while it is empty.</summary>
    public static readonly TextEntry BuilderUseNameHint = new("builder.use.name.hint", "alerts_Device");

    /// <summary>Under Add while a hunt is already given as many columns as it may be.</summary>
    public static readonly TextEntry BuilderUseFull = new("builder.use.full", "A hunt takes at most {count} columns.");

    /// <summary>Under Add while the column typed is longer than a column's name may be.</summary>
    public static readonly TextEntry BuilderUseColumnLong = new("builder.use.column.long", "Column: use at most {count} characters.");

    /// <summary>The button that gives the hunt the column chosen.</summary>
    public static readonly TextEntry BuilderUseAdd = new("builder.use.add", "Add");

    /// <summary>The chip for a step that always runs.</summary>
    public static readonly TextEntry BuilderOnlyIfAlways = new("builder.only.if.always", "Always");

    /// <summary>The chip for a step before it, by its number and name.</summary>
    public static readonly TextEntry BuilderOnlyIfStep = new("builder.only.if.step", "{number}. {step}");

    /// <summary>The chip for every hunt and check before the step, as the runbook stands when saved.</summary>
    public static readonly TextEntry BuilderOnlyIfChecks = new("builder.only.if.checks", "Checks before it");

    /// <summary>The chip for several steps a team's file names together, by their numbers, such as Steps 2 and 4.</summary>
    public static readonly TextEntry BuilderOnlyIfSteps = new("builder.only.if.steps", "Steps {numbers}");

    /// <summary>The chip: only if that step found some.</summary>
    public static readonly TextEntry BuilderOnlyIfFoundSome = new("builder.only.if.found.some", "Has results");

    /// <summary>The chip: only if that step found none.</summary>
    public static readonly TextEntry BuilderOnlyIfFoundNone = new("builder.only.if.found.none", "No results");

    /// <summary>The chip: only if that step needs a look.</summary>
    public static readonly TextEntry BuilderOnlyIfNeedsLook = new("builder.only.if.needs.look", "Warning");

    /// <summary>The chip: only if that step looks fine.</summary>
    public static readonly TextEntry BuilderOnlyIfLooksFine = new("builder.only.if.looks.fine", "Passed");

    /// <summary>A step card's line saying what it runs only if.</summary>
    public static readonly TextEntry BuilderOnlyIfSummary = new("builder.only.if.summary", "Runs only if {condition}");

    /// <summary>The step a run condition asks about, by its number and name, in the card's line.</summary>
    public static readonly TextEntry BuilderOnlyIfAsked = new("builder.only.if.asked", "step {number} ({step})");

    /// <summary>The steps a run condition asks about, by their numbers, such as steps 2 and 4.</summary>
    public static readonly TextEntry BuilderOnlyIfStepsAsked = new("builder.only.if.steps.asked", "steps {numbers}");

    /// <summary>A condition on every check before the step, in the card's line: any found rows.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksFoundSome = new("builder.only.if.checks.found.some", "a check before it has results");

    /// <summary>A condition on every check before the step, in the card's line: none found rows, and each gave a full answer.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksFoundNone = new("builder.only.if.checks.found.none", "no check before it has results");

    /// <summary>A condition on every check before the step, in the card's line: any has a warning.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksNeedsLook = new("builder.only.if.checks.needs.look", "a check before it has a warning");

    /// <summary>A condition on every check before the step, in the card's line: each succeeded without a warning.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksLooksFine = new("builder.only.if.checks.looks.fine", "every check before it passed");

    /// <summary>A step's box in the workflow, saying what it runs only if, such as If step 2 has results.</summary>
    public static readonly TextEntry BuilderOnlyIfShort = new("builder.only.if.short", "If {condition}");

    /// <summary>The step a run condition asks about, by its number alone, in a step's box in the workflow.</summary>
    public static readonly TextEntry BuilderOnlyIfStepNumber = new("builder.only.if.step.number", "step {number}");

    /// <summary>A condition on every check before the step, in its box in the workflow: any found rows.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksShortFoundSome = new("builder.only.if.checks.short.found.some", "a check has results");

    /// <summary>A condition on every check before the step, in its box in the workflow: none found rows.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksShortFoundNone = new("builder.only.if.checks.short.found.none", "no check has results");

    /// <summary>A condition on every check before the step, in its box in the workflow: any has a warning.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksShortNeedsLook = new("builder.only.if.checks.short.needs.look", "a check has a warning");

    /// <summary>A condition on every check before the step, in its box in the workflow: each passed.</summary>
    public static readonly TextEntry BuilderOnlyIfChecksShortLooksFine = new("builder.only.if.checks.short.looks.fine", "every check passed");

    /// <summary>The label for how far ahead an expiry step looks.</summary>
    public static readonly TextEntry BuilderWithin = new("builder.within", "Expires within", kind: TextKind.Label);

    /// <summary>The label for which apps an expiry step reads.</summary>
    public static readonly TextEntry BuilderApps = new("builder.apps", "Apps", kind: TextKind.Label);

    /// <summary>The choice of app registrations alone.</summary>
    public static readonly TextEntry BuilderAppsRegistrations = new("builder.apps.registrations", "App registrations");

    /// <summary>The choice of enterprise apps too.</summary>
    public static readonly TextEntry BuilderAppsEnterprise = new("builder.apps.enterprise", "Include enterprise apps");

    /// <summary>An expiry step's summary.</summary>
    public static readonly TextEntry BuilderExpirySummary = new("builder.expiry.summary", "Expired or expiring within {days} days");

    /// <summary>An expiry step's summary, reading the enterprise apps too.</summary>
    public static readonly TextEntry BuilderExpiryEnterprise = new("builder.expiry.enterprise", "including enterprise apps");

    /// <summary>An incidents step.</summary>
    public static readonly TextEntry BlockIncidentsName = new("block.incidents.name", "Check incidents");

    /// <summary>What an incidents step does.</summary>
    public static readonly TextEntry BlockIncidentsPurpose = new("block.incidents.purpose", "Lists Defender XDR incidents and can warn when any are found. Read-only.");

    /// <summary>A devices step.</summary>
    public static readonly TextEntry BlockDevicesName = new("block.devices.name", "Check stale devices");

    /// <summary>What a devices step does.</summary>
    public static readonly TextEntry BlockDevicesPurpose = new("block.devices.purpose", "Lists devices Defender for Endpoint hasn't seen recently and can warn when any are found. Read-only.");

    /// <summary>The days label.</summary>
    public static readonly TextEntry BuilderDays = new("builder.days", "Not seen for", kind: TextKind.Label);

    /// <summary>A number of days, on a chip.</summary>
    public static readonly TextEntry BuilderDaysChip = new("builder.days.chip", "{count} day", "{count} days");

    /// <summary>A devices step's summary.</summary>
    public static readonly TextEntry BuilderDevicesSummary = new("builder.devices.summary", "Not seen for {days} days");

    /// <summary>The block that reads Defender for Cloud.</summary>
    public static readonly TextEntry BlockDefenderForCloudName = new("block.defender.for.cloud.name", "Check Defender for Cloud");

    /// <summary>What the block that reads Defender for Cloud does.</summary>
    public static readonly TextEntry BlockDefenderForCloudPurpose = new("block.defender.for.cloud.purpose", "Reads each subscription's secure score and Defender plans, and lists failing recommendations. Read-only.");

    /// <summary>The block that checks Defender XDR's cases.</summary>
    public static readonly TextEntry BlockCasesName = new("block.cases.name", "Check cases");

    /// <summary>What the block that checks Defender XDR's cases does.</summary>
    public static readonly TextEntry BlockCasesPurpose = new("block.cases.purpose", "Lists open Defender XDR cases that are overdue or due within a day, unassigned, or all of them, and warns when any are found. Read-only.");

    /// <summary>The block that pivots on indicators.</summary>
    public static readonly TextEntry BlockPivotName = new("block.pivot.name", "Pivot on indicators");

    /// <summary>What the block that pivots on indicators does.</summary>
    public static readonly TextEntry BlockPivotPurpose = new("block.pivot.purpose", "Searches every Defender XDR table for IP addresses, file hashes or users, and warns when any are seen. Read-only.");

    /// <summary>The block that checks named devices.</summary>
    public static readonly TextEntry BlockDeviceChecksName = new("block.device.checks.name", "Check devices");

    /// <summary>What the block that checks named devices does.</summary>
    public static readonly TextEntry BlockDeviceChecksPurpose = new("block.device.checks.purpose", "Checks devices against Entra ID, Defender, Intune and antivirus requirements, and warns when a check fails. Read-only.");

    /// <summary>The block that reads one incident.</summary>
    public static readonly TextEntry BlockIncidentReadName = new("block.incident.read.name", "Read incident");

    /// <summary>What the block that reads one incident does.</summary>
    public static readonly TextEntry BlockIncidentReadPurpose = new("block.incident.read.purpose", "Reads the incident entered at Run and lists its alerts, with their devices and users for later hunts. Read-only.");

    /// <summary>The block that lists the detection rules that are off.</summary>
    public static readonly TextEntry BlockDetectionsName = new("block.detections.name", "Check detection rules");

    /// <summary>What the block that lists the detection rules that are off does.</summary>
    public static readonly TextEntry BlockDetectionsPurpose = new("block.detections.purpose", "Lists custom detection rules that are auto-disabled or disabled, and warns when any are found. Read-only.");

    /// <summary>The block that lists the Conditional Access policies changed lately.</summary>
    public static readonly TextEntry BlockConditionalAccessName = new("block.conditional.access.name", "Check Conditional Access");

    /// <summary>What the block that lists the Conditional Access policies changed lately does.</summary>
    public static readonly TextEntry BlockConditionalAccessPurpose = new("block.conditional.access.purpose", "Lists Conditional Access policies created or modified recently, and warns when any are found. Read-only.");

    /// <summary>The block that sends a GET request to an API the settings file names.</summary>
    public static readonly TextEntry BlockHttpName = new("block.http.name", "HTTP request");

    /// <summary>What the block that sends a GET request to an API does.</summary>
    public static readonly TextEntry BlockHttpPurpose = new("block.http.purpose", "Sends a GET request to an API in the settings file and lists the rows in the response, for later steps. Read-only.");

    /// <summary>The block for a check made by hand.</summary>
    public static readonly TextEntry BlockManualName = new("block.manual.name", "Manual check");

    /// <summary>What the block for a check made by hand does.</summary>
    public static readonly TextEntry BlockManualPurpose = new("block.manual.purpose", "Shows instructions for a check made by hand and waits for Done, Found something or Skip. Read-only.");

    /// <summary>Label: a manual check's instructions.</summary>
    public static readonly TextEntry BuilderInstructions = new("builder.instructions", "Instructions", kind: TextKind.Label);

    /// <summary>The placeholder in a manual check's instructions: an example.</summary>
    public static readonly TextEntry BuilderInstructionsHint = new("builder.instructions.hint", "Open the SOC shared mailbox and review new phishing reports.");

    /// <summary>What a manual check's instructions are for.</summary>
    public static readonly TextEntry BuilderInstructionsTip = new("builder.instructions.tip", "Shown on the step's panel when the runbook runs, above Done, Found something and Skip.");

    /// <summary>Label: a page that helps with a manual check.</summary>
    public static readonly TextEntry BuilderLink = new("builder.link", "Link", kind: TextKind.Label);

    /// <summary>The placeholder in a manual check's link.</summary>
    public static readonly TextEntry BuilderLinkHint = new("builder.link.hint", "Optional");

    /// <summary>What a manual check's link is for.</summary>
    public static readonly TextEntry BuilderLinkTip = new("builder.link.tip", "An https address that the step's panel opens in your browser, such as the shared mailbox.");

    /// <summary>A manual check's card line before it has instructions.</summary>
    public static readonly TextEntry BuilderManualNoInstructions = new("builder.manual.no.instructions", "No instructions");

    /// <summary>The chip that counts High alone.</summary>
    public static readonly TextEntry BuilderCloudHigh = new("builder.cloud.high", "High");

    /// <summary>The chip that counts Medium and High.</summary>
    public static readonly TextEntry BuilderCloudMedium = new("builder.cloud.medium", "Medium");

    /// <summary>The chip that counts every severity.</summary>
    public static readonly TextEntry BuilderCloudAny = new("builder.cloud.any", "Any");

    /// <summary>What a Defender for Cloud step counts.</summary>
    public static readonly TextEntry BuilderCloudSummary = new("builder.cloud.summary", "Failing recommendations, {severity}");

    /// <summary>Label: which open cases a cases check lists.</summary>
    public static readonly TextEntry BuilderCasesShow = new("builder.cases.show", "Show", kind: TextKind.Label);

    /// <summary>The chip for open cases overdue or due within a day.</summary>
    public static readonly TextEntry BuilderCasesSla = new("builder.cases.sla", "Overdue or due within a day");

    /// <summary>The chip for open cases with no owner.</summary>
    public static readonly TextEntry BuilderCasesUnassigned = new("builder.cases.unassigned", "Unassigned");

    /// <summary>The chip for every open case.</summary>
    public static readonly TextEntry BuilderCasesOpen = new("builder.cases.open", "All open");

    /// <summary>A cases check's summary, for open cases overdue or due within a day.</summary>
    public static readonly TextEntry BuilderCasesSummarySla = new("builder.cases.summary.sla", "Open cases overdue or due within a day");

    /// <summary>A cases check's summary, for open cases with no owner.</summary>
    public static readonly TextEntry BuilderCasesSummaryUnassigned = new("builder.cases.summary.unassigned", "Open cases with no owner");

    /// <summary>A cases check's summary, for every open case.</summary>
    public static readonly TextEntry BuilderCasesSummaryOpen = new("builder.cases.summary.open", "All open cases");

    /// <summary>The chip for no input: a pivot's indicators come from earlier steps alone, or a device check's devices do.</summary>
    public static readonly TextEntry BuilderInputNone = new("builder.input.none", "None");

    /// <summary>A chip for one of the runbook's inputs, among a pivot's indicators or a device check's devices.</summary>
    public static readonly TextEntry BuilderFromInput = new("builder.from.input", "{name}, entered at Run");

    /// <summary>What a pivot's Indicators row does.</summary>
    public static readonly TextEntry BuilderPivotIndicatorsTip = new("builder.pivot.indicators.tip", "Searches the value entered at Run for an input of this type, added under Inputs.");

    /// <summary>What a pivot's row of columns from earlier steps does.</summary>
    public static readonly TextEntry BuilderPivotUsesTip = new("builder.pivot.uses.tip", "Searches the values in a column of an earlier step's results, such as the IP addresses an alerts hunt found.");

    /// <summary>Where a pivot's indicators come from, in its summary.</summary>
    public static readonly TextEntry BuilderPivotFrom = new("builder.pivot.from", "from {sources}");

    /// <summary>Label: the devices a device check names.</summary>
    public static readonly TextEntry BuilderDeviceChecksDevices = new("builder.device.checks.devices", "Devices", kind: TextKind.Label);

    /// <summary>What a device check's Devices row does.</summary>
    public static readonly TextEntry BuilderDeviceChecksDevicesTip = new("builder.device.checks.devices.tip", "Checks the devices entered at Run for the inputs turned on, and any device named in the runbook file.");

    /// <summary>What a device check's row of columns from earlier steps does.</summary>
    public static readonly TextEntry BuilderDeviceChecksUsesTip = new("builder.device.checks.uses.tip", "Checks the devices named in a column of an earlier step's results, such as an incidents check's Devices.");

    /// <summary>Label: which checks a device check makes.</summary>
    public static readonly TextEntry BuilderDeviceChecksChecks = new("builder.device.checks.checks", "Checks", kind: TextKind.Label);

    /// <summary>The chip for every check.</summary>
    public static readonly TextEntry BuilderDeviceChecksAll = new("builder.device.checks.all", "All");

    /// <summary>A device check's summary, when it makes every check.</summary>
    public static readonly TextEntry BuilderDeviceChecksAllChecks = new("builder.device.checks.all.checks", "All checks");

    /// <summary>Where a device check's devices come from, in its summary.</summary>
    public static readonly TextEntry BuilderDeviceChecksOf = new("builder.device.checks.of", "of {sources}");

    /// <summary>The most columns a pivot or a device check takes, said under Add.</summary>
    public static readonly TextEntry BuilderUseFullStep = new("builder.use.full.step", "A step takes at most {count} columns.");

    /// <summary>Label: the Incident input a Read incident step takes the incident's ID from.</summary>
    public static readonly TextEntry BuilderIncidentInput = new("builder.incident.input", "Incident", kind: TextKind.Label);

    /// <summary>A Read incident step's card, while the runbook has no Incident input.</summary>
    public static readonly TextEntry BuilderIncidentNone = new("builder.incident.none", "This runbook has no Incident input. Add one to enter the incident ID at Run.");

    /// <summary>What a Read incident step reads.</summary>
    public static readonly TextEntry BuilderIncidentSummary = new("builder.incident.summary", "Incident ID from {input}");

    /// <summary>A Read incident step's card line while it has no Incident input.</summary>
    public static readonly TextEntry BuilderIncidentNoInput = new("builder.incident.no.input", "No Incident input");

    /// <summary>The chip that lists the rules off either way, beside the Detections page's own Auto-disabled and Disabled.</summary>
    public static readonly TextEntry BuilderDetectionsBoth = new("builder.detections.both", "Both");

    /// <summary>What a detection rules check lists: those Defender turned off itself.</summary>
    public static readonly TextEntry BuilderDetectionsAutoSummary = new("builder.detections.auto.summary", "Auto-disabled rules");

    /// <summary>What a detection rules check lists: those turned off by a person.</summary>
    public static readonly TextEntry BuilderDetectionsDisabledSummary = new("builder.detections.disabled.summary", "Disabled rules");

    /// <summary>What a detection rules check lists: those off either way.</summary>
    public static readonly TextEntry BuilderDetectionsBothSummary = new("builder.detections.both.summary", "Auto-disabled or disabled rules");

    /// <summary>Label: the state of the Conditional Access policies a check lists.</summary>
    public static readonly TextEntry BuilderCaState = new("builder.ca.state", "State", kind: TextKind.Label);

    /// <summary>What a Conditional Access check lists: policies in any state.</summary>
    public static readonly TextEntry BuilderCaSummary = new("builder.ca.summary", "Policies created or modified");

    /// <summary>What a Conditional Access check lists: policies that are on.</summary>
    public static readonly TextEntry BuilderCaSummaryOn = new("builder.ca.summary.on", "Enabled policies created or modified");

    /// <summary>What a Conditional Access check lists: policies in report-only.</summary>
    public static readonly TextEntry BuilderCaSummaryReport = new("builder.ca.summary.report", "Report-only policies created or modified");

    /// <summary>What a Conditional Access check lists: policies that are off.</summary>
    public static readonly TextEntry BuilderCaSummaryOff = new("builder.ca.summary.off", "Disabled policies created or modified");

    /// <summary>The ingestion block.</summary>
    public static readonly TextEntry BlockIngestionName = new("block.ingestion.name", "Check stale tables");

    /// <summary>What it does.</summary>
    public static readonly TextEntry BlockIngestionPurpose = new("block.ingestion.purpose", "Finds Log Analytics or Sentinel tables with no recent ingestion, from the workspace's Usage table. Read-only.");

    /// <summary>The ingestion step's window label.</summary>
    public static readonly TextEntry BuilderLooksBack = new("builder.looks.back", "Time range", kind: TextKind.Label);

    /// <summary>The ingestion step's quiet label.</summary>
    public static readonly TextEntry BuilderQuietAfter = new("builder.quiet.after", "Stale after", kind: TextKind.Label);

    /// <summary>A number of hours, on a chip.</summary>
    public static readonly TextEntry BuilderHoursChip = new("builder.hours.chip", "{count} hour", "{count} hours");

    /// <summary>An ingestion step's summary.</summary>
    public static readonly TextEntry BuilderIngestionSummary = new("builder.ingestion.summary", "No data for {hours} hours, last {days} days");

    /// <summary>An ingestion step's workspace that names none.</summary>
    public static readonly TextEntry BuilderProblemIngestionWorkspace = new("builder.problem.ingestion.workspace", "Step {number}: Workspace isn't a valid workspace name, resource ID or workspace ID. Select one from the list.");

    /// <summary>What stops a save when a stale tables check is left to the profile's own workspace and the profile has none.</summary>
    public static readonly TextEntry BuilderProblemNoDefaultWorkspace = new("builder.problem.no.default.workspace", "Step {number}: Workspace is required. This profile has no default workspace.");

    /// <summary>A hunt step.</summary>
    public static readonly TextEntry BlockHuntName = new("block.hunt.name", "Run hunting query");

    /// <summary>What a hunt step does.</summary>
    public static readonly TextEntry BlockHuntPurpose = new("block.hunt.purpose", "Runs a KQL query in advanced hunting and can warn on results or on no results. Read-only.");

    /// <summary>A Jira check step.</summary>
    public static readonly TextEntry BlockJiraCheckName = new("block.jira.check.name", "Check Jira API token");

    /// <summary>What a Jira check step does.</summary>
    public static readonly TextEntry BlockJiraCheckPurpose = new("block.jira.check.purpose", "Checks the Jira API token is valid. Read-only.");

    /// <summary>A Jira record step.</summary>
    public static readonly TextEntry BlockJiraName = new("block.jira.name", "Add Jira comment");

    /// <summary>What a Jira record step does.</summary>
    public static readonly TextEntry BlockJiraPurpose = new("block.jira.purpose", "Adds the results of earlier checks to an issue as a comment. A check that fails is listed with the reason.");

    /// <summary>The name of the block that raises a Jira issue.</summary>
    public static readonly TextEntry BlockJiraIssueName = new("block.jira.issue.name", "Create Jira issue");

    /// <summary>What the block that raises a Jira issue does.</summary>
    public static readonly TextEntry BlockJiraIssuePurpose = new("block.jira.issue.purpose", "Creates an issue with the results of earlier checks, at most once a day. A check that fails is listed with the reason.");

    /// <summary>A step's name label.</summary>
    public static readonly TextEntry BuilderStepName = new("builder.step.name", "Step name", kind: TextKind.Label);

    /// <summary>A step's name hint.</summary>
    public static readonly TextEntry BuilderStepNameHint = new("builder.step.name.hint", "Optional");

    /// <summary>A step's description label: its purpose in the file, which the run page shows.</summary>
    public static readonly TextEntry BuilderStepPurpose = new("builder.step.purpose", "Step description", kind: TextKind.Label);

    /// <summary>A step's description hint: left empty, the step's type describes it.</summary>
    public static readonly TextEntry BuilderStepPurposeHint = new("builder.step.purpose.hint", "Optional");

    /// <summary>A hunt's name hint: it needs one.</summary>
    public static readonly TextEntry BuilderHuntNameHint = new("builder.hunt.name.hint", "Failed sign-ins");

    /// <summary>The label of a hunt's pick of the team's hunts, which fills in the step.</summary>
    public static readonly TextEntry BuilderHuntLibrary = new("builder.hunt.library", "From library", kind: TextKind.Label);

    /// <summary>What a hunt's pick of the team's hunts does.</summary>
    public static readonly TextEntry BuilderHuntLibraryTip = new("builder.hunt.library.tip", "Fills in the step name, description, query, time range and workspace from a hunt in the library.");

    /// <summary>In a hunt's pick of the team's hunts while none is picked.</summary>
    public static readonly TextEntry BuilderHuntLibraryPrompt = new("builder.hunt.library.prompt", "Select a hunt");

    /// <summary>Under a hunt's pick of the team's hunts when the library has none.</summary>
    public static readonly TextEntry BuilderHuntLibraryNone = new("builder.hunt.library.none", "No hunts in the library.");

    /// <summary>Asked before a hunt from the library takes the place of a query the person typed.</summary>
    public static readonly TextEntry BuilderHuntReplaceAsk = new("builder.hunt.replace.ask", "Replace the query in this step with {name}?");

    /// <summary>The button that puts the hunt picked from the library in place of the query typed.</summary>
    public static readonly TextEntry BuilderHuntReplace = new("builder.hunt.replace", "Replace");

    /// <summary>The button that keeps the query typed.</summary>
    public static readonly TextEntry BuilderHuntReplaceNo = new("builder.hunt.replace.no", "Cancel");

    /// <summary>Entra roles.</summary>
    public static readonly TextEntry BuilderAreaEntra = new("builder.area.entra", "Entra roles");

    /// <summary>PIM for Groups.</summary>
    public static readonly TextEntry BuilderAreaGroups = new("builder.area.groups", "PIM for Groups");

    /// <summary>Azure roles.</summary>
    public static readonly TextEntry BuilderAreaAzure = new("builder.area.azure", "Azure roles");

    /// <summary>The role label.</summary>
    public static readonly TextEntry BuilderRole = new("builder.role", "Role", kind: TextKind.Label);

    /// <summary>The reason label.</summary>
    public static readonly TextEntry BuilderReason = new("builder.reason", "Reason", kind: TextKind.Label);

    /// <summary>The reason a new PIM step starts with.</summary>
    public static readonly TextEntry BuilderDefaultReason = new("builder.default.reason", "Daily checks");

    /// <summary>The duration label.</summary>
    public static readonly TextEntry BuilderDuration = new("builder.duration", "Duration", kind: TextKind.Label);

    /// <summary>The longest a role allows.</summary>
    public static readonly TextEntry BuilderDurationLongest = new("builder.duration.longest", "Maximum");

    /// <summary>A number of hours.</summary>
    public static readonly TextEntry BuilderDurationHours = new("builder.duration.hours", "{count} hour", "{count} hours");

    /// <summary>A PIM step's summary.</summary>
    public static readonly TextEntry BuilderPimSummary = new("builder.pim.summary", "Activates {role} in {area}");

    /// <summary>A PIM step with no role yet.</summary>
    public static readonly TextEntry BuilderPimNoRole = new("builder.pim.no.role", "No role set");

    /// <summary>The longest a role allows, once its policy is read.</summary>
    public static readonly TextEntry BuilderDurationLongestIs = new("builder.duration.longest.is", "Maximum ({longest})");

    /// <summary>A number of minutes.</summary>
    public static readonly TextEntry BuilderDurationMinutes = new("builder.duration.minutes", "{count} minute", "{count} minutes");

    /// <summary>The tooltip of a duration longer than the role's policy allows.</summary>
    public static readonly TextEntry BuilderPimTooLongTip = new("builder.pim.too.long.tip", "{role} allows at most {longest}.");

    /// <summary>The tooltip of Maximum, for a role whose policy gives no maximum.</summary>
    public static readonly TextEntry BuilderPimNoLongestTip = new("builder.pim.no.longest.tip", "{role} has no maximum activation duration.");

    /// <summary>The tooltip of every duration, for a role whose policy allows none.</summary>
    public static readonly TextEntry BuilderPimZeroTip = new("builder.pim.zero.tip", "{role} has a maximum activation duration of zero.");

    /// <summary>What a run does at a step whose role needs named approvers.</summary>
    public static readonly TextEntry BuilderPimApprovalBy = new("builder.pim.approval.by", "{role} requires approval from {approvers}. When the step runs, it sends the request and fails until it's approved, and the steps after it are skipped. Once it's approved, select Re-run failed steps.");

    /// <summary>What a run does at a step whose role needs approval.</summary>
    public static readonly TextEntry BuilderPimApproval = new("builder.pim.approval", "{role} requires approval. When the step runs, it sends the request and fails until it's approved, and the steps after it are skipped. Once it's approved, select Re-run failed steps.");

    /// <summary>A role whose policy couldn't be read.</summary>
    public static readonly TextEntry BuilderPimPolicyUnread = new("builder.pim.policy.unread", "Couldn't read the PIM settings for {role}: {problem} The duration and ticket number are checked when the step runs.");

    /// <summary>The ticket number label.</summary>
    public static readonly TextEntry BuilderTicket = new("builder.ticket", "Ticket number", kind: TextKind.Label);

    /// <summary>The ticket number's placeholder.</summary>
    public static readonly TextEntry BuilderTicketHint = new("builder.ticket.hint", "OPS-123");

    /// <summary>The ticket system label.</summary>
    public static readonly TextEntry BuilderTicketSystem = new("builder.ticket.system", "Ticket system", kind: TextKind.Label);

    /// <summary>The ticket system's placeholder.</summary>
    public static readonly TextEntry BuilderTicketSystemHint = new("builder.ticket.system.hint", "Optional");

    /// <summary>A PIM step that PIM would refuse as it stands: what PIM's own form says.</summary>
    public static readonly TextEntry BuilderProblemPimAsk = new("builder.problem.pim.ask", "Step {number}: {problem}");

    /// <summary>A PIM step asking for longer than its role's policy allows.</summary>
    public static readonly TextEntry BuilderProblemPimTooLong = new("builder.problem.pim.too.long", "Step {number}: {role} allows at most {longest}. Select a shorter duration.");

    /// <summary>A PIM step asking for the maximum of a role whose policy gives none.</summary>
    public static readonly TextEntry BuilderProblemPimNoLongest = new("builder.problem.pim.no.longest", "Step {number}: {role} has no maximum activation duration. Select a duration.");

    /// <summary>A PIM step for a role whose policy allows no activation.</summary>
    public static readonly TextEntry BuilderProblemPimZero = new("builder.problem.pim.zero", "Step {number}: {role} can't be activated: its maximum activation duration is zero.");

    /// <summary>A PIM step without the ticket number its role's policy requires.</summary>
    public static readonly TextEntry BuilderProblemPimTicket = new("builder.problem.pim.ticket", "Step {number}: {role} requires a ticket number.");

    /// <summary>The query label.</summary>
    public static readonly TextEntry BuilderQuery = new("builder.query", "Query", kind: TextKind.Label);

    /// <summary>A hunt with no query yet.</summary>
    public static readonly TextEntry BuilderHuntNoQuery = new("builder.hunt.no.query", "No query");

    /// <summary>The window label.</summary>
    public static readonly TextEntry BuilderWindow = new("builder.window", "Time range", kind: TextKind.Label);

    /// <summary>The expect label.</summary>
    public static readonly TextEntry BuilderExpect = new("builder.expect", "Expected result", kind: TextKind.Label);

    /// <summary>Expecting anything.</summary>
    public static readonly TextEntry BuilderExpectAnything = new("builder.expect.anything", "Any");

    /// <summary>Expecting none.</summary>
    public static readonly TextEntry BuilderExpectNone = new("builder.expect.none", "No results");

    /// <summary>Expecting some.</summary>
    public static readonly TextEntry BuilderExpectSome = new("builder.expect.some", "Has results");

    /// <summary>The summary's part for expecting none.</summary>
    public static readonly TextEntry BuilderExpectsNone = new("builder.expects.none", "expects no results");

    /// <summary>The summary's part for expecting some.</summary>
    public static readonly TextEntry BuilderExpectsSome = new("builder.expects.some", "expects results");

    /// <summary>The summary's part for a window.</summary>
    public static readonly TextEntry BuilderOver = new("builder.over", "last {window}");

    /// <summary>The severity label.</summary>
    public static readonly TextEntry BuilderSeverity = new("builder.severity", "Minimum severity", kind: TextKind.Label);

    /// <summary>Any severity.</summary>
    public static readonly TextEntry BuilderSeverityAny = new("builder.severity.any", "Any");

    /// <summary>The status label.</summary>
    public static readonly TextEntry BuilderStatus = new("builder.status", "Status", kind: TextKind.Label);

    /// <summary>Open incidents.</summary>
    public static readonly TextEntry BuilderStatusOpen = new("builder.status.open", "Open");

    /// <summary>All incidents.</summary>
    public static readonly TextEntry BuilderStatusAny = new("builder.status.any", "All");

    /// <summary>An alerts step's summary.</summary>
    public static readonly TextEntry BuilderAlertsSummary = new("builder.alerts.summary", "{which} alerts, {severity}");

    /// <summary>The label of where an alerts step reads alerts from.</summary>
    public static readonly TextEntry BuilderAlertSource = new("builder.alert.source", "Source", kind: TextKind.Label);

    /// <summary>Alerts from Defender for Endpoint alone.</summary>
    public static readonly TextEntry BuilderAlertSourceEndpoint = new("builder.alert.source.endpoint", "Defender for Endpoint");

    /// <summary>Alerts from every service Defender XDR gathers them from.</summary>
    public static readonly TextEntry BuilderAlertSourceAll = new("builder.alert.source.all", "All services");

    /// <summary>What the Source chips do.</summary>
    public static readonly TextEntry BuilderAlertSourceTip = new("builder.alert.source.tip", "All services adds alerts from Defender for Office 365, Defender for Identity, Defender for Cloud Apps, Entra ID Protection and other sources, read through Microsoft Graph with SecurityAlert.Read.All.");

    /// <summary>An alerts step's summary's part for alerts from every service.</summary>
    public static readonly TextEntry BuilderAlertsAllServices = new("builder.alerts.all.services", "all services");

    /// <summary>The choice of alerts not resolved.</summary>
    public static readonly TextEntry BuilderStatusUnresolved = new("builder.status.unresolved", "Unresolved");

    /// <summary>An alerts step's summary: those not resolved.</summary>
    public static readonly TextEntry BuilderWhichUnresolved = new("builder.which.unresolved", "Unresolved");

    /// <summary>An incidents step's summary.</summary>
    public static readonly TextEntry BuilderIncidentsSummary = new("builder.incidents.summary", "{which} incidents, {severity}");

    /// <summary>Open, in a summary.</summary>
    public static readonly TextEntry BuilderWhichOpen = new("builder.which.open", "Open");

    /// <summary>All, in a summary.</summary>
    public static readonly TextEntry BuilderWhichAll = new("builder.which.all", "All");

    /// <summary>A severity and those above it, in a summary.</summary>
    public static readonly TextEntry BuilderSeverityUp = new("builder.severity.up", "{severity} and above");

    /// <summary>High only, in a summary.</summary>
    public static readonly TextEntry BuilderSeverityHigh = new("builder.severity.high", "high");

    /// <summary>Any severity, in a summary.</summary>
    public static readonly TextEntry BuilderSeverityEvery = new("builder.severity.every", "any severity");

    /// <summary>The chip for open incidents whenever they were created.</summary>
    public static readonly TextEntry BuilderAnyTime = new("builder.any.time", "Any time");

    /// <summary>The summary's part for any time.</summary>
    public static readonly TextEntry BuilderOverAny = new("builder.over.any", "any time");

    /// <summary>The summary's part for a time range on when incidents were last updated.</summary>
    public static readonly TextEntry BuilderOverUpdated = new("builder.over.updated", "updated in the last {window}");

    /// <summary>The label of which time an incidents step's time range is on.</summary>
    public static readonly TextEntry BuilderTimeOf = new("builder.time.of", "Timestamp", kind: TextKind.Label);

    /// <summary>A time range on when incidents were created.</summary>
    public static readonly TextEntry BuilderTimeCreated = new("builder.time.created", "Created");

    /// <summary>A time range on when incidents were last updated.</summary>
    public static readonly TextEntry BuilderTimeUpdated = new("builder.time.updated", "Last updated");

    /// <summary>The owner label.</summary>
    public static readonly TextEntry BuilderOwner = new("builder.owner", "Owner", kind: TextKind.Label);

    /// <summary>Incidents whoever owns them, or nobody does.</summary>
    public static readonly TextEntry BuilderOwnerAnyone = new("builder.owner.anyone", "Anyone");

    /// <summary>Incidents with no owner.</summary>
    public static readonly TextEntry BuilderOwnerUnassigned = new("builder.owner.unassigned", "Unassigned");

    /// <summary>The signed-in user's incidents.</summary>
    public static readonly TextEntry BuilderOwnerMe = new("builder.owner.me", "Me");

    /// <summary>The summary's part for incidents with no owner.</summary>
    public static readonly TextEntry BuilderOwnedUnassigned = new("builder.owned.unassigned", "unassigned");

    /// <summary>The summary's part for the signed-in user's incidents.</summary>
    public static readonly TextEntry BuilderOwnedMe = new("builder.owned.me", "assigned to me");

    /// <summary>The service sources label.</summary>
    public static readonly TextEntry BuilderSources = new("builder.sources", "Service sources", kind: TextKind.Label);

    /// <summary>Incidents from any service.</summary>
    public static readonly TextEntry BuilderSourcesAny = new("builder.sources.any", "Any");

    /// <summary>The summary's part for incidents from some services.</summary>
    public static readonly TextEntry BuilderSourcesFrom = new("builder.sources.from", "from {sources}");

    /// <summary>The issue label.</summary>
    public static readonly TextEntry BuilderIssue = new("builder.issue", "Issue", kind: TextKind.Label);

    /// <summary>A Jira record's summary.</summary>
    public static readonly TextEntry BuilderJiraSummary = new("builder.jira.summary", "Comments on {issue}");

    /// <summary>A Jira record with no issue yet.</summary>
    public static readonly TextEntry BuilderJiraNoIssue = new("builder.jira.no.issue", "No issue set");

    /// <summary>The label of the project an issue is raised in.</summary>
    public static readonly TextEntry BuilderProject = new("builder.project", "Project", kind: TextKind.Label);

    /// <summary>The label of the kind of issue raised.</summary>
    public static readonly TextEntry BuilderIssueType = new("builder.issue.type", "Issue type", kind: TextKind.Label);

    /// <summary>The label of the labels a raised issue gets.</summary>
    public static readonly TextEntry BuilderLabels = new("builder.labels", "Labels", kind: TextKind.Label);

    /// <summary>What the labels may be.</summary>
    public static readonly TextEntry BuilderLabelsHint = new("builder.labels.hint", "Optional, space-separated");

    /// <summary>A step that raises an issue, in a line.</summary>
    public static readonly TextEntry BuilderJiraIssueSummary = new("builder.jira.issue.summary", "Creates an issue in {project} ({type})");

    /// <summary>A step that raises an issue, with no project yet.</summary>
    public static readonly TextEntry BuilderJiraNoProject = new("builder.jira.no.project", "No project set");

    /// <summary>The label of a new issue's summary.</summary>
    public static readonly TextEntry BuilderIssueSummary = new("builder.issue.summary", "Summary", kind: TextKind.Label);

    /// <summary>The label of a new issue's description.</summary>
    public static readonly TextEntry BuilderIssueDescription = new("builder.issue.description", "Description", kind: TextKind.Label);

    /// <summary>The label of a Jira comment's own text.</summary>
    public static readonly TextEntry BuilderComment = new("builder.comment", "Comment", kind: TextKind.Label);

    /// <summary>In a Jira step's text box while it is empty.</summary>
    public static readonly TextEntry BuilderJiraTextHint = new("builder.jira.text.hint", "Optional");

    /// <summary>Under the summary: the summary as it will be created.</summary>
    public static readonly TextEntry BuilderJiraPreview = new("builder.jira.preview", "Preview: {summary}");

    /// <summary>Under a Jira step's text: the placeholders it can use.</summary>
    public static readonly TextEntry BuilderJiraPlaceholders = new("builder.jira.placeholders", "Placeholders: {names}");

    /// <summary>What the summary box does, for a screen reader and a tooltip.</summary>
    public static readonly TextEntry BuilderIssueSummaryTip = new("builder.issue.summary.tip", "The new issue's summary. Leave empty to use the runbook's name.");

    /// <summary>What a Jira step's text box does, for a screen reader and a tooltip.</summary>
    public static readonly TextEntry BuilderJiraTextTip = new("builder.jira.text.tip", "Goes above the check results. Placeholders are filled in when the runbook runs.");

    /// <summary>The label of the choice of whether the check results go in.</summary>
    public static readonly TextEntry BuilderResults = new("builder.results", "Check results", kind: TextKind.Label);

    /// <summary>What the choice of whether the check results go in does, and what a check that fails does to the step.</summary>
    public static readonly TextEntry BuilderResultsTip = new("builder.results.tip", "Includes what each earlier check found and lists a check that fails with the reason; without results, a failed check skips this step.");

    /// <summary>The check results go in.</summary>
    public static readonly TextEntry BuilderResultsInclude = new("builder.results.include", "Include");

    /// <summary>The check results are left out.</summary>
    public static readonly TextEntry BuilderResultsOmit = new("builder.results.omit", "Don't include");

    /// <summary>The label of the choice of when a new issue is created.</summary>
    public static readonly TextEntry BuilderCreate = new("builder.create", "Create", kind: TextKind.Label);

    /// <summary>A new issue each day.</summary>
    public static readonly TextEntry BuilderOncePerDay = new("builder.once.per.day", "Once a day");

    /// <summary>A new issue only while none is open.</summary>
    public static readonly TextEntry BuilderOnceWhileOpen = new("builder.once.while.open", "Only if none is open");

    /// <summary>The label of a new issue's priority.</summary>
    public static readonly TextEntry BuilderPriority = new("builder.priority", "Priority", kind: TextKind.Label);

    /// <summary>The label of who a new issue is given to.</summary>
    public static readonly TextEntry BuilderAssignee = new("builder.assignee", "Assignee", kind: TextKind.Label);

    /// <summary>No name.</summary>
    public static readonly TextEntry BuilderProblemName = new("builder.problem.name", "Name is required.");

    /// <summary>No steps.</summary>
    public static readonly TextEntry BuilderProblemSteps = new("builder.problem.steps", "Add at least one step.");

    /// <summary>A PIM step with no role.</summary>
    public static readonly TextEntry BuilderProblemRole = new("builder.problem.role", "Step {number}: Role is required.");

    /// <summary>A PIM step with no reason.</summary>
    public static readonly TextEntry BuilderProblemReason = new("builder.problem.reason", "Step {number}: Reason is required.");

    /// <summary>A hunt with no name.</summary>
    public static readonly TextEntry BuilderProblemHuntName = new("builder.problem.hunt.name", "Step {number}: Name is required.");

    /// <summary>A hunt with no query.</summary>
    public static readonly TextEntry BuilderProblemQuery = new("builder.problem.query", "Step {number}: Query is required.");

    /// <summary>A hunt whose query has a mistake the checks found, which would stop it running.</summary>
    public static readonly TextEntry BuilderProblemQueryMistake = new("builder.problem.query.mistake", "Step {number}: Query has an error at {position}: {problem}");

    /// <summary>A hunt step's workspace that names none.</summary>
    public static readonly TextEntry BuilderProblemWorkspace = new("builder.problem.workspace", "Step {number}: Workspace isn't a valid workspace name, resource ID or workspace ID. Select one from the list.");

    /// <summary>The workspace field's label.</summary>
    public static readonly TextEntry BuilderWorkspace = new("builder.workspace", "Workspace", kind: TextKind.Label);

    /// <summary>Where a hunt runs, in its summary.</summary>
    public static readonly TextEntry BuilderInWorkspace = new("builder.in.workspace", "in {workspace}");

    /// <summary>A Jira record with no good issue key.</summary>
    public static readonly TextEntry BuilderProblemIssue = new("builder.problem.issue", "Step {number}: Issue is required.");

    /// <summary>A step that raises an issue has no project, or not a key.</summary>
    public static readonly TextEntry BuilderProblemProject = new("builder.problem.project", "Step {number}: Project is required.");

    /// <summary>A step that raises an issue has no kind of issue.</summary>
    public static readonly TextEntry BuilderProblemIssueType = new("builder.problem.issue.type", "Step {number}: Issue type is required.");

    /// <summary>What stops a save when the project picked has no issue type of the name held.</summary>
    public static readonly TextEntry BuilderProblemTypeMissing = new("builder.problem.type.missing", "Step {number}: {project} has no issue type {type}. Select another issue type.");

    /// <summary>What Jira's create screen for the step's issue type can't take, with what to do: the run would say the same.</summary>
    public static readonly TextEntry BuilderProblemJira = new("builder.problem.jira", "Step {number}: {problem}");

    /// <summary>A step that raises an issue has a summary Jira would not take.</summary>
    public static readonly TextEntry BuilderProblemSummary = new("builder.problem.summary", "Step {number}: Summary must be one line of up to 255 characters.");

    /// <summary>A Jira step's text is too long, or holds a control character.</summary>
    public static readonly TextEntry BuilderProblemText = new("builder.problem.text", "Step {number}: {field} must be up to 10,000 characters, with no control characters.");

    /// <summary>A Jira step's text names a placeholder the runbook doesn't have.</summary>
    public static readonly TextEntry BuilderProblemPlaceholder = new("builder.problem.placeholder", "Step {number}: {field} uses {placeholder}, which isn't an input of this runbook. Available placeholders: {names}.");

    /// <summary>A new issue's summary names a note, which goes only in its description.</summary>
    public static readonly TextEntry BuilderProblemNoteSummary = new("builder.problem.note.summary", "Step {number}: Summary can't use {placeholder}, which is a note. Use it in the description.");

    /// <summary>A step that raises an issue is set to someone who can't be assigned its issues.</summary>
    public static readonly TextEntry BuilderProblemAssigneeMissing = new("builder.problem.assignee.missing", "Step {number}: The assignee can't be assigned issues in {project}. Select another assignee.");

    /// <summary>A comment step with nothing to say.</summary>
    public static readonly TextEntry BuilderProblemComment = new("builder.problem.comment", "Step {number}: Comment is required when check results aren't included.");

    /// <summary>A manual check with no instructions.</summary>
    public static readonly TextEntry BuilderProblemInstructions = new("builder.problem.instructions", "Step {number}: Instructions is required.");

    /// <summary>A manual check's instructions too long, or holding a control character.</summary>
    public static readonly TextEntry BuilderProblemInstructionsText = new("builder.problem.instructions.text", "Step {number}: Instructions must be up to 2,000 characters, with no control characters.");

    /// <summary>A manual check's link that isn't an https address.</summary>
    public static readonly TextEntry BuilderProblemLink = new("builder.problem.link", "Step {number}: Link must be an https address, such as https://contoso.sharepoint.com/sites/soc.");

    /// <summary>A Read incident step with no Incident input to take the incident's ID from.</summary>
    public static readonly TextEntry BuilderProblemIncident = new("builder.problem.incident", "Step {number}: Incident input is required. Add an input of type Incident.");

    /// <summary>A step that raises an issue has a label Jira would not take, or too many.</summary>
    public static readonly TextEntry BuilderProblemLabels = new("builder.problem.labels", "Step {number}: Labels: use at most 10, each up to 255 characters.");

    /// <summary>A problem: a hunt uses a column of a step that is no longer before it.</summary>
    public static readonly TextEntry BuilderProblemUse = new("builder.problem.use", "Step {number}: a column comes from a step that's no longer before it. Remove the column, or reorder the steps.");

    /// <summary>A pivot's input is not one of the runbook's inputs of the type it searches.</summary>
    public static readonly TextEntry BuilderProblemPivotInput = new("builder.problem.pivot.input", "Step {number}: Indicators uses {placeholder}, which isn't an input of this type in this runbook. Select another, or add the input under Inputs.");

    /// <summary>A pivot with nothing to search.</summary>
    public static readonly TextEntry BuilderProblemPivotNothing = new("builder.problem.pivot.nothing", "Step {number}: Indicators is required. Select an input, or add a column from an earlier step.");

    /// <summary>A device check's devices include an input the runbook doesn't have.</summary>
    public static readonly TextEntry BuilderProblemDeviceInput = new("builder.problem.device.input", "Step {number}: Devices uses {placeholder}, which isn't a device input of this runbook. Turn it off, or add the input under Inputs.");

    /// <summary>A device check with no devices to check.</summary>
    public static readonly TextEntry BuilderProblemDevicesNothing = new("builder.problem.devices.nothing", "Step {number}: Devices is required. Select an input, or add a column from an earlier step.");

    /// <summary>A problem: a step runs only if a step that is no longer before it.</summary>
    public static readonly TextEntry BuilderProblemOnlyIf = new("builder.problem.only.if", "Step {number}: the run condition refers to a step that's no longer before it. Choose another step, or Always.");

    /// <summary>A Jira record with nothing to record.</summary>
    public static readonly TextEntry BuilderProblemRecord = new("builder.problem.record", "Step {number}: a Jira step needs an earlier hunt or check to report on, such as Check incidents.");

    /// <summary>Something the settings file's own rules refuse.</summary>
    public static readonly TextEntry BuilderProblemRules = new("builder.problem.rules", "This runbook isn't valid: {problem}");

    /// <summary>The person's file cannot be read.</summary>
    public static readonly TextEntry BuilderFileBroken = new("builder.file.broken", "Couldn't read your runbooks file, so nothing will be saved over it: {problem} Fix or move the file, then reopen this page.");

    /// <summary>The save button.</summary>
    public static readonly TextEntry BuilderSave = new("builder.save", "Save");

    /// <summary>Saved.</summary>
    public static readonly TextEntry BuilderSaved = new("builder.saved", "Saved {name} to My runbooks.");

    /// <summary>Not saved.</summary>
    public static readonly TextEntry BuilderNotSaved = new("builder.not.saved", "Couldn't save {name}: the file couldn't be written. Try again.");

    /// <summary>Running, so not saved.</summary>
    public static readonly TextEntry BuilderRunning = new("builder.running", "{name} is running. Save when the run finishes.");

    /// <summary>All saved.</summary>
    public static readonly TextEntry BuilderUpToDate = new("builder.up.to.date", "Saved");

    /// <summary>Changes not saved.</summary>
    public static readonly TextEntry BuilderChanged = new("builder.changed", "Unsaved changes");

    /// <summary>The delete button.</summary>
    public static readonly TextEntry BuilderDelete = new("builder.delete", "Delete...");

    /// <summary>Asked before deleting.</summary>
    public static readonly TextEntry BuilderDeleteAsk = new("builder.delete.ask", "Delete {name}? Its run history is kept.");

    /// <summary>Delete it.</summary>
    public static readonly TextEntry BuilderDeleteYes = new("builder.delete.yes", "Delete");

    /// <summary>Keep it.</summary>
    public static readonly TextEntry BuilderDeleteNo = new("builder.delete.no", "Cancel");

    /// <summary>Deleted.</summary>
    public static readonly TextEntry BuilderDeleted = new("builder.deleted", "Deleted {name}.");

    /// <summary>Changes not saved, on leaving.</summary>
    public static readonly TextEntry BuilderUnsaved = new("builder.unsaved", "{name} has unsaved changes.");

    /// <summary>Changes not saved, as the window closes or Windows ends the session.</summary>
    public static readonly TextEntry BuilderUnsavedClosing = new("builder.unsaved.closing", "Save changes to {name} before closing?");

    /// <summary>Let the changes go, and go on.</summary>
    public static readonly TextEntry BuilderDiscard = new("builder.discard", "Don't save");

    /// <summary>Stay, with the changes as they are.</summary>
    public static readonly TextEntry BuilderKeepEditing = new("builder.keep.editing", "Cancel");

    /// <summary>The code toggle.</summary>
    public static readonly TextEntry BuilderShowCode = new("builder.show.code", "JSON");

    /// <summary>The code toggle's tip.</summary>
    public static readonly TextEntry BuilderShowCodeTip = new("builder.show.code.tip", "Shows the runbook as JSON, to edit, copy or export.");

    /// <summary>What the code panel is for, under its label.</summary>
    public static readonly TextEntry BuilderCodeHint = new("builder.code.hint", "Edit the JSON and the steps update once it's valid. To share the runbook, paste it into a team settings file or use Export.");

    /// <summary>The code panel's label.</summary>
    public static readonly TextEntry BuilderCodeLabel = new("builder.code.label", "Runbook JSON", kind: TextKind.Label);

    /// <summary>The copy code button.</summary>
    public static readonly TextEntry BuilderCopyCode = new("builder.copy.code", "Copy");

    /// <summary>Code copied.</summary>
    public static readonly TextEntry BuilderCodeCopied = new("builder.code.copied", "Copied {name} as JSON.");

    /// <summary>Code not copied.</summary>
    public static readonly TextEntry BuilderCodeNotCopied = new("builder.code.not.copied", "Couldn't copy the JSON: the clipboard is in use. Try again.");

    /// <summary>Where JSON typed into the code box came from, to name in a problem.</summary>
    public static readonly TextEntry BuilderCodeWhere = new("builder.code.where", "the JSON editor");

    /// <summary>JSON that holds more or fewer runbooks than one.</summary>
    public static readonly TextEntry BuilderCodeOne = new("builder.code.one", "The JSON must hold exactly one runbook. It holds {count}.");

    /// <summary>Under JSON typed that reads as a runbook, when Save would write it otherwise, as the steps have it.</summary>
    public static readonly TextEntry BuilderCodeDiffers = new("builder.code.differs", "Save writes this runbook as the steps show it, which differs from this JSON.");

    /// <summary>Puts what Save would write in place of the JSON typed.</summary>
    public static readonly TextEntry BuilderCodeRewrite = new("builder.code.rewrite", "Show what Save writes");

    /// <summary>The export button.</summary>
    public static readonly TextEntry BuilderExport = new("builder.export", "Export...");

    /// <summary>The export button's tip.</summary>
    public static readonly TextEntry BuilderExportTip = new("builder.export.tip", "Saves this runbook to a JSON file that others can import.");

    /// <summary>The import button.</summary>
    public static readonly TextEntry BuilderImport = new("builder.import", "Import...");

    /// <summary>The import button's tip.</summary>
    public static readonly TextEntry BuilderImportTip = new("builder.import.tip", "Opens an exported runbook file for review before you save it.");

    /// <summary>The import dialog's title.</summary>
    public static readonly TextEntry BuilderImportTitle = new("builder.import.title", "Import runbook");

    /// <summary>The kind of file a runbook is exported as, for the dialogs' list of types.</summary>
    public static readonly TextEntry BuilderFileKind = new("builder.file.kind", "Runbook JSON");

    /// <summary>A runbook exported.</summary>
    public static readonly TextEntry BuilderExported = new("builder.exported", "Exported {name}.");

    /// <summary>A runbook not exported.</summary>
    public static readonly TextEntry BuilderNotExported = new("builder.not.exported", "Couldn't export {name} to that location. Choose another folder.");

    /// <summary>A runbook imported.</summary>
    public static readonly TextEntry BuilderImported = new("builder.imported", "Imported {name} from {file}. Review it, then save.");

    /// <summary>A file too large to be a runbook.</summary>
    public static readonly TextEntry BuilderImportTooLarge = new("builder.import.too.large", "Couldn't import {file}: it's larger than the 1 MB limit.");

    /// <summary>A file that could not be read.</summary>
    public static readonly TextEntry BuilderImportUnreadable = new("builder.import.unreadable", "Couldn't read {file}: {problem}");

    /// <summary>A file that does not hold one runbook that reads well.</summary>
    public static readonly TextEntry BuilderImportBroken = new("builder.import.broken", "{file} isn't a valid runbook: {problem}");

    /// <summary>Move a step up.</summary>
    public static readonly TextEntry BuilderUp = new("builder.up", "Move up");

    /// <summary>Move a step down.</summary>
    public static readonly TextEntry BuilderDown = new("builder.down", "Move down");

    /// <summary>Remove a step.</summary>
    public static readonly TextEntry BuilderRemove = new("builder.remove", "Remove");

    /// <summary>Duplicate a step.</summary>
    public static readonly TextEntry BuilderDuplicate = new("builder.duplicate", "Duplicate");

    /// <summary>What Duplicate does.</summary>
    public static readonly TextEntry BuilderDuplicateTip = new("builder.duplicate.tip", "Adds a copy of this step after it.");

    /// <summary>The card's button that runs a step that only reads on its own, and the panel's under it.</summary>
    public static readonly TextEntry BuilderTryRun = new("builder.try.run", "Run step");

    /// <summary>The card's button that previews a step that changes something on its own, and the panel's under it.</summary>
    public static readonly TextEntry BuilderTryPreview = new("builder.try.preview", "Preview step");

    /// <summary>What Run step does.</summary>
    public static readonly TextEntry BuilderTryRunTip = new("builder.try.run.tip", "Runs this step on its own and shows the result under it.");

    /// <summary>What Preview step does.</summary>
    public static readonly TextEntry BuilderTryPreviewTip = new("builder.try.preview.tip", "Runs this step's reads and shows what it would send under it, without sending it.");

    /// <summary>Why Run step and Preview step are off: one step at a time is run on its own.</summary>
    public static readonly TextEntry BuilderTryBusy = new("builder.try.busy", "A step is running. Wait for it to finish, or cancel it.");

    /// <summary>Said under a step given lists from steps before it, which don't run when it runs on its own.</summary>
    public static readonly TextEntry BuilderTryLists = new(
        "builder.try.lists",
        "The list {lists} is empty: steps before this one don't run with {action}.",
        "The lists {lists} are empty: steps before this one don't run with {action}.");

    /// <summary>Said under a Jira step that includes the results of the checks before it, which don't run when it runs on its own.</summary>
    public static readonly TextEntry BuilderTryChecks = new("builder.try.checks", "No check results are included: steps before this one don't run with {action}.");

    /// <summary>How many rows a step run on its own found, when they are more than are drawn.</summary>
    public static readonly TextEntry BuilderTryRowsFirst = new("builder.try.rows.first", "Showing the first {shown} of {count} rows.");

    /// <summary>A step that couldn't be run on its own, with why.</summary>
    public static readonly TextEntry BuilderTryUnbuilt = new("builder.try.unbuilt", "Couldn't start the step: {problem}");

    /// <summary>A step that couldn't be run on its own as its settings are, for no reason the app can put in words.</summary>
    public static readonly TextEntry BuilderTryUnbuiltSettings = new("builder.try.unbuilt.settings", "Couldn't start the step: its settings can't be used as they are.");

    /// <summary>A step run on its own whose sign-in needs the person, in place of the run page's hint.</summary>
    public static readonly TextEntry BuilderTrySignInHint = new("builder.try.sign.in.hint", "Sign in from the header, then select {action} again.");

    /// <summary>A Jira step run on its own with no API token, in place of the run page's hint.</summary>
    public static readonly TextEntry BuilderTryTokenHint = new("builder.try.token.hint", "Add an API token on the Jira page, then select {action} again.");

    /// <summary>Stops a step running on its own.</summary>
    public static readonly TextEntry BuilderTryCancel = new("builder.try.cancel", "Cancel");

    /// <summary>Takes away what a step run on its own found.</summary>
    public static readonly TextEntry BuilderTryClose = new("builder.try.close", "Close");

    /// <summary>Said once a step is removed, with Undo beside it.</summary>
    public static readonly TextEntry BuilderRemoved = new("builder.removed", "Removed {name}.");

    /// <summary>The button that puts back the step removed last.</summary>
    public static readonly TextEntry BuilderUndo = new("builder.undo", "Undo");

    /// <summary>What Undo does.</summary>
    public static readonly TextEntry BuilderUndoTip = new("builder.undo.tip", "Puts the step back where it was, with its settings.");

    /// <summary>What a screen reader says for Undo, naming the step it puts back.</summary>
    public static readonly TextEntry BuilderUndoSpoken = new("builder.undo.spoken", "Undo removing {name}");

    /// <summary>Why the app will not switch or read its settings again: a runbook being built has changes not saved.</summary>
    public static readonly TextEntry ProfilesBusyBuilder = new("profiles.busy.builder", "{name} has unsaved changes on the My runbooks page. Save or discard them first.");

    /// <summary>Why the app will not switch or read its settings again: a step of a runbook being built is running on its own.</summary>
    public static readonly TextEntry ProfilesBusyTrial = new("profiles.busy.trial", "A step is running on the My runbooks page. Cancel it or wait for it to finish.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteBuilderNew = new("palette.builder.new", "New runbook");

    /// <summary>A role with the scope it is named by.</summary>
    public static readonly TextEntry BuilderPimHeld = new("builder.pim.held", "{role} ({scope})");

    /// <summary>Under a pick list while it is read.</summary>
    public static readonly TextEntry BuilderPickLoading = new("builder.pick.loading", "Loading...");

    /// <summary>Under a pick list that could not be read.</summary>
    public static readonly TextEntry BuilderPickFailed = new("builder.pick.failed", "Couldn't load the list: {problem}");

    /// <summary>The button that reads a pick list again.</summary>
    public static readonly TextEntry BuilderPickRefresh = new("builder.pick.refresh", "Refresh");

    /// <summary>What the refresh button does, for a screen reader.</summary>
    public static readonly TextEntry BuilderPickRefreshTip = new("builder.pick.refresh.tip", "Reloads the list.");

    /// <summary>Under a list read from the open profile when the runbook's sign-in names another.</summary>
    public static readonly TextEntry BuilderPickElsewhere = new("builder.pick.elsewhere", "Read from {open}. This runbook runs on {profile}.");

    /// <summary>In the role box while no role is picked.</summary>
    public static readonly TextEntry BuilderPickRolePrompt = new("builder.pick.role.prompt", "Select a role");

    /// <summary>In a workspace box while no workspace is picked.</summary>
    public static readonly TextEntry BuilderPickWorkspacePrompt = new("builder.pick.workspace.prompt", "Select a workspace");

    /// <summary>In the project box while no project is picked.</summary>
    public static readonly TextEntry BuilderPickProjectPrompt = new("builder.pick.project.prompt", "Select a project");

    /// <summary>In the issue type box while no issue type is picked.</summary>
    public static readonly TextEntry BuilderPickTypePrompt = new("builder.pick.type.prompt", "Select an issue type");

    /// <summary>In the issue box while no issue is picked.</summary>
    public static readonly TextEntry BuilderPickIssuePrompt = new("builder.pick.issue.prompt", "Select an issue");

    /// <summary>In the profile box while no profile is picked.</summary>
    public static readonly TextEntry BuilderPickProfilePrompt = new("builder.pick.profile.prompt", "Select a profile");

    /// <summary>Under the role list when the profile has no eligible role.</summary>
    public static readonly TextEntry BuilderPickRolesNone = new("builder.pick.roles.none", "No eligible roles on this profile.");

    /// <summary>Beside a role kept in the runbook that the profile isn't eligible for.</summary>
    public static readonly TextEntry BuilderPickRoleMissing = new("builder.pick.role.missing", "Not eligible on this profile");

    /// <summary>What a role in the list is, and where: an area, then a scope.</summary>
    public static readonly TextEntry BuilderPickRoleDetail = new("builder.pick.role.detail", "{area}, {scope}");

    /// <summary>Under the role list when PIM couldn't be read for one area.</summary>
    public static readonly TextEntry BuilderPickRolesPart = new("builder.pick.roles.part", "Couldn't load {area} roles: {problem}");

    /// <summary>The workspace choice that runs a hunt in Defender XDR.</summary>
    public static readonly TextEntry BuilderPickXdr = new("builder.pick.xdr", "Defender XDR (advanced hunting)");

    /// <summary>The workspace choice that uses the profile's own workspace.</summary>
    public static readonly TextEntry BuilderPickProfileWorkspace = new("builder.pick.profile.workspace", "Profile default");

    /// <summary>Under the workspace list when there are none.</summary>
    public static readonly TextEntry BuilderPickWorkspacesNone = new("builder.pick.workspaces.none", "No Log Analytics workspaces on this profile.");

    /// <summary>Beside a workspace kept in the runbook that the profile can't read.</summary>
    public static readonly TextEntry BuilderPickWorkspaceMissing = new("builder.pick.workspace.missing", "Not found on this profile");

    /// <summary>Where a workspace in the list is: its resource group.</summary>
    public static readonly TextEntry BuilderPickWorkspaceDetail = new("builder.pick.workspace.detail", "Resource group {group}");

    /// <summary>Under a Jira list when no Jira site is set up.</summary>
    public static readonly TextEntry BuilderPickNoJira = new("builder.pick.no.jira", "Add a Jira site in Settings to load this list.");

    /// <summary>Under a list when the profile has nothing to read it from.</summary>
    public static readonly TextEntry BuilderPickNoProfile = new("builder.pick.no.profile", "Sign in to load this list.");

    /// <summary>Under the project list when there are none.</summary>
    public static readonly TextEntry BuilderPickProjectsNone = new("builder.pick.projects.none", "No Jira projects found.");

    /// <summary>Beside a project kept in the runbook that Jira doesn't have.</summary>
    public static readonly TextEntry BuilderPickProjectMissing = new("builder.pick.project.missing", "Not found in Jira");

    /// <summary>Under the issue type list before a project is chosen.</summary>
    public static readonly TextEntry BuilderPickTypesNoProject = new("builder.pick.types.no.project", "Select a project first.");

    /// <summary>Under the issue type list when the project has none.</summary>
    public static readonly TextEntry BuilderPickTypesNone = new("builder.pick.types.none", "No issue types in this project.");

    /// <summary>Beside an issue type kept in the runbook that the project doesn't have.</summary>
    public static readonly TextEntry BuilderPickTypeMissing = new("builder.pick.type.missing", "Not an issue type in this project");

    /// <summary>Under the issue list when there are no open issues.</summary>
    public static readonly TextEntry BuilderPickIssuesNone = new("builder.pick.issues.none", "No open issues found.");

    /// <summary>Beside an issue kept in the runbook that isn't among the open issues.</summary>
    public static readonly TextEntry BuilderPickIssueMissing = new("builder.pick.issue.missing", "Not in the most recently updated open issues");

    /// <summary>The priority choice that leaves it to the project.</summary>
    public static readonly TextEntry BuilderPickProjectDefault = new("builder.pick.project.default", "Project default");

    /// <summary>In the priority box while no priority is picked.</summary>
    public static readonly TextEntry BuilderPickPriorityPrompt = new("builder.pick.priority.prompt", "Select a priority");

    /// <summary>Under the priority list before a project and an issue type are chosen, or when the type isn't the project's.</summary>
    public static readonly TextEntry BuilderPickPrioritiesNoType = new("builder.pick.priorities.no.type", "Select a project and an issue type first.");

    /// <summary>Under the priority list when the issue type takes none.</summary>
    public static readonly TextEntry BuilderPickPrioritiesNone = new("builder.pick.priorities.none", "This issue type doesn't take a priority.");

    /// <summary>Beside a priority kept in the runbook that the issue type doesn't have.</summary>
    public static readonly TextEntry BuilderPickPriorityMissing = new("builder.pick.priority.missing", "Not a priority of this issue type");

    /// <summary>The assignee choice that leaves it to the project.</summary>
    public static readonly TextEntry BuilderPickAutomatic = new("builder.pick.automatic", "Automatic");

    /// <summary>What that choice means.</summary>
    public static readonly TextEntry BuilderPickAutomaticDetail = new("builder.pick.automatic.detail", "Project default");

    /// <summary>The assignee choice that leaves the issue unassigned.</summary>
    public static readonly TextEntry BuilderPickUnassigned = new("builder.pick.unassigned", "Unassigned");

    /// <summary>The assignee choice that gives the issue to the account the runbook runs as.</summary>
    public static readonly TextEntry BuilderPickMe = new("builder.pick.me", "Me");

    /// <summary>What that choice means.</summary>
    public static readonly TextEntry BuilderPickMeDetail = new("builder.pick.me.detail", "The signed-in Jira account");

    /// <summary>In the assignee box while no assignee is picked.</summary>
    public static readonly TextEntry BuilderPickAssigneePrompt = new("builder.pick.assignee.prompt", "Select an assignee");

    /// <summary>Under the assignee list when nobody can be assigned.</summary>
    public static readonly TextEntry BuilderPickAssigneesNone = new("builder.pick.assignees.none", "No one can be assigned issues in this project.");

    /// <summary>Under the assignee list when the project has more people than are read.</summary>
    public static readonly TextEntry BuilderPickAssigneesMore = new("builder.pick.assignees.more", "Showing the first {count} people who can be assigned.");

    /// <summary>Beside an assignee kept in the runbook who can't be assigned the project's issues.</summary>
    public static readonly TextEntry BuilderPickAssigneeMissing = new("builder.pick.assignee.missing", "Can't be assigned issues in this project");

    /// <summary>The profile label on a sign-in step.</summary>
    public static readonly TextEntry BuilderProfile = new("builder.profile", "Profile", kind: TextKind.Label);

    /// <summary>The profile choice that lets a runbook run on whichever profile is open.</summary>
    public static readonly TextEntry BuilderPickAnyProfile = new("builder.pick.any.profile", "Any profile");

    /// <summary>What that choice means.</summary>
    public static readonly TextEntry BuilderPickAnyProfileDetail = new("builder.pick.any.profile.detail", "Runs on the open profile");

    /// <summary>What a profile in the list is: how it signs in, and what it points at.</summary>
    public static readonly TextEntry BuilderPickProfileDetail = new("builder.pick.profile.detail", "{method}, {target}");

    /// <summary>Beside a profile kept in the runbook that the settings file doesn't have.</summary>
    public static readonly TextEntry BuilderPickProfileMissing = new("builder.pick.profile.missing", "Not in the settings file");

    /// <summary>Under the profile list when there are none.</summary>
    public static readonly TextEntry BuilderPickProfilesNone = new("builder.pick.profiles.none", "No profiles in the settings file.");

    /// <summary>A sign-in step's summary, when its runbook is set to one profile.</summary>
    public static readonly TextEntry BuilderSignInSummary = new("builder.sign.in.summary", "Checks {profile} is signed in before later steps run.");

    /// <summary>Under a sign-in step's profile when it is not the profile that is open.</summary>
    public static readonly TextEntry BuilderSignInOtherProfile = new("builder.sign.in.other.profile", "Runs on {profile} only. Lists on this page are read from the open profile, {open}.");
}
