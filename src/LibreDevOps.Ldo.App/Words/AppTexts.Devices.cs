using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The Devices page's name on the rail.</summary>
    public static readonly TextEntry DevicesName = new("devices.name", "Devices");

    /// <summary>The command line it stands for.</summary>
    public static readonly TextEntry DevicesPrompt = new("devices.prompt", "$ ldo xdr machines", kind: TextKind.Decoration);

    /// <summary>Its title.</summary>
    public static readonly TextEntry DevicesTitle = new("devices.title", "Device inventory");

    /// <summary>What it is for.</summary>
    public static readonly TextEntry DevicesIntro = new("devices.intro", "Search for devices by name, or list devices not seen recently. Select a device to see its Defender, Entra ID and Intune records.");

    /// <summary>The look-up label.</summary>
    public static readonly TextEntry DevicesLookUpLabel = new("devices.look.up.label", "Search", kind: TextKind.Label);

    /// <summary>The names box's hint.</summary>
    public static readonly TextEntry DevicesNamesHint = new("devices.names.hint", "lt-con-0142, web01.contoso.example");

    /// <summary>The look-up button.</summary>
    public static readonly TextEntry DevicesLookUp = new("devices.look.up", "Search");

    /// <summary>No names given.</summary>
    public static readonly TextEntry DevicesNamesMissing = new("devices.names.missing", "Enter at least one device name.");

    /// <summary>The stale label.</summary>
    public static readonly TextEntry DevicesStaleLabel = new("devices.stale.label", "Not seen in", kind: TextKind.Label);

    /// <summary>A "not seen for" chip.</summary>
    public static readonly TextEntry DevicesStaleDays = new("devices.stale.days", "{days} days");

    /// <summary>The button to list devices not seen lately.</summary>
    public static readonly TextEntry DevicesReadStale = new("devices.read.stale", "List devices");

    /// <summary>Before anything is read.</summary>
    public static readonly TextEntry DevicesNotRead = new("devices.not.read", "Search for a device, or list devices not seen recently.");

    /// <summary>While reading.</summary>
    public static readonly TextEntry DevicesLoading = new("devices.loading", "Loading...");

    /// <summary>What a look-up found.</summary>
    public static readonly TextEntry DevicesFound = new("devices.found", "{found} of {count} found in Defender.");

    /// <summary>Devices not seen lately.</summary>
    public static readonly TextEntry DevicesStaleCount = new("devices.stale.count", "{count} device not seen in {days} days.", "{count} devices not seen in {days} days.");

    /// <summary>None not seen lately.</summary>
    public static readonly TextEntry DevicesStaleNone = new("devices.stale.none", "All devices were seen in the last {days} days.");

    /// <summary>The rail's mark for names not found.</summary>
    public static readonly TextEntry DevicesMarkMissing = new("devices.mark.missing", "{count} device not found in Defender", "{count} devices not found in Defender");

    /// <summary>The rail's mark for devices not seen lately.</summary>
    public static readonly TextEntry DevicesMarkStale = new("devices.mark.stale", "{count} device not seen recently", "{count} devices not seen recently");

    /// <summary>Why the devices could not be read.</summary>
    public static readonly TextEntry DevicesWarning = new("devices.warning", "Couldn't load devices from Defender: {problem}");

    /// <summary>A name not found.</summary>
    public static readonly TextEntry DevicesNotFound = new("devices.not.found", "Not found");

    /// <summary>Found by another spelling.</summary>
    public static readonly TextEntry DevicesAskedAs = new("devices.asked.as", "Searched as {name}");

    /// <summary>A name with more than one record.</summary>
    public static readonly TextEntry DevicesRecords = new("devices.records", "{count} records");

    /// <summary>An older record under the same name.</summary>
    public static readonly TextEntry DevicesOther = new("devices.other", "{health}, last seen {seen}: {id}");

    /// <summary>The health column and fact.</summary>
    public static readonly TextEntry DevicesHealth = new("devices.health", "Sensor health", kind: TextKind.Label);

    /// <summary>The device column.</summary>
    public static readonly TextEntry DevicesDevice = new("devices.device", "Device", kind: TextKind.Label);

    /// <summary>The last seen column and fact.</summary>
    public static readonly TextEntry DevicesLastSeen = new("devices.last.seen", "Last seen", kind: TextKind.Label);

    /// <summary>The operating system column and fact.</summary>
    public static readonly TextEntry DevicesOs = new("devices.os", "Operating system", kind: TextKind.Label);

    /// <summary>The device group column and fact.</summary>
    public static readonly TextEntry DevicesGroup = new("devices.group", "Device group", kind: TextKind.Label);

    /// <summary>A sensor reporting.</summary>
    public static readonly TextEntry DevicesHealthActive = new("devices.health.active", "Active");

    /// <summary>A sensor gone quiet.</summary>
    public static readonly TextEntry DevicesHealthInactive = new("devices.health.inactive", "Inactive");

    /// <summary>The details' label for its record.</summary>
    public static readonly TextEntry DevicesDetailsRecord = new("devices.details.record", "Defender details", kind: TextKind.Label);

    /// <summary>The details' label for its older records.</summary>
    public static readonly TextEntry DevicesDetailsOthers = new("devices.details.others", "Older records (likely stale)", kind: TextKind.Label);

    /// <summary>The id fact.</summary>
    public static readonly TextEntry DevicesDetailsId = new("devices.details.id", "Defender ID");

    /// <summary>The first seen fact.</summary>
    public static readonly TextEntry DevicesDetailsFirstSeen = new("devices.details.first.seen", "First seen");

    /// <summary>The risk fact.</summary>
    public static readonly TextEntry DevicesDetailsRisk = new("devices.details.risk", "Risk level");

    /// <summary>The exposure fact.</summary>
    public static readonly TextEntry DevicesDetailsExposure = new("devices.details.exposure", "Exposure level");

    /// <summary>The value fact.</summary>
    public static readonly TextEntry DevicesDetailsValue = new("devices.details.value", "Asset value");

    /// <summary>The tags fact.</summary>
    public static readonly TextEntry DevicesDetailsTags = new("devices.details.tags", "Tags");

    /// <summary>The address fact.</summary>
    public static readonly TextEntry DevicesDetailsAddress = new("devices.details.address", "IP address");

    /// <summary>The external address fact.</summary>
    public static readonly TextEntry DevicesDetailsExternal = new("devices.details.external", "Public IP address");

    /// <summary>The Entra device id fact.</summary>
    public static readonly TextEntry DevicesDetailsEntra = new("devices.details.entra", "Entra device ID");

    /// <summary>The copy id button.</summary>
    public static readonly TextEntry DevicesCopyId = new("devices.copy.id", "Copy Defender ID");

    /// <summary>The id copied.</summary>
    public static readonly TextEntry DevicesIdCopied = new("devices.id.copied", "Defender ID of {name} copied.");

    /// <summary>The id not copied.</summary>
    public static readonly TextEntry DevicesIdNotCopied = new("devices.id.not.copied", "Couldn't copy: the clipboard is in use. Try again.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteDevicesStale = new("palette.devices.stale", "List devices not seen recently");

    /// <summary>The alerts label.</summary>
    public static readonly TextEntry DevicesAlerts = new("devices.alerts", "Alerts", kind: TextKind.Label);

    /// <summary>A device with no alerts.</summary>
    public static readonly TextEntry DevicesAlertsNone = new("devices.alerts.none", "No alerts.");

    /// <summary>A device whose alerts are all resolved.</summary>
    public static readonly TextEntry DevicesAlertsOnlyResolved = new("devices.alerts.only.resolved", "None open, 1 resolved.", "None open, {count} resolved.");

    /// <summary>A device with open alerts only.</summary>
    public static readonly TextEntry DevicesAlertsOpen = new("devices.alerts.open", "1 open.", "{count} open.");

    /// <summary>A device with open and resolved alerts.</summary>
    public static readonly TextEntry DevicesAlertsOpenAndResolved = new("devices.alerts.open.resolved", "{open} open, {resolved} resolved.");

    /// <summary>An alert's caption.</summary>
    public static readonly TextEntry DevicesAlertCaption = new("devices.alert.caption", "{ago} · {status}");

    /// <summary>An alert's caption, with its incident.</summary>
    public static readonly TextEntry DevicesAlertCaptionIncident = new("devices.alert.caption.incident", "{ago} · {status} · incident {incident}");

    /// <summary>The vulnerabilities label.</summary>
    public static readonly TextEntry DevicesVulnerabilities = new("devices.vulnerabilities", "Vulnerabilities", kind: TextKind.Label);

    /// <summary>A device with no vulnerabilities.</summary>
    public static readonly TextEntry DevicesVulnerabilitiesNone = new("devices.vulnerabilities.none", "None found.");

    /// <summary>More vulnerabilities than are listed.</summary>
    public static readonly TextEntry DevicesVulnerabilitiesMore = new("devices.vulnerabilities.more", "{count} more with lower severity.");

    /// <summary>An exploit known to work.</summary>
    public static readonly TextEntry DevicesExploitVerified = new("devices.exploit.verified", "exploit verified");

    /// <summary>A public exploit.</summary>
    public static readonly TextEntry DevicesExploitPublic = new("devices.exploit.public", "exploit available");

    /// <summary>Findings being read.</summary>
    public static readonly TextEntry DevicesFindingsReading = new("devices.findings.reading", "Loading alerts and vulnerabilities...");

    /// <summary>The notes label.</summary>
    public static readonly TextEntry DevicesNotes = new("devices.notes", "Summary", kind: TextKind.Label);

    /// <summary>Entra not read.</summary>
    public static readonly TextEntry DevicesNoteEntraUnread = new("devices.note.entra.unread", "Couldn't load Entra ID data. See below.");

    /// <summary>Intune not read.</summary>
    public static readonly TextEntry DevicesNoteIntuneUnread = new("devices.note.intune.unread", "Couldn't load Intune data. See below.");

    /// <summary>The Entra label.</summary>
    public static readonly TextEntry DevicesEntra = new("devices.entra", "Entra ID", kind: TextKind.Label);

    /// <summary>A device not in Entra.</summary>
    public static readonly TextEntry DevicesEntraNone = new("devices.entra.none", "No Entra ID device with this name.");

    /// <summary>An Entra object enabled.</summary>
    public static readonly TextEntry DevicesEntraEnabled = new("devices.entra.enabled", "enabled");

    /// <summary>An Entra object disabled.</summary>
    public static readonly TextEntry DevicesEntraDisabled = new("devices.entra.disabled", "disabled");

    /// <summary>An Entra object's caption.</summary>
    public static readonly TextEntry DevicesEntraCaption = new("devices.entra.caption", "{os} · last sign-in {ago}");

    /// <summary>The groups an Entra object is in.</summary>
    public static readonly TextEntry DevicesEntraGroups = new("devices.entra.groups", "Groups: {groups}");

    /// <summary>An Entra object in no groups.</summary>
    public static readonly TextEntry DevicesEntraNoGroups = new("devices.entra.no.groups", "No group memberships.");

    /// <summary>A dynamic group.</summary>
    public static readonly TextEntry DevicesEntraDynamic = new("devices.entra.dynamic", "{name} (dynamic)");

    /// <summary>Joined to Entra.</summary>
    public static readonly TextEntry DevicesTrustJoined = new("devices.trust.joined", "Entra joined");

    /// <summary>Joined to a domain and to Entra.</summary>
    public static readonly TextEntry DevicesTrustHybrid = new("devices.trust.hybrid", "Entra hybrid joined");

    /// <summary>Registered in Entra.</summary>
    public static readonly TextEntry DevicesTrustRegistered = new("devices.trust.registered", "Entra registered");

    /// <summary>The Intune label.</summary>
    public static readonly TextEntry DevicesIntune = new("devices.intune", "Intune", kind: TextKind.Label);

    /// <summary>A device not in Intune.</summary>
    public static readonly TextEntry DevicesIntuneNone = new("devices.intune.none", "Not enrolled.");

    /// <summary>An Intune record's caption.</summary>
    public static readonly TextEntry DevicesIntuneCaption = new("devices.intune.caption", "{agent} · last sync {ago} · {owner}");

    /// <summary>A serial number.</summary>
    public static readonly TextEntry DevicesIntuneSerial = new("devices.intune.serial", "serial {serial}");

    /// <summary>Compliant.</summary>
    public static readonly TextEntry DevicesCompliant = new("devices.compliant", "Compliant");

    /// <summary>Not compliant.</summary>
    public static readonly TextEntry DevicesNotCompliant = new("devices.not.compliant", "Not compliant");

    /// <summary>In a grace period.</summary>
    public static readonly TextEntry DevicesGracePeriod = new("devices.grace.period", "In grace period");

    /// <summary>The page's name.</summary>
    public static readonly TextEntry DeviceChecksName = new("device.checks.name", "Device checks");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteDeviceChecks = new("palette.device.checks", "Run device checks");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry DeviceChecksIntro = new("device.checks.intro", "Check devices against Entra ID, Defender, Intune and antivirus requirements, once or every few minutes until all pass. This page is read-only.");

    /// <summary>The names box's label.</summary>
    public static readonly TextEntry DeviceChecksNames = new("device.checks.names", "Devices");

    /// <summary>The expectations' label.</summary>
    public static readonly TextEntry DeviceChecksExpect = new("device.checks.expect", "Requirements");

    /// <summary>The tags box's label.</summary>
    public static readonly TextEntry DeviceChecksTags = new("device.checks.tags", "Device tags");

    /// <summary>The device groups box's label.</summary>
    public static readonly TextEntry DeviceChecksDeviceGroups = new("device.checks.device.groups", "Device groups");

    /// <summary>The groups box's label.</summary>
    public static readonly TextEntry DeviceChecksGroups = new("device.checks.groups", "Entra ID groups (object ID or name)");

    /// <summary>Under the lists.</summary>
    public static readonly TextEntry DeviceChecksListHint = new("device.checks.list.hint", "Separate with commas or new lines. Leave blank to skip.");

    /// <summary>The check button.</summary>
    public static readonly TextEntry DeviceChecksCheck = new("device.checks.check", "Check once");

    /// <summary>The watch button.</summary>
    public static readonly TextEntry DeviceChecksWatch = new("device.checks.watch", "Watch");

    /// <summary>The stop button.</summary>
    public static readonly TextEntry DeviceChecksStop = new("device.checks.stop", "Stop watching");

    /// <summary>The interval's label.</summary>
    public static readonly TextEntry DeviceChecksEvery = new("device.checks.every", "Every");

    /// <summary>An interval chip.</summary>
    public static readonly TextEntry DeviceChecksMinutes = new("device.checks.minutes", "{minutes} min");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry DeviceChecksCopy = new("device.checks.copy", "Copy as CSV");

    /// <summary>The device column.</summary>
    public static readonly TextEntry DeviceChecksDevice = new("device.checks.device", "Device");

    /// <summary>Before a check.</summary>
    public static readonly TextEntry DeviceChecksNotRun = new("device.checks.not.run", "Not checked yet.");

    /// <summary>How many are right.</summary>
    public static readonly TextEntry DeviceChecksCount = new("device.checks.count", "{met} of {count} passed all checks.");

    /// <summary>Under a column.</summary>
    public static readonly TextEntry DeviceChecksColumnCount = new("device.checks.column.count", "{met} of {count}");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry DeviceChecksMark = new("device.checks.mark", "{count} device failing checks", "{count} devices failing checks");

    /// <summary>Between a watch's passes.</summary>
    public static readonly TextEntry DeviceChecksWatchNext = new("device.checks.watch.next", "Pass {pass} complete. Next pass at {next} for devices that haven't passed.");

    /// <summary>A watch done.</summary>
    public static readonly TextEntry DeviceChecksWatchDone = new("device.checks.watch.done", "All devices passed after {count} pass.", "All devices passed after {count} passes.");

    /// <summary>A watch stopped.</summary>
    public static readonly TextEntry DeviceChecksWatchStopped = new("device.checks.watch.stopped", "Stopped watching.");

    /// <summary>The toast when a watch ends well.</summary>
    public static readonly TextEntry DeviceChecksAllMet = new("device.checks.all.met", "All devices passed.");

    /// <summary>A pass that failed in a watch.</summary>
    public static readonly TextEntry DeviceChecksPassFailed = new("device.checks.pass.failed", "Pass failed and will be retried: {problem}");

    /// <summary>The toast after copying.</summary>
    public static readonly TextEntry DeviceChecksCopied = new("device.checks.copied", "Copied {count} device as CSV.", "Copied {count} devices as CSV.");

    /// <summary>The Device checks page's prompt.</summary>
    public static readonly TextEntry DeviceChecksPrompt = new("device.checks.prompt", "$ ldo devices check", kind: TextKind.Decoration);

    /// <summary>The Device checks page's title.</summary>
    public static readonly TextEntry DeviceChecksTitle = new("device.checks.title", "Device checks");

    /// <summary>The signature version box's label.</summary>
    public static readonly TextEntry DeviceChecksSignature = new("device.checks.signature", "Minimum signature version");

    /// <summary>The signature version box's hint.</summary>
    public static readonly TextEntry DeviceChecksSignatureHint = new("device.checks.signature.hint", "1.419.0.0");

    /// <summary>The Device checks names box's hint.</summary>
    public static readonly TextEntry DeviceChecksNamesHint = new("device.checks.names.hint", "lt-con-0142, web01.contoso.example");
}
