using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: runbooks in the settings file.</summary>
public static partial class AppTexts
{
    /// <summary>A runbook's id the app does not take.</summary>
    public static readonly TextEntry SettingsRunbookBadId = new("settings.runbook.bad.id", "Runbook ID {name} isn't valid.");

    /// <summary>What a runbook's id looks like.</summary>
    public static readonly TextEntry SettingsRunbookBadIdHint = new("settings.runbook.bad.id.hint", "Use lower-case letters, digits and hyphens, starting with a letter or digit, such as windows-11-daily-checks.");

    /// <summary>A hunt's id is not one the app takes.</summary>
    public static readonly TextEntry SettingsHuntBadId = new("settings.hunt.bad.id", "Hunt ID {name} isn't valid.");

    /// <summary>Two steps with one id.</summary>
    public static readonly TextEntry SettingsStepTwice = new("settings.step.twice", "{key}: {id} is already used by an earlier step.");

    /// <summary>A step waiting for one that is not before it.</summary>
    public static readonly TextEntry SettingsStepAfter = new("settings.step.after", "{key}: {id} isn't an earlier step.");

    /// <summary>A Jira step's outcome with no Atlassian profile on this computer.</summary>
    public static readonly TextEntry StepNoSite = new("step.no.site", "No Atlassian profile on this device, so nothing was sent to Jira. Add one to the settings file (see the Jira page), or disable this step on this device.");

    /// <summary>The label of a Jira step's plan with no Atlassian profile.</summary>
    public static readonly TextEntry StepNoSiteLabel = new("step.no.site.label", "site", kind: TextKind.Label);

    /// <summary>The value of a Jira step's plan with no Atlassian profile.</summary>
    public static readonly TextEntry StepNoSiteValue = new("step.no.site.value", "not configured on this device");

    /// <summary>An alerts step's own name.</summary>
    public static readonly TextEntry StepAlertsName = new("step.alerts.name", "Alerts");

    /// <summary>An alerts step's own purpose.</summary>
    public static readonly TextEntry StepAlertsPurpose = new("step.alerts.purpose", "Lists Defender for Endpoint alerts. Read-only.");

    /// <summary>An alerts step's own purpose, when it reads every service's alerts.</summary>
    public static readonly TextEntry StepAlertsAllPurpose = new("step.alerts.all.purpose", "Lists alerts from every Defender XDR service. Read-only.");

    /// <summary>An approvals step's own name.</summary>
    public static readonly TextEntry StepApprovalsName = new("step.approvals.name", "Pending approvals");

    /// <summary>An approvals step's own purpose.</summary>
    public static readonly TextEntry StepApprovalsPurpose = new("step.approvals.purpose", "Lists PIM requests pending your approval, which you approve or deny on the Approvals page. Read-only.");

    /// <summary>An expiry step's own name.</summary>
    public static readonly TextEntry StepExpiryName = new("step.expiry.name", "Expiring credentials");

    /// <summary>An expiry step's own purpose.</summary>
    public static readonly TextEntry StepExpiryPurpose = new("step.expiry.purpose", "Finds app secrets, certificates and Key Vault items that have expired or expire soon. Read-only.");

    /// <summary>An incidents step's own name.</summary>
    public static readonly TextEntry StepIncidentsName = new("step.incidents.name", "Incident queue");

    /// <summary>An incidents step's own purpose.</summary>
    public static readonly TextEntry StepIncidentsPurpose = new("step.incidents.purpose", "Lists Defender XDR incidents, including Sentinel incidents. Read-only.");

    /// <summary>A devices step's name, when the settings file gives none.</summary>
    public static readonly TextEntry StepDevicesName = new("step.devices.name", "Stale devices");

    /// <summary>A devices step's purpose, when the settings file gives none.</summary>
    public static readonly TextEntry StepDevicesPurpose = new("step.devices.purpose", "Lists devices Defender for Endpoint hasn't seen recently. Read-only.");

    /// <summary>The name of a step that reads Defender for Cloud.</summary>
    public static readonly TextEntry StepDefenderForCloudName = new("step.defender.for.cloud.name", "Defender for Cloud");

    /// <summary>What a step that reads Defender for Cloud is for.</summary>
    public static readonly TextEntry StepDefenderForCloudPurpose = new("step.defender.for.cloud.purpose", "Reads each subscription's secure score and Defender plans, and lists failing recommendations. Read-only.");

    /// <summary>The name of a step that checks Defender XDR's cases, unless the runbook gives one.</summary>
    public static readonly TextEntry StepCasesName = new("step.cases.name", "Open cases");

    /// <summary>What a step that checks Defender XDR's cases is for.</summary>
    public static readonly TextEntry StepCasesPurpose = new("step.cases.purpose", "Lists open Defender XDR cases that are overdue or due within a day, unassigned, or all of them. Read-only.");

    /// <summary>The name of a step that pivots on indicators, unless the runbook gives one.</summary>
    public static readonly TextEntry StepPivotName = new("step.pivot.name", "Indicator search");

    /// <summary>What a step that pivots on indicators is for.</summary>
    public static readonly TextEntry StepPivotPurpose = new("step.pivot.purpose", "Searches every Defender XDR table for IP addresses, file hashes or users from inputs and earlier steps. Read-only.");

    /// <summary>The name of a step that checks named devices, unless the runbook gives one.</summary>
    public static readonly TextEntry StepDeviceChecksName = new("step.device.checks.name", "Device checks");

    /// <summary>What a step that checks named devices is for.</summary>
    public static readonly TextEntry StepDeviceChecksPurpose = new("step.device.checks.purpose", "Checks devices against Entra ID, Defender, Intune and antivirus requirements. Read-only.");

    /// <summary>The name of a step that reads one incident.</summary>
    public static readonly TextEntry StepIncidentReadName = new("step.incident.read.name", "Incident details");

    /// <summary>What a step that reads one incident is for.</summary>
    public static readonly TextEntry StepIncidentReadPurpose = new("step.incident.read.purpose", "Reads the incident entered at Run and lists its alerts, with their devices and users. Read-only.");

    /// <summary>The name of a step that lists the detection rules that are off.</summary>
    public static readonly TextEntry StepDetectionsName = new("step.detections.name", "Disabled detection rules");

    /// <summary>What a step that lists the detection rules that are off is for.</summary>
    public static readonly TextEntry StepDetectionsPurpose = new("step.detections.purpose", "Lists custom detection rules that are auto-disabled or disabled. Read-only.");

    /// <summary>The name of a step that lists the Conditional Access policies changed lately.</summary>
    public static readonly TextEntry StepConditionalAccessName = new("step.conditional.access.name", "Conditional Access changes");

    /// <summary>What a step that lists the Conditional Access policies changed lately is for.</summary>
    public static readonly TextEntry StepConditionalAccessPurpose = new("step.conditional.access.purpose", "Lists Conditional Access policies created or modified recently. Read-only.");

    /// <summary>The ingestion step's name, unless the runbook gives one.</summary>
    public static readonly TextEntry StepIngestionName = new("step.ingestion.name", "Stale tables");

    /// <summary>What it does.</summary>
    public static readonly TextEntry StepIngestionPurpose = new("step.ingestion.purpose", "Uses the workspace's Usage table to find Log Analytics tables with no recent ingestion. Read-only.");

    /// <summary>A manual check's name, when it has none of its own.</summary>
    public static readonly TextEntry StepManualName = new("step.manual.name", "Manual check");

    /// <summary>A manual check's purpose, when it has none of its own.</summary>
    public static readonly TextEntry StepManualPurpose = new("step.manual.purpose", "Shows the instructions and waits for your answer. Read-only.");

    /// <summary>A sign-in step's own name.</summary>
    public static readonly TextEntry StepSignInName = new("runbook.step.sign.in.name", "Sign in to Azure");

    /// <summary>A sign-in step's own purpose.</summary>
    public static readonly TextEntry StepSignInPurpose = new("runbook.step.sign.in.purpose", "Signs in with your account; later steps run as you.");

    /// <summary>A PIM step's own name.</summary>
    public static readonly TextEntry StepPimName = new("runbook.step.pim.name", "Activate {role}");

    /// <summary>A PIM step's own purpose.</summary>
    public static readonly TextEntry StepPimPurpose = new("runbook.step.pim.purpose", "Activates the role later steps need, if it isn't already active.");

    /// <summary>A hunt step's own purpose.</summary>
    public static readonly TextEntry StepHuntPurpose = new("runbook.step.hunt.purpose", "Runs an advanced hunting query in Defender XDR. Read-only.");

    /// <summary>A Jira step's own name.</summary>
    public static readonly TextEntry StepJiraName = new("runbook.step.jira.name", "Add Jira comment");

    /// <summary>A Jira step's own purpose.</summary>
    public static readonly TextEntry StepJiraPurpose = new("runbook.step.jira.purpose", "Adds the results of earlier steps to {issue} as a comment.");

    /// <summary>A Jira step's own purpose, when the results are left out of its comment.</summary>
    public static readonly TextEntry StepJiraPurposeOnly = new("runbook.step.jira.purpose.only", "Adds a comment to {issue}.");

    /// <summary>The name of a step that raises a Jira issue.</summary>
    public static readonly TextEntry StepJiraIssueName = new("runbook.step.jira.issue.name", "Create Jira issue");

    /// <summary>What a step that raises a Jira issue is for.</summary>
    public static readonly TextEntry StepJiraIssuePurpose = new("runbook.step.jira.issue.purpose", "Creates an issue in {project} ({type}) with the results of earlier steps, at most once a day.");

    /// <summary>What a step that raises a Jira issue only while none is open is for.</summary>
    public static readonly TextEntry StepJiraIssuePurposeOpen = new("runbook.step.jira.issue.purpose.open", "Creates an issue in {project} ({type}) with the results of earlier steps, unless one is still open.");

    /// <summary>What a step that raises a Jira issue without the results is for.</summary>
    public static readonly TextEntry StepJiraIssuePurposeOnly = new("runbook.step.jira.issue.purpose.only", "Creates an issue in {project} ({type}), at most once a day.");

    /// <summary>What a step that raises a Jira issue without the results, only while none is open, is for.</summary>
    public static readonly TextEntry StepJiraIssuePurposeOnlyOpen = new("runbook.step.jira.issue.purpose.only.open", "Creates an issue in {project} ({type}), unless one is still open.");

    /// <summary>The prompt line above the help page's title.</summary>
    public static readonly TextEntry RunsHelpPrompt = new("runs.help.prompt", "$ ldo run", kind: TextKind.Decoration);

    /// <summary>The help page's opening words.</summary>
    public static readonly TextEntry RunsHelpIntro = new("runs.help.intro", "A runbook is a set of steps run in order: sign in, activate a PIM role, run hunts and record the results in Jira. Each runbook in the settings file gets its own page.");

    /// <summary>Label: the settings file.</summary>
    public static readonly TextEntry RunsHelpFile = new("runs.help.file", "settings file", kind: TextKind.Label);

    /// <summary>Label: the example.</summary>
    public static readonly TextEntry RunsHelpExample = new("runs.help.example", "example runbook", kind: TextKind.Label);

    /// <summary>What a step can be.</summary>
    public static readonly TextEntry RunsHelpKinds = new("runs.help.kinds", "Step types: sign-in, pim, pim-read, hunt, incidents, alerts, devices, expiry, approvals, ingestion, defender-for-cloud, cases, pivot, device-checks, incident, detections, conditional-access, http, manual, jira, jira-issue and jira-check. A step runs after the steps listed in its after field, which must come earlier; steps with the same after run in parallel. A manual step shows its instructions and waits for your answer. A jira step adds the results of the steps it waits for as one comment a day, and a jira-issue step raises a new issue with them. pim, jira and jira-issue make changes; the other types are read-only.");

    /// <summary>A team runbook named as the app's own is.</summary>
    public static readonly TextEntry SettingsRunbookReserved = new("settings.runbook.reserved", "Runbook ID {name} is reserved for the built-in Setup check.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsRunbookReservedHint = new("settings.runbook.reserved.hint", "Use a different ID.");

    /// <summary>The read-only PIM step's name.</summary>
    public static readonly TextEntry StepPimReadName = new("runbook.step.pim.read.name", "PIM roles");

    /// <summary>The read-only PIM step's purpose.</summary>
    public static readonly TextEntry StepPimReadPurpose = new("runbook.step.pim.read.purpose", "Lists your eligible and active roles in Azure, Entra ID and PIM for Groups, and fails if an area can't be read. Read-only.");

    /// <summary>The Jira check's name.</summary>
    public static readonly TextEntry StepJiraCheckName = new("runbook.step.jira.check.name", "Jira API token");

    /// <summary>The Jira check's purpose.</summary>
    public static readonly TextEntry StepJiraCheckPurpose = new("runbook.step.jira.check.purpose", "Checks that the saved Jira API token is valid. Read-only.");

    /// <summary>The app's own runbook's name.</summary>
    public static readonly TextEntry SetupName = new("runbook.setup.name", "Setup check");

    /// <summary>The app's own runbook's purpose.</summary>
    public static readonly TextEntry SetupPurpose = new("runbook.setup.purpose", "Checks network access, sign-in, PIM in each area, advanced hunting and the Jira API token. Run it first, and when a check or sign-in starts failing. Read-only.");

    /// <summary>The setup check's network step.</summary>
    public static readonly TextEntry SetupNetworkName = new("runbook.setup.network.name", "Connectivity");

    /// <summary>What the network step is for.</summary>
    public static readonly TextEntry SetupNetworkPurpose = new("runbook.setup.network.purpose", "Sends an unauthenticated request to each Microsoft service through the configured proxy and certificates, and suggests a fix for any that can't be reached. Read-only.");

    /// <summary>The sign-in check's purpose, in the app's own runbook.</summary>
    public static readonly TextEntry SetupSignInPurpose = new("runbook.setup.sign.in.purpose", "Checks the current sign-in without prompting; later steps run as you. Read-only.");

    /// <summary>The hunting check's name.</summary>
    public static readonly TextEntry SetupHuntName = new("runbook.setup.hunt.name", "Advanced hunting");

    /// <summary>The hunting check's purpose.</summary>
    public static readonly TextEntry SetupHuntPurpose = new("runbook.setup.hunt.purpose", "Runs a minimal query on a table every Defender XDR tenant has, to confirm you can run advanced hunting queries. Read-only.");
}
