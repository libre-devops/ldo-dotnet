using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The runbook a morning's checks start from.</summary>
    public static readonly TextEntry StartMorningName = new("start.morning.name", "Morning check");

    /// <summary>What the morning check does.</summary>
    public static readonly TextEntry StartMorningPurpose = new("start.morning.purpose", "Signs in, activates a PIM role, reads open High incidents, runs three hunts and adds the results to a Jira issue.");

    /// <summary>The runbook a look at one device starts from.</summary>
    public static readonly TextEntry StartDeviceName = new("start.device.name", "Device investigation");

    /// <summary>What the device investigation does.</summary>
    public static readonly TextEntry StartDevicePurpose = new("start.device.purpose", "Asks for a device at Run, runs three hunts on it and creates a Jira issue if it's missing security updates.");

    /// <summary>The runbook a week's checks start from.</summary>
    public static readonly TextEntry StartWeeklyName = new("start.weekly.name", "Weekly check");

    /// <summary>What the weekly check does.</summary>
    public static readonly TextEntry StartWeeklyPurpose = new("start.weekly.purpose", "Lists expiring credentials, stale devices, stale tables and PIM requests pending your approval, then adds the results to a Jira issue.");

    /// <summary>The runbook a handover starts from.</summary>
    public static readonly TextEntry StartHandoverName = new("start.handover.name", "Shift handover");

    /// <summary>What the handover does.</summary>
    public static readonly TextEntry StartHandoverPurpose = new("start.handover.purpose", "Lists open incidents from the last 7 days, devices missing security updates, stale tables and High recommendations in Defender for Cloud, and asks you to review the shift log.");

    /// <summary>The handover's manual check of the shift log.</summary>
    public static readonly TextEntry StartShiftLogName = new("start.shift.log.name", "Shift log");

    /// <summary>What that check is for.</summary>
    public static readonly TextEntry StartShiftLogPurpose = new("start.shift.log.purpose", "Asks you to review the shift log and open cases before you hand over. Read-only.");

    /// <summary>What that check asks of the person, as a team might write it.</summary>
    public static readonly TextEntry StartShiftLogInstructions = new("start.shift.log.instructions", "Read the shift log and the open cases.\nNote anything the next shift needs to follow up.");

    /// <summary>A starting runbook's hunt for devices behind on their updates, when the library has no hunt to fill it.</summary>
    public static readonly TextEntry StartUpdatesName = new("start.updates.name", "Devices missing security updates");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartUpdatesPurpose = new("start.updates.purpose", "Finds devices missing security updates. Read-only.");

    /// <summary>A starting runbook's hunt for devices without real-time protection.</summary>
    public static readonly TextEntry StartProtectionName = new("start.protection.name", "Real-time protection off");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartProtectionPurpose = new("start.protection.purpose", "Finds devices with real-time protection turned off. Read-only.");

    /// <summary>A starting runbook's hunt for accounts made local administrators.</summary>
    public static readonly TextEntry StartAdminsName = new("start.admins.name", "New local administrators");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartAdminsPurpose = new("start.admins.purpose", "Finds accounts added to a local Administrators group. Read-only.");

    /// <summary>The device investigation's hunt for the device's missing updates.</summary>
    public static readonly TextEntry StartFixesName = new("start.fixes.name", "Missing security updates");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartFixesPurpose = new("start.fixes.purpose", "Counts vulnerabilities on the device that have a security update available. Read-only.");

    /// <summary>The device investigation's hunt for what ran on the device.</summary>
    public static readonly TextEntry StartProcessesName = new("start.processes.name", "Process activity");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartProcessesPurpose = new("start.processes.purpose", "Lists processes started on the device, newest first. Read-only.");

    /// <summary>The device investigation's hunt for what Defender recorded on the device.</summary>
    public static readonly TextEntry StartEventsName = new("start.events.name", "Defender events");

    /// <summary>What that hunt is for.</summary>
    public static readonly TextEntry StartEventsPurpose = new("start.events.purpose", "Lists events Defender for Endpoint recorded on the device. Read-only.");

    /// <summary>What the device investigation's Jira step does.</summary>
    public static readonly TextEntry StartRaisePurpose = new("start.raise.purpose", "Creates an issue with the hunt results if the device is missing security updates.");
}
