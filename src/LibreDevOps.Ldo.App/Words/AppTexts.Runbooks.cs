using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: runbooks in the settings file.</summary>
public static partial class AppTexts
{
    /// <summary>A runbook's id the app does not take.</summary>
    public static readonly TextEntry SettingsRunbookBadId = new("settings.runbook.bad.id", "A runbook is named {name}, which the app does not take.");

    /// <summary>What a runbook's id looks like.</summary>
    public static readonly TextEntry SettingsRunbookBadIdHint = new("settings.runbook.bad.id.hint", "Use lower-case letters, digits and hyphens, starting with a letter or digit, such as windows-11-daily-checks.");

    /// <summary>A hunt's id is not one the app takes.</summary>
    public static readonly TextEntry SettingsHuntBadId = new("settings.hunt.bad.id", "A hunt is named {name}, which the app does not take.");

    /// <summary>Two steps with one id.</summary>
    public static readonly TextEntry SettingsStepTwice = new("settings.step.twice", "{key} is {id}, which an earlier step is already.");

    /// <summary>A step waiting for one that is not before it.</summary>
    public static readonly TextEntry SettingsStepAfter = new("settings.step.after", "{key} names {id}, which is not a step before it.");

    /// <summary>A Jira step's outcome with no Atlassian profile on this computer.</summary>
    public static readonly TextEntry StepNoSite = new("step.no.site", "There is no Atlassian profile on this computer, so nothing was sent to Jira. Add one to the settings file, as the Jira page shows, or turn this step off here.");

    /// <summary>The label of a Jira step's plan with no Atlassian profile.</summary>
    public static readonly TextEntry StepNoSiteLabel = new("step.no.site.label", "site", kind: TextKind.Label);

    /// <summary>The value of a Jira step's plan with no Atlassian profile.</summary>
    public static readonly TextEntry StepNoSiteValue = new("step.no.site.value", "none set up on this computer");

    /// <summary>An alerts step's own name.</summary>
    public static readonly TextEntry StepAlertsName = new("step.alerts.name", "Read the alerts");

    /// <summary>An alerts step's own purpose.</summary>
    public static readonly TextEntry StepAlertsPurpose = new("step.alerts.purpose", "Reads Defender for Endpoint's alerts, changing nothing.");

    /// <summary>An approvals step's own name.</summary>
    public static readonly TextEntry StepApprovalsName = new("step.approvals.name", "Approvals waiting on you");

    /// <summary>An approvals step's own purpose.</summary>
    public static readonly TextEntry StepApprovalsPurpose = new("step.approvals.purpose", "Lists the PIM requests waiting on you to approve them, changing nothing: you decide them on the Approvals page.");

    /// <summary>An expiry step's own name.</summary>
    public static readonly TextEntry StepExpiryName = new("step.expiry.name", "Find what ends soon");

    /// <summary>An expiry step's own purpose.</summary>
    public static readonly TextEntry StepExpiryPurpose = new("step.expiry.purpose", "Finds the app secrets and certificates, and the vault items, that have ended or end soon, changing nothing.");

    /// <summary>An incidents step's own name.</summary>
    public static readonly TextEntry StepIncidentsName = new("step.incidents.name", "Read the incident queue");

    /// <summary>An incidents step's own purpose.</summary>
    public static readonly TextEntry StepIncidentsPurpose = new("step.incidents.purpose", "Reads Defender XDR's incidents, Sentinel's included, changing nothing.");

    /// <summary>A devices step's name, when the settings file gives none.</summary>
    public static readonly TextEntry StepDevicesName = new("step.devices.name", "Devices not seen lately");

    /// <summary>A devices step's purpose, when the settings file gives none.</summary>
    public static readonly TextEntry StepDevicesPurpose = new("step.devices.purpose", "Lists the devices Defender for Endpoint has not seen for a while, changing nothing.");

    /// <summary>The name of a step that reads Defender for Cloud.</summary>
    public static readonly TextEntry StepDefenderForCloudName = new("step.defender.for.cloud.name", "Defender for Cloud");

    /// <summary>What a step that reads Defender for Cloud is for.</summary>
    public static readonly TextEntry StepDefenderForCloudPurpose = new("step.defender.for.cloud.purpose", "Reads each subscription's secure score and plans, and lists the recommendations its resources fail, changing nothing.");

    /// <summary>The ingestion step's name, unless the runbook gives one.</summary>
    public static readonly TextEntry StepIngestionName = new("step.ingestion.name", "Tables gone quiet");

    /// <summary>What it does.</summary>
    public static readonly TextEntry StepIngestionPurpose = new("step.ingestion.purpose", "Reads which tables the Log Analytics workspace is receiving, from its Usage table, and finds any gone quiet, changing nothing.");

    /// <summary>A sign-in step's own name.</summary>
    public static readonly TextEntry StepSignInName = new("runbook.step.sign.in.name", "Sign in to Azure");

    /// <summary>A sign-in step's own purpose.</summary>
    public static readonly TextEntry StepSignInPurpose = new("runbook.step.sign.in.purpose", "Signs in as you, so that every step after it acts as you.");

    /// <summary>A PIM step's own name.</summary>
    public static readonly TextEntry StepPimName = new("runbook.step.pim.name", "Activate {role}");

    /// <summary>A PIM step's own purpose.</summary>
    public static readonly TextEntry StepPimPurpose = new("runbook.step.pim.purpose", "Activates the role the steps after it need, unless it is active already.");

    /// <summary>A hunt step's own purpose.</summary>
    public static readonly TextEntry StepHuntPurpose = new("runbook.step.hunt.purpose", "Runs a hunting query in Defender XDR.");

    /// <summary>A Jira step's own name.</summary>
    public static readonly TextEntry StepJiraName = new("runbook.step.jira.name", "Record in Jira");

    /// <summary>A Jira step's own purpose.</summary>
    public static readonly TextEntry StepJiraPurpose = new("runbook.step.jira.purpose", "Adds what the steps before it found to {issue} as a comment, unless one says the same already.");

    /// <summary>The name of a step that raises a Jira issue.</summary>
    public static readonly TextEntry StepJiraIssueName = new("runbook.step.jira.issue.name", "Raise a Jira issue");

    /// <summary>What a step that raises a Jira issue is for.</summary>
    public static readonly TextEntry StepJiraIssuePurpose = new("runbook.step.jira.issue.purpose", "Raises a {type} in {project} with what the steps before it found, unless it raised one for this today already.");

    /// <summary>The prompt line above the help page's title.</summary>
    public static readonly TextEntry RunsHelpPrompt = new("runs.help.prompt", "$ ldo run", kind: TextKind.Decoration);

    /// <summary>The help page's opening words.</summary>
    public static readonly TextEntry RunsHelpIntro = new("runs.help.intro", "A runbook is a day's checks written down once: sign in, activate a role, run the hunts, and record what they found in Jira. Each runbook in the settings file has a page of its own here.");

    /// <summary>Label: the settings file.</summary>
    public static readonly TextEntry RunsHelpFile = new("runs.help.file", "settings file", kind: TextKind.Label);

    /// <summary>Label: the example.</summary>
    public static readonly TextEntry RunsHelpExample = new("runs.help.example", "a runbook, beside the profiles", kind: TextKind.Label);

    /// <summary>What a step can be.</summary>
    public static readonly TextEntry RunsHelpKinds = new("runs.help.kinds", "A step is sign-in, pim, pim-read, hunt, incidents, jira or jira-check. Each waits for the steps it names in after, which come before it; steps that wait for the same ones run side by side. A jira step records what the steps it waits for found, as one comment a day; pim-read and jira-check only read.");

    /// <summary>A team runbook named as the app's own is.</summary>
    public static readonly TextEntry SettingsRunbookReserved = new("settings.runbook.reserved", "A runbook is named {name}, which is the name of the app's own runbook that checks the setup.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsRunbookReservedHint = new("settings.runbook.reserved.hint", "Give yours another name.");

    /// <summary>The read-only PIM step's name.</summary>
    public static readonly TextEntry StepPimReadName = new("runbook.step.pim.read.name", "Read your PIM roles");

    /// <summary>The read-only PIM step's purpose.</summary>
    public static readonly TextEntry StepPimReadPurpose = new("runbook.step.pim.read.purpose", "Reads your roles in Azure, Entra and groups, changing nothing, and fails when an area cannot be read.");

    /// <summary>The Jira check's name.</summary>
    public static readonly TextEntry StepJiraCheckName = new("runbook.step.jira.check.name", "Check the Jira token");

    /// <summary>The Jira check's purpose.</summary>
    public static readonly TextEntry StepJiraCheckPurpose = new("runbook.step.jira.check.purpose", "Asks Jira who the kept token reads as, changing nothing.");

    /// <summary>The app's own runbook's name.</summary>
    public static readonly TextEntry SetupName = new("runbook.setup.name", "Setup check");

    /// <summary>The app's own runbook's purpose.</summary>
    public static readonly TextEntry SetupPurpose = new("runbook.setup.purpose", "Changes nothing. Checks the way out, the sign-in, PIM in each area, hunting and the Jira token. Run it first, and whenever something stops working.");

    /// <summary>The setup check's network step.</summary>
    public static readonly TextEntry SetupNetworkName = new("runbook.setup.network.name", "Try the way out");

    /// <summary>What the network step is for.</summary>
    public static readonly TextEntry SetupNetworkPurpose = new("runbook.setup.network.purpose", "Asks each Microsoft service for something it answers without a sign-in, through the proxy and certificates every call uses, and says what to try where one is not reached.");

    /// <summary>The sign-in check's purpose, in the app's own runbook.</summary>
    public static readonly TextEntry SetupSignInPurpose = new("runbook.setup.sign.in.purpose", "Looks at the sign-in without signing in: the steps after it read as you.");

    /// <summary>The hunting check's name.</summary>
    public static readonly TextEntry SetupHuntName = new("runbook.setup.hunt.name", "Ask hunting a question");

    /// <summary>The hunting check's purpose.</summary>
    public static readonly TextEntry SetupHuntPurpose = new("runbook.setup.hunt.purpose", "Runs the smallest query there is on a table every Defender XDR tenant has, to show the sign-in may hunt.");
}
