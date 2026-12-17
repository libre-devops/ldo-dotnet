using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The builder's name on the rail.</summary>
    public static readonly TextEntry BuilderName = new("builder.name", "My runbooks");

    /// <summary>The line above its title: the file it writes.</summary>
    public static readonly TextEntry BuilderPrompt = new("builder.prompt", "# my-runbooks.json", kind: TextKind.Decoration);

    /// <summary>Its title.</summary>
    public static readonly TextEntry BuilderTitle = new("builder.title", "Build your own runbooks");

    /// <summary>What it is for.</summary>
    public static readonly TextEntry BuilderIntro = new("builder.intro", "Drag steps into a runbook of your own, set each one up, and save it: it joins the rail beside the team's. It is kept for you alone, as the same JSON a team writes.");

    /// <summary>The label over the person's own runbooks.</summary>
    public static readonly TextEntry BuilderMineLabel = new("builder.mine.label", "Yours", kind: TextKind.Label);

    /// <summary>None of their own yet.</summary>
    public static readonly TextEntry BuilderMineNone = new("builder.mine.none", "None saved yet.");

    /// <summary>How many steps a runbook has.</summary>
    public static readonly TextEntry BuilderStepsCount = new("builder.steps.count", "{count} step", "{count} steps");

    /// <summary>The button for a new runbook.</summary>
    public static readonly TextEntry BuilderNew = new("builder.new", "New runbook");

    /// <summary>The label over the team's runbooks.</summary>
    public static readonly TextEntry BuilderTeamLabel = new("builder.team.label", "Start from the team's", kind: TextKind.Label);

    /// <summary>A team runbook's tip.</summary>
    public static readonly TextEntry BuilderTeamTip = new("builder.team.tip", "Copy {name} to change as your own: the team's stays as it is.");

    /// <summary>A copy's name.</summary>
    public static readonly TextEntry BuilderCopyName = new("builder.copy.name", "{name} (mine)");

    /// <summary>The title of a runbook not named yet.</summary>
    public static readonly TextEntry BuilderUntitled = new("builder.untitled", "New runbook");

    /// <summary>The name label.</summary>
    public static readonly TextEntry BuilderNameLabel = new("builder.name.label", "Name", kind: TextKind.Label);

    /// <summary>The name box's hint.</summary>
    public static readonly TextEntry BuilderNameHint = new("builder.name.hint", "Morning MDE check");

    /// <summary>The purpose label.</summary>
    public static readonly TextEntry BuilderPurposeLabel = new("builder.purpose.label", "What it is for", kind: TextKind.Label);

    /// <summary>The purpose box's hint.</summary>
    public static readonly TextEntry BuilderPurposeHint = new("builder.purpose.hint", "Optional: shown under its name");

    /// <summary>The steps label.</summary>
    public static readonly TextEntry BuilderStepsLabel = new("builder.steps.label", "Steps", kind: TextKind.Label);

    /// <summary>No steps yet.</summary>
    public static readonly TextEntry BuilderEmpty = new("builder.empty", "Drag a step here from the right, or choose one there.");

    /// <summary>How the steps wait for each other.</summary>
    public static readonly TextEntry BuilderOrderNote = new("builder.order.note", "Steps after a sign-in or a role wait for it, and the checks then run side by side. A Jira record waits for the checks before it, and records what they found.");

    /// <summary>The label over the steps to add.</summary>
    public static readonly TextEntry BuilderBlocksLabel = new("builder.blocks.label", "Steps to add", kind: TextKind.Label);

    /// <summary>How to add one.</summary>
    public static readonly TextEntry BuilderBlocksHint = new("builder.blocks.hint", "Drag one into the runbook, or choose it to add it after the step chosen.");

    /// <summary>A sign-in step.</summary>
    public static readonly TextEntry BlockSignInName = new("block.sign.in.name", "Sign in");

    /// <summary>What a sign-in step does.</summary>
    public static readonly TextEntry BlockSignInPurpose = new("block.sign.in.purpose", "Checks the profile is signed in before the rest runs.");

    /// <summary>A PIM step.</summary>
    public static readonly TextEntry BlockPimName = new("block.pim.name", "Activate a PIM role");

    /// <summary>What a PIM step does.</summary>
    public static readonly TextEntry BlockPimPurpose = new("block.pim.purpose", "Activates a role of yours unless it is active, and passes if you hold none.");

    /// <summary>A PIM read step.</summary>
    public static readonly TextEntry BlockPimReadName = new("block.pim.read.name", "Read your PIM roles");

    /// <summary>What a PIM read step does.</summary>
    public static readonly TextEntry BlockPimReadPurpose = new("block.pim.read.purpose", "Lists the roles you hold, eligible and active.");

    /// <summary>An alerts step.</summary>
    public static readonly TextEntry BlockAlertsName = new("block.alerts.name", "Check alerts");

    /// <summary>What an alerts step does.</summary>
    public static readonly TextEntry BlockAlertsPurpose = new("block.alerts.purpose", "Reads Defender for Endpoint's alerts, and can expect none.");

    /// <summary>An approvals step.</summary>
    public static readonly TextEntry BlockApprovalsName = new("block.approvals.name", "Check approvals");

    /// <summary>What an approvals step does.</summary>
    public static readonly TextEntry BlockApprovalsPurpose = new("block.approvals.purpose", "Lists the PIM requests waiting on you to approve them, and expects none.");

    /// <summary>An expiry step.</summary>
    public static readonly TextEntry BlockExpiryName = new("block.expiry.name", "Check expiry");

    /// <summary>What an expiry step does.</summary>
    public static readonly TextEntry BlockExpiryPurpose = new("block.expiry.purpose", "Finds app secrets and certificates, and the profile's vault items, ended or ending soon.");

    /// <summary>The label of the row that sets what a step runs only if.</summary>
    public static readonly TextEntry BuilderOnlyIf = new("builder.only.if", "Only if", kind: TextKind.Label);

    /// <summary>What the Only if row is for.</summary>
    public static readonly TextEntry BuilderOnlyIfTip = new("builder.only.if.tip", "Run this step only when a step before it ended a certain way, such as a deeper hunt only if the alerts check found some. When it is not so, the step shows Not needed and the rest of the run carries on.");

    /// <summary>The label of the row that gives a hunt columns of earlier steps.</summary>
    public static readonly TextEntry BuilderUses = new("builder.uses", "Uses", kind: TextKind.Label);

    /// <summary>The label over what the runbook asks for at Run.</summary>
    public static readonly TextEntry BuilderAsks = new("builder.asks", "Asks for at Run", kind: TextKind.Label);

    /// <summary>What asking for something at Run does.</summary>
    public static readonly TextEntry BuilderAsksTip = new("builder.asks.tip", "Something to fill in before each run, such as the device to look into. It is checked as its kind says, then given to every hunt as a string by its name: where DeviceName =~ device.");

    /// <summary>One thing the runbook asks for at Run, as its line shows it.</summary>
    public static readonly TextEntry BuilderAskWhat = new("builder.ask.what", "{name}: {kind}");

    /// <summary>The field for the name hunts call what is asked for.</summary>
    public static readonly TextEntry BuilderAskName = new("builder.ask.name", "Name, as hunts call it");

    /// <summary>The switch that lets a run start without it.</summary>
    public static readonly TextEntry BuilderAskOptional = new("builder.ask.optional", "May be left empty");

    /// <summary>Opens the form for something more the runbook asks for at Run.</summary>
    public static readonly TextEntry BuilderAskOpen = new("builder.ask.open", "Ask for something");

    /// <summary>Closes the form for something the runbook asks for, adding nothing.</summary>
    public static readonly TextEntry BuilderAskCancel = new("builder.ask.cancel", "Cancel");

    /// <summary>Adds what is set up to what the runbook asks for.</summary>
    public static readonly TextEntry BuilderAskAdd = new("builder.ask.add", "Add");

    /// <summary>What the Uses row is for.</summary>
    public static readonly TextEntry BuilderUsesTip = new("builder.uses.tip", "Give the query a column of a step before it, such as the devices the alerts check found, as a list it calls by name: where DeviceName in (alerts_Device). The values go before the query, escaped, never into its text.");

    /// <summary>The hint in the box for a column of a hunt, whose columns are its query's.</summary>
    public static readonly TextEntry BuilderUseColumnHint = new("builder.use.column.hint", "Column, as that hunt's query names it");

    /// <summary>What a screen reader says for the column box.</summary>
    public static readonly TextEntry BuilderUseColumn = new("builder.use.column", "Column");

    /// <summary>What a screen reader says for the box naming the list.</summary>
    public static readonly TextEntry BuilderUseName = new("builder.use.name", "List name, as the query calls it");

    /// <summary>The button that gives the hunt the column chosen.</summary>
    public static readonly TextEntry BuilderUseAdd = new("builder.use.add", "Add");

    /// <summary>The chip for a step that always runs.</summary>
    public static readonly TextEntry BuilderOnlyIfAlways = new("builder.only.if.always", "Always");

    /// <summary>The chip for a step before it, by its number and name.</summary>
    public static readonly TextEntry BuilderOnlyIfStep = new("builder.only.if.step", "{number}. {step}");

    /// <summary>The chip: only if that step found some.</summary>
    public static readonly TextEntry BuilderOnlyIfFoundSome = new("builder.only.if.found.some", "Found some");

    /// <summary>The chip: only if that step found none.</summary>
    public static readonly TextEntry BuilderOnlyIfFoundNone = new("builder.only.if.found.none", "Found none");

    /// <summary>The chip: only if that step needs a look.</summary>
    public static readonly TextEntry BuilderOnlyIfNeedsLook = new("builder.only.if.needs.look", "Needs a look");

    /// <summary>The chip: only if that step looks fine.</summary>
    public static readonly TextEntry BuilderOnlyIfLooksFine = new("builder.only.if.looks.fine", "Looks fine");

    /// <summary>A step card's line saying what it runs only if.</summary>
    public static readonly TextEntry BuilderOnlyIfSummary = new("builder.only.if.summary", "Runs only if {condition}");

    /// <summary>The label for how far ahead an expiry step looks.</summary>
    public static readonly TextEntry BuilderWithin = new("builder.within", "Ends within", kind: TextKind.Label);

    /// <summary>The label for which apps an expiry step reads.</summary>
    public static readonly TextEntry BuilderApps = new("builder.apps", "Apps", kind: TextKind.Label);

    /// <summary>The choice of app registrations alone.</summary>
    public static readonly TextEntry BuilderAppsRegistrations = new("builder.apps.registrations", "App registrations");

    /// <summary>The choice of enterprise apps too.</summary>
    public static readonly TextEntry BuilderAppsEnterprise = new("builder.apps.enterprise", "Enterprise apps too");

    /// <summary>An expiry step's summary.</summary>
    public static readonly TextEntry BuilderExpirySummary = new("builder.expiry.summary", "Ended or ending within {days} days");

    /// <summary>An expiry step's summary, reading the enterprise apps too.</summary>
    public static readonly TextEntry BuilderExpiryEnterprise = new("builder.expiry.enterprise", "enterprise apps too");

    /// <summary>An incidents step.</summary>
    public static readonly TextEntry BlockIncidentsName = new("block.incidents.name", "Check incidents");

    /// <summary>What an incidents step does.</summary>
    public static readonly TextEntry BlockIncidentsPurpose = new("block.incidents.purpose", "Reads Defender XDR's queue, and can expect none.");

    /// <summary>A devices step.</summary>
    public static readonly TextEntry BlockDevicesName = new("block.devices.name", "Devices gone quiet");

    /// <summary>What a devices step does.</summary>
    public static readonly TextEntry BlockDevicesPurpose = new("block.devices.purpose", "Lists devices Defender for Endpoint has not seen lately, and can expect none.");

    /// <summary>The days label.</summary>
    public static readonly TextEntry BuilderDays = new("builder.days", "Not seen for", kind: TextKind.Label);

    /// <summary>A number of days, on a chip.</summary>
    public static readonly TextEntry BuilderDaysChip = new("builder.days.chip", "{days} days");

    /// <summary>A devices step's summary.</summary>
    public static readonly TextEntry BuilderDevicesSummary = new("builder.devices.summary", "Not seen for {days} days");

    /// <summary>The block that reads Defender for Cloud.</summary>
    public static readonly TextEntry BlockDefenderForCloudName = new("block.defender.for.cloud.name", "Defender for Cloud");

    /// <summary>What the block that reads Defender for Cloud does.</summary>
    public static readonly TextEntry BlockDefenderForCloudPurpose = new("block.defender.for.cloud.purpose", "Reads each subscription's secure score and plans, and lists the recommendations failing.");

    /// <summary>The chip that counts High alone.</summary>
    public static readonly TextEntry BuilderCloudHigh = new("builder.cloud.high", "High");

    /// <summary>The chip that counts Medium and High.</summary>
    public static readonly TextEntry BuilderCloudMedium = new("builder.cloud.medium", "Medium");

    /// <summary>The chip that counts every severity.</summary>
    public static readonly TextEntry BuilderCloudAny = new("builder.cloud.any", "Any");

    /// <summary>What a Defender for Cloud step counts.</summary>
    public static readonly TextEntry BuilderCloudSummary = new("builder.cloud.summary", "Failing recommendations, {severity}");

    /// <summary>The ingestion block.</summary>
    public static readonly TextEntry BlockIngestionName = new("block.ingestion.name", "Tables gone quiet");

    /// <summary>What it does.</summary>
    public static readonly TextEntry BlockIngestionPurpose = new("block.ingestion.purpose", "Finds Log Analytics or Sentinel tables that have received nothing lately, from the workspace's Usage table.");

    /// <summary>The ingestion step's window label.</summary>
    public static readonly TextEntry BuilderLooksBack = new("builder.looks.back", "Looks back", kind: TextKind.Label);

    /// <summary>The ingestion step's quiet label.</summary>
    public static readonly TextEntry BuilderQuietAfter = new("builder.quiet.after", "Quiet after", kind: TextKind.Label);

    /// <summary>A number of hours, on a chip.</summary>
    public static readonly TextEntry BuilderHoursChip = new("builder.hours.chip", "{hours} hours");

    /// <summary>An ingestion step's summary.</summary>
    public static readonly TextEntry BuilderIngestionSummary = new("builder.ingestion.summary", "Quiet for {hours} hours, over {days} days");

    /// <summary>An ingestion step's workspace hint.</summary>
    public static readonly TextEntry BuilderIngestionWorkspaceHint = new("builder.ingestion.workspace.hint", "Empty for the profile's workspace");

    /// <summary>An ingestion step's workspace that names none.</summary>
    public static readonly TextEntry BuilderProblemIngestionWorkspace = new("builder.problem.ingestion.workspace", "Step {number}: the workspace is not a Workspace ID (a GUID), a resource id or a workspace's name. Leave it empty to read the profile's workspace.");

    /// <summary>A hunt step.</summary>
    public static readonly TextEntry BlockHuntName = new("block.hunt.name", "Hunt");

    /// <summary>What a hunt step does.</summary>
    public static readonly TextEntry BlockHuntPurpose = new("block.hunt.purpose", "Runs a KQL query in advanced hunting, and can expect rows or none.");

    /// <summary>A Jira check step.</summary>
    public static readonly TextEntry BlockJiraCheckName = new("block.jira.check.name", "Check Jira");

    /// <summary>What a Jira check step does.</summary>
    public static readonly TextEntry BlockJiraCheckPurpose = new("block.jira.check.purpose", "Checks the Jira token still works.");

    /// <summary>A Jira record step.</summary>
    public static readonly TextEntry BlockJiraName = new("block.jira.name", "Record in Jira");

    /// <summary>What a Jira record step does.</summary>
    public static readonly TextEntry BlockJiraPurpose = new("block.jira.purpose", "Comments what the checks before it found on an issue.");

    /// <summary>The name of the block that raises a Jira issue.</summary>
    public static readonly TextEntry BlockJiraIssueName = new("block.jira.issue.name", "Raise a Jira issue");

    /// <summary>What the block that raises a Jira issue does.</summary>
    public static readonly TextEntry BlockJiraIssuePurpose = new("block.jira.issue.purpose", "Raises a new issue with what the checks before it found, once a day.");

    /// <summary>A step's name label.</summary>
    public static readonly TextEntry BuilderStepName = new("builder.step.name", "Name", kind: TextKind.Label);

    /// <summary>A step's name hint.</summary>
    public static readonly TextEntry BuilderStepNameHint = new("builder.step.name.hint", "Optional: its own name on the runbook");

    /// <summary>A hunt's name hint: it needs one.</summary>
    public static readonly TextEntry BuilderHuntNameHint = new("builder.hunt.name.hint", "Defender switched off");

    /// <summary>The area label.</summary>
    public static readonly TextEntry BuilderArea = new("builder.area", "Area", kind: TextKind.Label);

    /// <summary>Entra roles.</summary>
    public static readonly TextEntry BuilderAreaEntra = new("builder.area.entra", "Entra roles");

    /// <summary>PIM for Groups.</summary>
    public static readonly TextEntry BuilderAreaGroups = new("builder.area.groups", "PIM for Groups");

    /// <summary>Azure roles.</summary>
    public static readonly TextEntry BuilderAreaAzure = new("builder.area.azure", "Azure");

    /// <summary>The role label.</summary>
    public static readonly TextEntry BuilderRole = new("builder.role", "Role", kind: TextKind.Label);

    /// <summary>The role box's hint.</summary>
    public static readonly TextEntry BuilderRoleHint = new("builder.role.hint", "Security Reader");

    /// <summary>The scope label.</summary>
    public static readonly TextEntry BuilderScope = new("builder.scope", "Scope", kind: TextKind.Label);

    /// <summary>The scope box's hint.</summary>
    public static readonly TextEntry BuilderScopeHint = new("builder.scope.hint", "Optional: a subscription or resource group, for one role held in more than one");

    /// <summary>The reason label.</summary>
    public static readonly TextEntry BuilderReason = new("builder.reason", "Reason", kind: TextKind.Label);

    /// <summary>The reason a new PIM step starts with.</summary>
    public static readonly TextEntry BuilderDefaultReason = new("builder.default.reason", "Daily checks");

    /// <summary>The duration label.</summary>
    public static readonly TextEntry BuilderDuration = new("builder.duration", "For", kind: TextKind.Label);

    /// <summary>The longest a role allows.</summary>
    public static readonly TextEntry BuilderDurationLongest = new("builder.duration.longest", "Longest allowed");

    /// <summary>A number of hours.</summary>
    public static readonly TextEntry BuilderDurationHours = new("builder.duration.hours", "{count} hour", "{count} hours");

    /// <summary>A PIM step's summary.</summary>
    public static readonly TextEntry BuilderPimSummary = new("builder.pim.summary", "Activates {role} in {area}");

    /// <summary>A PIM step with no role yet.</summary>
    public static readonly TextEntry BuilderPimNoRole = new("builder.pim.no.role", "Choose the role to activate");

    /// <summary>The query label.</summary>
    public static readonly TextEntry BuilderQuery = new("builder.query", "Query", kind: TextKind.Label);

    /// <summary>A hunt with no query yet.</summary>
    public static readonly TextEntry BuilderHuntNoQuery = new("builder.hunt.no.query", "Write the query");

    /// <summary>The window label.</summary>
    public static readonly TextEntry BuilderWindow = new("builder.window", "Over", kind: TextKind.Label);

    /// <summary>The expect label.</summary>
    public static readonly TextEntry BuilderExpect = new("builder.expect", "Expect", kind: TextKind.Label);

    /// <summary>Expecting anything.</summary>
    public static readonly TextEntry BuilderExpectAnything = new("builder.expect.anything", "Anything");

    /// <summary>Expecting none.</summary>
    public static readonly TextEntry BuilderExpectNone = new("builder.expect.none", "None");

    /// <summary>Expecting some.</summary>
    public static readonly TextEntry BuilderExpectSome = new("builder.expect.some", "Some");

    /// <summary>The summary's part for expecting none.</summary>
    public static readonly TextEntry BuilderExpectsNone = new("builder.expects.none", "expects none");

    /// <summary>The summary's part for expecting some.</summary>
    public static readonly TextEntry BuilderExpectsSome = new("builder.expects.some", "expects some");

    /// <summary>The summary's part for a window.</summary>
    public static readonly TextEntry BuilderOver = new("builder.over", "over {window}");

    /// <summary>The severity label.</summary>
    public static readonly TextEntry BuilderSeverity = new("builder.severity", "At least", kind: TextKind.Label);

    /// <summary>Any severity.</summary>
    public static readonly TextEntry BuilderSeverityAny = new("builder.severity.any", "Any");

    /// <summary>The status label.</summary>
    public static readonly TextEntry BuilderStatus = new("builder.status", "Which", kind: TextKind.Label);

    /// <summary>Open incidents.</summary>
    public static readonly TextEntry BuilderStatusOpen = new("builder.status.open", "Open");

    /// <summary>All incidents.</summary>
    public static readonly TextEntry BuilderStatusAny = new("builder.status.any", "All");

    /// <summary>An alerts step's summary.</summary>
    public static readonly TextEntry BuilderAlertsSummary = new("builder.alerts.summary", "{which} alerts, {severity}");

    /// <summary>The choice of alerts not resolved.</summary>
    public static readonly TextEntry BuilderStatusUnresolved = new("builder.status.unresolved", "Not resolved");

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

    /// <summary>The issue label.</summary>
    public static readonly TextEntry BuilderIssue = new("builder.issue", "Issue", kind: TextKind.Label);

    /// <summary>The issue box's hint.</summary>
    public static readonly TextEntry BuilderIssueHint = new("builder.issue.hint", "OPS-123");

    /// <summary>A Jira record's summary.</summary>
    public static readonly TextEntry BuilderJiraSummary = new("builder.jira.summary", "Comments on {issue}");

    /// <summary>A Jira record with no issue yet.</summary>
    public static readonly TextEntry BuilderJiraNoIssue = new("builder.jira.no.issue", "Give the issue to comment on");

    /// <summary>The label of the project an issue is raised in.</summary>
    public static readonly TextEntry BuilderProject = new("builder.project", "Project", kind: TextKind.Label);

    /// <summary>An example of a project's key.</summary>
    public static readonly TextEntry BuilderProjectHint = new("builder.project.hint", "SOC");

    /// <summary>The label of the kind of issue raised.</summary>
    public static readonly TextEntry BuilderIssueType = new("builder.issue.type", "Type", kind: TextKind.Label);

    /// <summary>What the kind of issue raised may be.</summary>
    public static readonly TextEntry BuilderIssueTypeHint = new("builder.issue.type.hint", "Task, Bug or Incident, as your project names it");

    /// <summary>The label of the labels a raised issue gets.</summary>
    public static readonly TextEntry BuilderLabels = new("builder.labels", "Labels", kind: TextKind.Label);

    /// <summary>What the labels may be.</summary>
    public static readonly TextEntry BuilderLabelsHint = new("builder.labels.hint", "Optional: words with no spaces, apart by spaces");

    /// <summary>A step that raises an issue, in a line.</summary>
    public static readonly TextEntry BuilderJiraIssueSummary = new("builder.jira.issue.summary", "Raises a {type} in {project}");

    /// <summary>A step that raises an issue, with no project yet.</summary>
    public static readonly TextEntry BuilderJiraNoProject = new("builder.jira.no.project", "Give the project to raise it in");

    /// <summary>No name.</summary>
    public static readonly TextEntry BuilderProblemName = new("builder.problem.name", "Give the runbook a name.");

    /// <summary>No steps.</summary>
    public static readonly TextEntry BuilderProblemSteps = new("builder.problem.steps", "Add a step: drag one in from the right.");

    /// <summary>A PIM step with no role.</summary>
    public static readonly TextEntry BuilderProblemRole = new("builder.problem.role", "Step {number}: give the role to activate.");

    /// <summary>A PIM step with no reason.</summary>
    public static readonly TextEntry BuilderProblemReason = new("builder.problem.reason", "Step {number}: give a reason, which PIM asks for.");

    /// <summary>A hunt with no name.</summary>
    public static readonly TextEntry BuilderProblemHuntName = new("builder.problem.hunt.name", "Step {number}: give the hunt a name, to tell it apart.");

    /// <summary>A hunt with no query.</summary>
    public static readonly TextEntry BuilderProblemQuery = new("builder.problem.query", "Step {number}: write the hunt's query.");

    /// <summary>A hunt whose query has a mistake the checks found, which would stop it running.</summary>
    public static readonly TextEntry BuilderProblemQueryMistake = new("builder.problem.query.mistake", "Step {number}: the query has a mistake at {position}: {problem}");

    /// <summary>A hunt step's workspace that names none.</summary>
    public static readonly TextEntry BuilderProblemWorkspace = new("builder.problem.workspace", "Step {number}: the workspace is not a Workspace ID (a GUID), a resource id or a workspace's name. Leave it empty to hunt in Defender XDR.");

    /// <summary>The workspace field's label.</summary>
    public static readonly TextEntry BuilderWorkspace = new("builder.workspace", "Workspace", kind: TextKind.Label);

    /// <summary>The workspace field's hint.</summary>
    public static readonly TextEntry BuilderWorkspaceHint = new("builder.workspace.hint", "Empty for Defender XDR, or a Log Analytics or Sentinel workspace");

    /// <summary>Where a hunt runs, in its summary.</summary>
    public static readonly TextEntry BuilderInWorkspace = new("builder.in.workspace", "in {workspace}");

    /// <summary>A Jira record with no good issue key.</summary>
    public static readonly TextEntry BuilderProblemIssue = new("builder.problem.issue", "Step {number}: give an issue key, such as OPS-123.");

    /// <summary>A step that raises an issue has no project, or not a key.</summary>
    public static readonly TextEntry BuilderProblemProject = new("builder.problem.project", "Step {number}: give a project's key, such as SOC.");

    /// <summary>A step that raises an issue has no kind of issue.</summary>
    public static readonly TextEntry BuilderProblemIssueType = new("builder.problem.issue.type", "Step {number}: give the kind of issue to raise, such as Task.");

    /// <summary>A step that raises an issue has a label Jira would not take, or too many.</summary>
    public static readonly TextEntry BuilderProblemLabels = new("builder.problem.labels", "Step {number}: labels are up to 10 words, each with no spaces.");

    /// <summary>A problem: a hunt uses a column of a step that is no longer before it.</summary>
    public static readonly TextEntry BuilderProblemUse = new("builder.problem.use", "Step {number} uses a column of a step that is no longer before it: take it out, or move the step back.");

    /// <summary>A problem: a step runs only if a step that is no longer before it.</summary>
    public static readonly TextEntry BuilderProblemOnlyIf = new("builder.problem.only.if", "Step {number} runs only if a step that is no longer before it: choose another, or Always.");

    /// <summary>A Jira record with nothing to record.</summary>
    public static readonly TextEntry BuilderProblemRecord = new("builder.problem.record", "Step {number}: a Jira record needs a check before it to record, such as a hunt or Check incidents.");

    /// <summary>Something the settings file's own rules refuse.</summary>
    public static readonly TextEntry BuilderProblemRules = new("builder.problem.rules", "It would not be read back: {problem}");

    /// <summary>The person's file cannot be read.</summary>
    public static readonly TextEntry BuilderFileBroken = new("builder.file.broken", "Your runbooks file cannot be read, so nothing is saved over it: {problem} Fix it or move it, then come back to this page.");

    /// <summary>The save button.</summary>
    public static readonly TextEntry BuilderSave = new("builder.save", "Save");

    /// <summary>Saved.</summary>
    public static readonly TextEntry BuilderSaved = new("builder.saved", "Saved {name}. It is on the rail.");

    /// <summary>Not saved.</summary>
    public static readonly TextEntry BuilderNotSaved = new("builder.not.saved", "{name} could not be saved: the file could not be written. Try again.");

    /// <summary>Running, so not saved.</summary>
    public static readonly TextEntry BuilderRunning = new("builder.running", "{name} is running: save once it finishes.");

    /// <summary>All saved.</summary>
    public static readonly TextEntry BuilderUpToDate = new("builder.up.to.date", "Saved");

    /// <summary>Changes not saved.</summary>
    public static readonly TextEntry BuilderChanged = new("builder.changed", "Not saved");

    /// <summary>The delete button.</summary>
    public static readonly TextEntry BuilderDelete = new("builder.delete", "Delete");

    /// <summary>Asked before deleting.</summary>
    public static readonly TextEntry BuilderDeleteAsk = new("builder.delete.ask", "Delete {name}? Its past runs are kept.");

    /// <summary>Delete it.</summary>
    public static readonly TextEntry BuilderDeleteYes = new("builder.delete.yes", "Delete it");

    /// <summary>Keep it.</summary>
    public static readonly TextEntry BuilderDeleteNo = new("builder.delete.no", "Keep it");

    /// <summary>Deleted.</summary>
    public static readonly TextEntry BuilderDeleted = new("builder.deleted", "Deleted {name}.");

    /// <summary>Changes not saved, on leaving.</summary>
    public static readonly TextEntry BuilderUnsaved = new("builder.unsaved", "{name} has changes not saved.");

    /// <summary>Discard them.</summary>
    public static readonly TextEntry BuilderDiscard = new("builder.discard", "Discard them");

    /// <summary>Keep editing.</summary>
    public static readonly TextEntry BuilderKeepEditing = new("builder.keep.editing", "Keep editing");

    /// <summary>The code toggle.</summary>
    public static readonly TextEntry BuilderShowCode = new("builder.show.code", "Code");

    /// <summary>The code toggle's tip.</summary>
    public static readonly TextEntry BuilderShowCodeTip = new("builder.show.code.tip", "The JSON behind it, as it is saved. Type or paste here to change it: the steps follow once it reads as a runbook. Paste it into a team's settings file to share it, or Export it to a file.");

    /// <summary>The code panel's label.</summary>
    public static readonly TextEntry BuilderCodeLabel = new("builder.code.label", "The code behind it", kind: TextKind.Label);

    /// <summary>The copy code button.</summary>
    public static readonly TextEntry BuilderCopyCode = new("builder.copy.code", "Copy");

    /// <summary>Code copied.</summary>
    public static readonly TextEntry BuilderCodeCopied = new("builder.code.copied", "Copied the JSON of {name}.");

    /// <summary>Code not copied.</summary>
    public static readonly TextEntry BuilderCodeNotCopied = new("builder.code.not.copied", "The JSON could not be copied: another program is using the clipboard. Try again.");

    /// <summary>Where JSON typed into the code box came from, to name in a problem.</summary>
    public static readonly TextEntry BuilderCodeWhere = new("builder.code.where", "the code box");

    /// <summary>JSON that holds more or fewer runbooks than one.</summary>
    public static readonly TextEntry BuilderCodeOne = new("builder.code.one", "Write one runbook in the runbooks table: this has {count}.");

    /// <summary>The export button.</summary>
    public static readonly TextEntry BuilderExport = new("builder.export", "Export...");

    /// <summary>The export button's tip.</summary>
    public static readonly TextEntry BuilderExportTip = new("builder.export.tip", "Save this runbook to a JSON file, for someone else to import.");

    /// <summary>The import button.</summary>
    public static readonly TextEntry BuilderImport = new("builder.import", "Import...");

    /// <summary>The import button's tip.</summary>
    public static readonly TextEntry BuilderImportTip = new("builder.import.tip", "Open a runbook someone exported. It opens here, not saved, for you to look over first.");

    /// <summary>The import dialog's title.</summary>
    public static readonly TextEntry BuilderImportTitle = new("builder.import.title", "Import a runbook");

    /// <summary>The kind of file a runbook is exported as, for the dialogs' list of types.</summary>
    public static readonly TextEntry BuilderFileKind = new("builder.file.kind", "Runbook JSON");

    /// <summary>A runbook exported.</summary>
    public static readonly TextEntry BuilderExported = new("builder.exported", "Exported {name}.");

    /// <summary>A runbook not exported.</summary>
    public static readonly TextEntry BuilderNotExported = new("builder.not.exported", "{name} could not be written there. Choose another folder.");

    /// <summary>A runbook imported.</summary>
    public static readonly TextEntry BuilderImported = new("builder.imported", "Opened {name} from {file}. Look it over, then save it to keep it.");

    /// <summary>A file too large to be a runbook.</summary>
    public static readonly TextEntry BuilderImportTooLarge = new("builder.import.too.large", "{file} is larger than a runbook can be (1 MB), so it was not read.");

    /// <summary>A file that could not be read.</summary>
    public static readonly TextEntry BuilderImportUnreadable = new("builder.import.unreadable", "{file} could not be read: {problem}");

    /// <summary>A file that does not hold one runbook that reads well.</summary>
    public static readonly TextEntry BuilderImportBroken = new("builder.import.broken", "{file} is not a runbook to import: {problem}");

    /// <summary>Move a step up.</summary>
    public static readonly TextEntry BuilderUp = new("builder.up", "Move up");

    /// <summary>Move a step down.</summary>
    public static readonly TextEntry BuilderDown = new("builder.down", "Move down");

    /// <summary>Remove a step.</summary>
    public static readonly TextEntry BuilderRemove = new("builder.remove", "Remove");

    /// <summary>Why the app will not switch or read its settings again: a runbook being built has changes not saved.</summary>
    public static readonly TextEntry ProfilesBusyBuilder = new("profiles.busy.builder", "{name} has changes not saved on the My runbooks page: save them or discard them first.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteBuilderNew = new("palette.builder.new", "Build a runbook of your own");
}
