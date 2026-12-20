using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Demo.Words;

/// <summary>The sentences of the made-up tenant's runbook.</summary>
public static class DemoTexts
{
    /// <summary>The runbook's name.</summary>
    public static readonly TextEntry DailyName = new("demo.daily.name", "Windows 11 daily checks");

    /// <summary>What the runbook is for.</summary>
    public static readonly TextEntry DailyPurpose = new("demo.daily.purpose", "Signs in, activates the required role, reads open High incidents, runs three hunts in parallel and adds the results to the checks issue in Jira.");

    /// <summary>Step: the sign-in.</summary>
    public static readonly TextEntry SignInName = new("demo.signin.name", "Sign in to Azure");

    /// <summary>The made-up person's weekly runbook.</summary>
    public static readonly TextEntry HandoverName = new("demo.handover.name", "Friday handover");

    /// <summary>What the weekly runbook is for.</summary>
    public static readonly TextEntry HandoverPurpose = new("demo.handover.purpose", "Lists this week's open incidents, devices missing security updates, stale Sentinel tables and High recommendations in Defender for Cloud, and asks you to review the phishing mailbox, for the weekend on-call handover.");

    /// <summary>The made-up person's runbook that asks for a device.</summary>
    public static readonly TextEntry DeviceLookName = new("demo.device.name", "Device investigation");

    /// <summary>What the runbook that asks for a device is for.</summary>
    public static readonly TextEntry DeviceLookPurpose = new("demo.device.purpose", "Takes a device name as input and runs three hunts in parallel (missing security updates, process activity and Defender events), with results ready to copy into a case.");

    /// <summary>The device runbook's fixes hunt.</summary>
    public static readonly TextEntry DeviceFixesName = new("demo.device.fixes.name", "Missing security updates");

    /// <summary>What the device runbook's fixes hunt is for.</summary>
    public static readonly TextEntry DeviceFixesPurpose = new("demo.device.fixes.purpose", "Counts vulnerabilities on the device that have a security update available. Read-only.");

    /// <summary>The device runbook's process hunt.</summary>
    public static readonly TextEntry DeviceProcessesName = new("demo.device.processes.name", "Process activity");

    /// <summary>What the device runbook's process hunt is for.</summary>
    public static readonly TextEntry DeviceProcessesPurpose = new("demo.device.processes.purpose", "Lists processes started on the device in the last 24 hours, newest first, with their parent process. Read-only.");

    /// <summary>The device runbook's events hunt.</summary>
    public static readonly TextEntry DeviceEventsName = new("demo.device.events.name", "Defender events");

    /// <summary>What the device runbook's events hunt is for.</summary>
    public static readonly TextEntry DeviceEventsPurpose = new("demo.device.events.purpose", "Lists events Defender for Endpoint recorded on the device in the last 24 hours. Read-only.");

    /// <summary>The device runbook's step that raises an issue.</summary>
    public static readonly TextEntry DeviceRaiseName = new("demo.device.raise.name", "Create issue for device");

    /// <summary>What the device runbook's step that raises an issue is for.</summary>
    public static readonly TextEntry DeviceRaisePurpose = new("demo.device.raise.purpose", "If any of the hunts has results, creates a Task in the SOC project with the results for follow-up. A hunt that fails is listed with the reason.");

    /// <summary>The summary of the issue the device runbook raises: its place is the runbook's own placeholder.</summary>
    public static readonly TextEntry DeviceRaiseSummary = new("demo.device.raise.summary", "Review hunt results for {device}");

    /// <summary>The first line of its description.</summary>
    public static readonly TextEntry DeviceRaiseDescription = new("demo.device.raise.description", "The hunts found results for {device}.");

    /// <summary>The second line of its description.</summary>
    public static readonly TextEntry DeviceRaiseNext = new("demo.device.raise.next", "Review the results below, then update or isolate the device.");

    /// <summary>The weekly runbook's incidents step.</summary>
    public static readonly TextEntry WeekIncidentsName = new("demo.week.incidents.name", "Open incidents this week");

    /// <summary>What the weekly runbook's incidents step is for.</summary>
    public static readonly TextEntry WeekIncidentsPurpose = new("demo.week.incidents.purpose", "Lists incidents created in the last 7 days that are still open, at any severity. Read-only.");

    /// <summary>The handover's ingestion check.</summary>
    public static readonly TextEntry IngestionName = new("demo.ingestion.name", "Stale Sentinel tables");

    /// <summary>What it is for.</summary>
    public static readonly TextEntry IngestionPurpose = new("demo.ingestion.purpose", "Flags Sentinel tables that received data this week but none in the last 24 hours, which usually means a data connector has stopped. Read-only.");

    /// <summary>The name of the handover's Defender for Cloud step.</summary>
    public static readonly TextEntry PostureName = new("demo.posture.name", "Defender for Cloud posture");

    /// <summary>What the handover's Defender for Cloud step is for.</summary>
    public static readonly TextEntry PosturePurpose = new("demo.posture.purpose", "Lists unhealthy High severity recommendations in both subscriptions for the handover. Read-only.");

    /// <summary>The handover's manual check of the phishing mailbox.</summary>
    public static readonly TextEntry MailboxName = new("demo.mailbox.name", "Phishing mailbox");

    /// <summary>What the handover's manual check is for.</summary>
    public static readonly TextEntry MailboxPurpose = new("demo.mailbox.purpose", "Asks you to review this week's reports in the SOC phishing mailbox before the handover. Read-only.");

    /// <summary>What the handover's manual check asks of the person.</summary>
    public static readonly TextEntry MailboxInstructions = new("demo.mailbox.instructions", "Open the SOC phishing mailbox and review the reports received this week.\nMove confirmed phishing to the Confirmed folder, and note any report that needs follow-up.");

    /// <summary>What the sign-in step is for.</summary>
    public static readonly TextEntry SignInPurpose = new("demo.signin.purpose", "Checks the Azure sign-in is valid before other steps run, so no later step prompts for credentials. Read-only.");

    /// <summary>Step: the role.</summary>
    public static readonly TextEntry PimName = new("demo.pim.name", "Activate Security Reader");

    /// <summary>What the role step is for.</summary>
    public static readonly TextEntry PimPurpose = new("demo.pim.purpose", "Activates the role the hunts need for 1 hour, unless it's already active.");

    /// <summary>Step: devices that are behind on fixes.</summary>
    public static readonly TextEntry UpdatesName = new("demo.updates.name", "Devices missing security updates");

    /// <summary>What the fixes hunt is for.</summary>
    public static readonly TextEntry UpdatesPurpose = new("demo.updates.purpose", "Finds Windows 11 devices missing more than 25 security updates. Read-only.");

    /// <summary>Step: protection that is switched off.</summary>
    public static readonly TextEntry ProtectionName = new("demo.protection.name", "Real-time protection off");

    /// <summary>What the protection hunt is for.</summary>
    public static readonly TextEntry ProtectionPurpose = new("demo.protection.purpose", "Finds Windows 11 devices with real-time protection turned off. Read-only.");

    /// <summary>Step: new local administrators.</summary>
    public static readonly TextEntry AdminsName = new("demo.admins.name", "New local administrators");

    /// <summary>What the administrators hunt is for.</summary>
    public static readonly TextEntry AdminsPurpose = new("demo.admins.purpose", "Finds accounts added to a local Administrators group in the last 24 hours. Read-only.");

    /// <summary>The incidents step's name.</summary>
    public static readonly TextEntry IncidentsName = new("demo.incidents.name", "Open High incidents");

    /// <summary>What the incidents step is for.</summary>
    public static readonly TextEntry IncidentsPurpose = new("demo.incidents.purpose", "Lists open High severity incidents from Defender XDR and Sentinel in the last 24 hours. Read-only.");

    /// <summary>Step: the record.</summary>
    public static readonly TextEntry JiraName = new("demo.jira.name", "Add Jira comment");

    /// <summary>What the record step is for.</summary>
    public static readonly TextEntry JiraPurpose = new("demo.jira.purpose", "Adds the results of the four checks as a comment on the checks issue.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry LogonsName = new("demo.logons.name", "Accounts signing in to many devices");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry LogonsPurpose = new("demo.logons.purpose", "Finds accounts that signed in to many devices in a day, a common sign of credential theft. Read-only.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry AlertsName = new("demo.alerts.name", "Alerts in the last 24 hours");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry AlertsPurpose = new("demo.alerts.purpose", "Lists alerts from the last 24 hours, newest first. Read-only.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry ScriptHostsName = new("demo.script.hosts.name", "Processes started by script hosts");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry ScriptHostsPurpose = new("demo.script.hosts.purpose", "Lists processes started by PowerShell, cmd, wscript or mshta in the last 24 hours, for triage. Read-only.");
}
