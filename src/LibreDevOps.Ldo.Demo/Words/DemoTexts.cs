using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Demo.Words;

/// <summary>The sentences of the made-up tenant's runbook.</summary>
public static class DemoTexts
{
    /// <summary>The runbook's name.</summary>
    public static readonly TextEntry DailyName = new("demo.daily.name", "Windows 11 daily checks");

    /// <summary>What the runbook is for.</summary>
    public static readonly TextEntry DailyPurpose = new("demo.daily.purpose", "Signs in, activates the role the checks need, reads the open high incidents and runs the three hunts side by side, and records what they found in Jira.");

    /// <summary>Step: the sign-in.</summary>
    public static readonly TextEntry SignInName = new("demo.signin.name", "Sign in to Azure");

    /// <summary>The made-up person's weekly runbook.</summary>
    public static readonly TextEntry HandoverName = new("demo.handover.name", "Friday handover");

    /// <summary>What the weekly runbook is for.</summary>
    public static readonly TextEntry HandoverPurpose = new("demo.handover.purpose", "Reads the week's incidents still open, the devices behind on fixes, any Sentinel table gone quiet and anything High failing in Defender for Cloud, so the weekend's on-call knows what is waiting.");

    /// <summary>The made-up person's runbook that asks for a device.</summary>
    public static readonly TextEntry DeviceLookName = new("demo.device.name", "Look into a device");

    /// <summary>What the runbook that asks for a device is for.</summary>
    public static readonly TextEntry DeviceLookPurpose = new("demo.device.purpose", "Asks for a device, then reads the fixes it is missing, what ran on it and what Defender saw on it, side by side, ready to copy into a case.");

    /// <summary>The device runbook's fixes hunt.</summary>
    public static readonly TextEntry DeviceFixesName = new("demo.device.fixes.name", "Fixes missing on it");

    /// <summary>What the device runbook's fixes hunt is for.</summary>
    public static readonly TextEntry DeviceFixesPurpose = new("demo.device.fixes.purpose", "Counts the known vulnerabilities on the device that a fix would close.");

    /// <summary>The device runbook's process hunt.</summary>
    public static readonly TextEntry DeviceProcessesName = new("demo.device.processes.name", "What ran on it");

    /// <summary>What the device runbook's process hunt is for.</summary>
    public static readonly TextEntry DeviceProcessesPurpose = new("demo.device.processes.purpose", "The processes started on the device in the last day, newest first, with what started them.");

    /// <summary>The device runbook's events hunt.</summary>
    public static readonly TextEntry DeviceEventsName = new("demo.device.events.name", "What Defender saw on it");

    /// <summary>What the device runbook's events hunt is for.</summary>
    public static readonly TextEntry DeviceEventsPurpose = new("demo.device.events.purpose", "The events Defender for Endpoint recorded on the device in the last day.");

    /// <summary>The device runbook's step that raises an issue.</summary>
    public static readonly TextEntry DeviceRaiseName = new("demo.device.raise.name", "Raise an issue for the device");

    /// <summary>What the device runbook's step that raises an issue is for.</summary>
    public static readonly TextEntry DeviceRaisePurpose = new("demo.device.raise.purpose", "When the device is missing fixes, raises a Task in SOC with what the hunts found, so it is followed up.");

    /// <summary>The weekly runbook's incidents step.</summary>
    public static readonly TextEntry WeekIncidentsName = new("demo.week.incidents.name", "The week's open incidents");

    /// <summary>What the weekly runbook's incidents step is for.</summary>
    public static readonly TextEntry WeekIncidentsPurpose = new("demo.week.incidents.purpose", "Every incident opened this week and not yet closed, whatever its severity.");

    /// <summary>The handover's ingestion check.</summary>
    public static readonly TextEntry IngestionName = new("demo.ingestion.name", "Sentinel tables gone quiet");

    /// <summary>What it is for.</summary>
    public static readonly TextEntry IngestionPurpose = new("demo.ingestion.purpose", "Every table the Sentinel workspace received this week should have had data in the last day: a quiet one is a connector to look at before the weekend.");

    /// <summary>The name of the handover's Defender for Cloud step.</summary>
    public static readonly TextEntry PostureName = new("demo.posture.name", "Defender for Cloud before the weekend");

    /// <summary>What the handover's Defender for Cloud step is for.</summary>
    public static readonly TextEntry PosturePurpose = new("demo.posture.purpose", "Nothing High should be failing in either subscription: anything that is goes in the handover.");

    /// <summary>What the sign-in step is for.</summary>
    public static readonly TextEntry SignInPurpose = new("demo.signin.purpose", "Checks that the Azure sign-in is still good before anything else starts, so that no later step stops to ask for a password.");

    /// <summary>Step: the role.</summary>
    public static readonly TextEntry PimName = new("demo.pim.name", "Activate Security Reader");

    /// <summary>What the role step is for.</summary>
    public static readonly TextEntry PimPurpose = new("demo.pim.purpose", "Activates the one role the hunts need, for as long as they take and no longer. A role that is already active is left alone.");

    /// <summary>Step: devices that are behind on fixes.</summary>
    public static readonly TextEntry UpdatesName = new("demo.updates.name", "Devices behind on fixes");

    /// <summary>What the fixes hunt is for.</summary>
    public static readonly TextEntry UpdatesPurpose = new("demo.updates.purpose", "Finds Windows 11 devices that are missing more than 25 security fixes.");

    /// <summary>Step: protection that is switched off.</summary>
    public static readonly TextEntry ProtectionName = new("demo.protection.name", "Protection switched off");

    /// <summary>What the protection hunt is for.</summary>
    public static readonly TextEntry ProtectionPurpose = new("demo.protection.purpose", "Finds Windows 11 devices where real-time protection is not on.");

    /// <summary>Step: new local administrators.</summary>
    public static readonly TextEntry AdminsName = new("demo.admins.name", "New local administrators");

    /// <summary>What the administrators hunt is for.</summary>
    public static readonly TextEntry AdminsPurpose = new("demo.admins.purpose", "Finds accounts added to a local Administrators group in the last day.");

    /// <summary>The incidents step's name.</summary>
    public static readonly TextEntry IncidentsName = new("demo.incidents.name", "Open high incidents");

    /// <summary>What the incidents step is for.</summary>
    public static readonly TextEntry IncidentsPurpose = new("demo.incidents.purpose", "The day's open high-severity incidents, from Defender and Sentinel: none should be left waiting.");

    /// <summary>Step: the record.</summary>
    public static readonly TextEntry JiraName = new("demo.jira.name", "Record in Jira");

    /// <summary>What the record step is for.</summary>
    public static readonly TextEntry JiraPurpose = new("demo.jira.purpose", "Adds what the four checks found to the checks issue as a comment, so the day's checks are on record in the same place and the same shape every day. A comment that says the same already is left alone.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry LogonsName = new("demo.logons.name", "Who signed in to the most devices");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry LogonsPurpose = new("demo.logons.purpose", "Accounts that signed in to many devices in a day, which a stolen password often does.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry AlertsName = new("demo.alerts.name", "Alerts in the last day");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry AlertsPurpose = new("demo.alerts.purpose", "Every alert raised since yesterday, newest first, to read before the hunts.");

    /// <summary>A made-up team hunt's name.</summary>
    public static readonly TextEntry ScriptHostsName = new("demo.script.hosts.name", "Processes started by script hosts");

    /// <summary>What it looks for.</summary>
    public static readonly TextEntry ScriptHostsPurpose = new("demo.script.hosts.purpose", "Everything PowerShell, cmd, wscript or mshta started in the last day: a wide net to sort and search.");
}
