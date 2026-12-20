using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

public static partial class CloudTexts
{
    /// <summary>A cloud without Defender for Endpoint's API.</summary>
    public static readonly TextEntry DefenderNoCloud = new("defender.no.cloud", "The Defender for Endpoint API isn't available in the {cloud} cloud.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DefenderNoCloudHint = new("defender.no.cloud.hint", "Use a profile in the public or US Government cloud.");

    /// <summary>Reading devices refused for want of a permission or a role.</summary>
    public static readonly TextEntry MachineHintScope = new("machine.hint.scope", "Reading devices requires Machine.Read.All for an app. For a user (including Azure CLI sign-in), it requires a Defender role such as Security Reader with access to the devices' device groups.");

    /// <summary>A name that is not a device name.</summary>
    public static readonly TextEntry MachineNameBad = new("machine.name.bad", "'{name}' isn't a valid device name.");

    /// <summary>What a device name looks like.</summary>
    public static readonly TextEntry MachineNameBadHint = new("machine.name.bad.hint", "Use the host name or FQDN, such as web01 or web01.corp.example.");

    /// <summary>Not a Defender machine id.</summary>
    public static readonly TextEntry MachineIdBad = new("machine.id.bad", "'{id}' isn't a valid Defender device ID. Device IDs are 40 hexadecimal characters.");

    /// <summary>No device with an id.</summary>
    public static readonly TextEntry MachineNotFound = new("machine.not.found", "No Defender device found with ID {id}.");

    /// <summary>Too many names at once.</summary>
    public static readonly TextEntry MachineTooMany = new("machine.too.many", "Too many device names: {count}. The maximum is {most}.");

    /// <summary>The label of a devices step's days.</summary>
    public static readonly TextEntry DevicesStepOlder = new("devices.step.older", "not seen for", kind: TextKind.Label);

    /// <summary>A devices step's days.</summary>
    public static readonly TextEntry DevicesStepDays = new("devices.step.days", "{days} days or more");

    /// <summary>A devices step that expects none.</summary>
    public static readonly TextEntry DevicesStepExpectNone = new("devices.step.expect.none", "none (warning if any found)");

    /// <summary>A devices step that expects some.</summary>
    public static readonly TextEntry DevicesStepExpectSome = new("devices.step.expect.some", "at least one (warning if none found)");

    /// <summary>A devices step that found none.</summary>
    public static readonly TextEntry DevicesStepNone = new("devices.step.none", "All devices were seen in the last {days} days.");

    /// <summary>A devices step that found one.</summary>
    public static readonly TextEntry DevicesStepFoundOne = new("devices.step.found.one", "1 device not seen for {days} days.");

    /// <summary>A devices step that found several.</summary>
    public static readonly TextEntry DevicesStepFoundMany = new("devices.step.found.many", "{count} devices not seen for {days} days.");

    /// <summary>A devices step that found one where it expected none.</summary>
    public static readonly TextEntry DevicesStepUnexpectedOne = new("devices.step.unexpected.one", "1 device not seen for {days} days, expected none.");

    /// <summary>A devices step that found several where it expected none.</summary>
    public static readonly TextEntry DevicesStepUnexpectedMany = new("devices.step.unexpected.many", "{count} devices not seen for {days} days, expected none.");

    /// <summary>A devices step that found none where it expected some.</summary>
    public static readonly TextEntry DevicesStepMissing = new("devices.step.missing", "All devices seen in the last {days} days, expected at least one not seen.");

    /// <summary>Reading a device's alerts refused for want of a permission.</summary>
    public static readonly TextEntry AlertHintScope = new("alert.hint.scope", "Reading a device's alerts requires Alert.Read.All or Alert.ReadWrite.All for an app. For a user (including Azure CLI sign-in), it requires a Defender role with View data, such as Security Reader, and access to the device's device group.");

    /// <summary>Reading a device's vulnerabilities refused for want of a permission.</summary>
    public static readonly TextEntry VulnerabilityHintScope = new("vulnerability.hint.scope", "Reading a device's vulnerabilities requires Vulnerability.Read.All for an app, or Vulnerability.Read for a user (including Azure CLI sign-in), with a Defender role that can view vulnerability management data and access to the device's device group.");

    /// <summary>A device with more vulnerabilities than Defender sends at once.</summary>
    public static readonly TextEntry VulnerabilityHintTooMany = new("vulnerability.hint.too.many", "This device has more vulnerabilities than the API returns in one response. Use Defender's software vulnerabilities export to get them all.");

    /// <summary>Reading devices in Entra refused for want of a permission.</summary>
    public static readonly TextEntry EntraDeviceHintScope = new("entra.device.hint.scope", "Reading Entra devices and their group memberships requires Device.Read.All and a directory role such as Directory Readers or Global Reader.");

    /// <summary>An Entra object that is not there.</summary>
    public static readonly TextEntry EntraDeviceNotFound = new("entra.device.not.found", "No Entra object found with ID {id}. It may have been deleted.");

    /// <summary>Reading Intune refused for want of a permission or a licence.</summary>
    public static readonly TextEntry IntuneHintScope = new("intune.hint.scope", "Reading Intune devices requires DeviceManagementManagedDevices.Read.All, which Azure CLI tokens don't include. Use a profile with browser sign-in and an app registration that has it. The tenant also needs an Intune licence.");

    /// <summary>Reading Intune refused for want of a permission or a licence, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry IntuneHintScopeApp = new("intune.hint.scope.app", "Reading Intune devices requires DeviceManagementManagedDevices.Read.All. Add it to the profile's app registration and grant admin consent. The account also needs an Intune role that can read devices, and the tenant an Intune licence.");

    /// <summary>Nothing looks wrong with a device.</summary>
    public static readonly TextEntry DeviceNoteFine = new("device.note.fine", "No issues found in Defender, Entra or Intune.");

    /// <summary>A device not in Entra.</summary>
    public static readonly TextEntry DeviceNoteNoEntra = new("device.note.no.entra", "Not found in Entra.");

    /// <summary>Several Entra objects with the name.</summary>
    public static readonly TextEntry DeviceNoteEntraMany = new("device.note.entra.many", "{count} Entra objects have this name. The older ones are likely stale registrations.");

    /// <summary>An Entra object disabled.</summary>
    public static readonly TextEntry DeviceNoteEntraDisabled = new("device.note.entra.disabled", "Entra object {id} is disabled.");

    /// <summary>A device not in Defender.</summary>
    public static readonly TextEntry DeviceNoteNoDefender = new("device.note.no.defender", "Not found in Defender.");

    /// <summary>Several Defender records.</summary>
    public static readonly TextEntry DeviceNoteDefenderMany = new("device.note.defender.many", "{count} Defender records. Showing the newest.");

    /// <summary>Not onboarded to Defender.</summary>
    public static readonly TextEntry DeviceNoteOnboarding = new("device.note.onboarding", "Defender onboarding status: {status}.");

    /// <summary>A sensor not active.</summary>
    public static readonly TextEntry DeviceNoteHealth = new("device.note.health", "Defender health status: {health}.");

    /// <summary>A device Defender has not seen for a while.</summary>
    public static readonly TextEntry DeviceNoteQuiet = new("device.note.quiet", "Last seen by Defender {days} days ago.");

    /// <summary>Defender holds no Entra link.</summary>
    public static readonly TextEntry DeviceNoteDefenderNoEntra = new("device.note.defender.no.entra", "Defender has no Entra device ID for this device. It isn't Entra joined or registered.");

    /// <summary>Defender linked to another Entra object.</summary>
    public static readonly TextEntry DeviceNoteDefenderLinked = new("device.note.defender.linked", "Defender links this device to Entra device {id}, which doesn't match any Entra object with this name.");

    /// <summary>A device not in Intune.</summary>
    public static readonly TextEntry DeviceNoteNoIntune = new("device.note.no.intune", "Not enrolled in Intune.");

    /// <summary>Several Intune records.</summary>
    public static readonly TextEntry DeviceNoteIntuneMany = new("device.note.intune.many", "{count} Intune records. Showing the most recently synced.");

    /// <summary>A device not compliant.</summary>
    public static readonly TextEntry DeviceNoteNotCompliant = new("device.note.not.compliant", "Intune compliance state: {state}.");

    /// <summary>Intune linked to another Entra object.</summary>
    public static readonly TextEntry DeviceNoteIntuneLinked = new("device.note.intune.linked", "Intune links this device to Entra device {id}, which doesn't match any Entra object with this name.");

    /// <summary>A group not found.</summary>
    public static readonly TextEntry EntraGroupNotFound = new("entra.group.not.found", "No Entra group matches {group}.");

    /// <summary>A group name more than one group has.</summary>
    public static readonly TextEntry EntraGroupAmbiguous = new("entra.group.ambiguous", "{count} Entra groups match {group}.");

    /// <summary>What to do about a shared group name.</summary>
    public static readonly TextEntry EntraGroupAmbiguousHint = new("entra.group.ambiguous.hint", "Use the group's object ID instead.");

    /// <summary>A group that cannot be one.</summary>
    public static readonly TextEntry EntraGroupBad = new("entra.group.bad", "'{group}' isn't a valid group name or object ID.");

    /// <summary>Reading groups refused.</summary>
    public static readonly TextEntry EntraGroupHintScope = new("entra.group.hint.scope", "Reading Entra groups and their members requires GroupMember.Read.All or Directory.Read.All, and a role that can read the directory.");

    /// <summary>The Entra check.</summary>
    public static readonly TextEntry DeviceCheckEntra = new("device.check.entra", "In Entra");

    /// <summary>The Defender check.</summary>
    public static readonly TextEntry DeviceCheckOnboarded = new("device.check.onboarded", "Onboarded");

    /// <summary>The health check.</summary>
    public static readonly TextEntry DeviceCheckActive = new("device.check.active", "Active");

    /// <summary>A tag check.</summary>
    public static readonly TextEntry DeviceCheckTag = new("device.check.tag", "Tag {tag}");

    /// <summary>A Defender device group check.</summary>
    public static readonly TextEntry DeviceCheckDeviceGroup = new("device.check.device.group", "Device group {group}");

    /// <summary>An Entra group check.</summary>
    public static readonly TextEntry DeviceCheckGroup = new("device.check.group", "Group {group}");

    /// <summary>The Intune check.</summary>
    public static readonly TextEntry DeviceCheckIntune = new("device.check.intune", "In Intune");

    /// <summary>The compliance check.</summary>
    public static readonly TextEntry DeviceCheckCompliant = new("device.check.compliant", "Compliant");

    /// <summary>No checks.</summary>
    public static readonly TextEntry DeviceCheckNothing = new("device.check.nothing", "No checks selected.");

    /// <summary>What to do with no checks.</summary>
    public static readonly TextEntry DeviceCheckNothingHint = new("device.check.nothing.hint", "Select at least one check: In Entra, Onboarded, Active, a tag, a device group, a group, In Intune, Compliant, Antivirus up to date or a signature version.");

    /// <summary>Not in Entra.</summary>
    public static readonly TextEntry DeviceCheckNoEntra = new("device.check.no.entra", "not in Entra");

    /// <summary>Disabled in Entra.</summary>
    public static readonly TextEntry DeviceCheckDisabled = new("device.check.disabled", "disabled in Entra");

    /// <summary>In Entra once.</summary>
    public static readonly TextEntry DeviceCheckPresent = new("device.check.present", "present");

    /// <summary>In Entra more than once.</summary>
    public static readonly TextEntry DeviceCheckShared = new("device.check.shared", "{count} objects with this name");

    /// <summary>Not in Defender.</summary>
    public static readonly TextEntry DeviceCheckNoDefender = new("device.check.no.defender", "not in Defender");

    /// <summary>Onboarded.</summary>
    public static readonly TextEntry DeviceCheckIsOnboarded = new("device.check.is.onboarded", "onboarded, {health}");

    /// <summary>Not onboarded.</summary>
    public static readonly TextEntry DeviceCheckNotOnboarded = new("device.check.not.onboarded", "not onboarded");

    /// <summary>Tagged.</summary>
    public static readonly TextEntry DeviceCheckTagged = new("device.check.tagged", "tagged");

    /// <summary>Not tagged.</summary>
    public static readonly TextEntry DeviceCheckUntagged = new("device.check.untagged", "not tagged");

    /// <summary>In the device group.</summary>
    public static readonly TextEntry DeviceCheckInDeviceGroup = new("device.check.in.device.group", "in the device group");

    /// <summary>In another device group.</summary>
    public static readonly TextEntry DeviceCheckInOther = new("device.check.in.other", "in {group}");

    /// <summary>A member.</summary>
    public static readonly TextEntry DeviceCheckMember = new("device.check.member", "member");

    /// <summary>Not a member.</summary>
    public static readonly TextEntry DeviceCheckNotMember = new("device.check.not.member", "not a member");

    /// <summary>Not in Intune.</summary>
    public static readonly TextEntry DeviceCheckNoIntune = new("device.check.no.intune", "not enrolled in Intune");

    /// <summary>Enrolled.</summary>
    public static readonly TextEntry DeviceCheckEnrolled = new("device.check.enrolled", "enrolled");

    /// <summary>Compliant.</summary>
    public static readonly TextEntry DeviceCheckIsCompliant = new("device.check.is.compliant", "compliant");

    /// <summary>A version that cannot be one.</summary>
    public static readonly TextEntry AntivirusVersionBad = new("antivirus.version.bad", "'{version}' isn't a valid version. Use up to four dot-separated numbers, such as 1.419.0.0.");

    /// <summary>Defender Antivirus in active mode.</summary>
    public static readonly TextEntry AntivirusModeActive = new("antivirus.mode.active", "active");

    /// <summary>Defender Antivirus in passive mode.</summary>
    public static readonly TextEntry AntivirusModePassive = new("antivirus.mode.passive", "passive");

    /// <summary>Defender Antivirus in EDR block mode.</summary>
    public static readonly TextEntry AntivirusModeEdrBlock = new("antivirus.mode.edr.block", "EDR block");

    /// <summary>The antivirus check.</summary>
    public static readonly TextEntry DeviceCheckAntivirus = new("device.check.antivirus", "Antivirus up to date");

    /// <summary>The signature version check.</summary>
    public static readonly TextEntry DeviceCheckSignature = new("device.check.signature", "Signature at least {version}");

    /// <summary>No antivirus report.</summary>
    public static readonly TextEntry DeviceCheckNoAntivirus = new("device.check.no.antivirus", "no data in Advanced Hunting");

    /// <summary>Signatures current.</summary>
    public static readonly TextEntry DeviceCheckAvUpToDate = new("device.check.av.up.to.date", "up to date, {signature}");

    /// <summary>Signatures not current.</summary>
    public static readonly TextEntry DeviceCheckAvOutOfDate = new("device.check.av.out.of.date", "out of date, {signature}");

    /// <summary>The check does not apply or has not run.</summary>
    public static readonly TextEntry DeviceCheckAvNotAssessed = new("device.check.av.not.assessed", "not assessed, {signature}");

    /// <summary>No signature version.</summary>
    public static readonly TextEntry DeviceCheckAvUnknown = new("device.check.av.unknown", "signature not reported");

    /// <summary>Reading the tenant's alerts refused.</summary>
    public static readonly TextEntry AlertsHintScope = new("alerts.hint.scope", "Reading alerts requires Alert.Read.All or Alert.ReadWrite.All for an app. For a user (including Azure CLI sign-in), it requires a Defender role with View data, such as Security Reader. Users only see alerts for devices in the device groups they have access to.");

    /// <summary>Reading alerts from every service through Graph refused, on an Azure CLI sign-in.</summary>
    public static readonly TextEntry AlertsAllHintScope = new("alerts.all.hint.scope", "Reading alerts from every service requires SecurityAlert.Read.All, which Azure CLI tokens don't include. Use a profile with browser sign-in and an app registration that has it. The account also needs a Defender XDR role such as Security Reader.");

    /// <summary>Reading alerts from every service through Graph refused, on a profile's own app registration.</summary>
    public static readonly TextEntry AlertsAllHintScopeApp = new("alerts.all.hint.scope.app", "Reading alerts from every service requires SecurityAlert.Read.All. Add it to the profile's app registration and grant admin consent. The account also needs a Defender XDR role such as Security Reader.");

    /// <summary>Reading the tenant's indicators refused.</summary>
    public static readonly TextEntry IndicatorsHintScope = new("indicators.hint.scope", "Listing indicators requires Ti.ReadWrite.All for an app (Ti.ReadWrite only returns the app's own indicators), or Ti.ReadWrite for a user. Defender has no read-only permission for indicators; this app only reads them.");

    /// <summary>A timeline asked of no kind of event.</summary>
    public static readonly TextEntry TimelineNoKinds = new("timeline.no.kinds", "No event types selected.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TimelineNoKindsHint = new("timeline.no.kinds.hint", "Select at least one: processes, network, files, registry, logons, image loads, other events or alerts.");

    /// <summary>A pivot given nothing.</summary>
    public static readonly TextEntry PivotNone = new("pivot.none", "No indicators entered.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PivotNoneHint = new("pivot.none.hint", "Paste IP addresses, hashes or user principal names, one per line or comma-separated.");

    /// <summary>A pivot given too many.</summary>
    public static readonly TextEntry PivotTooMany = new("pivot.too.many", "Too many indicators: {count}. The maximum per query is {most}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PivotTooManyHint = new("pivot.too.many.hint", "Split the list and search in batches.");

    /// <summary>Not an address.</summary>
    public static readonly TextEntry PivotNotIp = new("pivot.not.ip", "'{value}' isn't a valid IP address.");

    /// <summary>What an address looks like.</summary>
    public static readonly TextEntry PivotNotIpHint = new("pivot.not.ip.hint", "Enter a single address, such as 203.0.113.7 or 2001:db8::1. Ranges aren't supported.");

    /// <summary>Not a hash.</summary>
    public static readonly TextEntry PivotNotHash = new("pivot.not.hash", "'{value}' isn't a valid MD5, SHA-1 or SHA-256 hash.");

    /// <summary>What a hash looks like.</summary>
    public static readonly TextEntry PivotNotHashHint = new("pivot.not.hash.hint", "A hash is 32, 40 or 64 hexadecimal characters.");

    /// <summary>Not a user principal name.</summary>
    public static readonly TextEntry PivotNotUser = new("pivot.not.user", "'{value}' isn't a valid user principal name.");

    /// <summary>What one looks like.</summary>
    public static readonly TextEntry PivotNotUserHint = new("pivot.not.user.hint", "Use the sign-in name, such as alice@contoso.example. Before the @, only unaccented letters, digits and ' . _ - ! # ^ ~ + are allowed.");

    /// <summary>A result that cannot be read.</summary>
    public static readonly TextEntry AnalyzerUnreadable = new("analyzer.unreadable", "Couldn't read {source}: {reason}");

    /// <summary>XML that is not an analyzer result.</summary>
    public static readonly TextEntry AnalyzerNotResult = new("analyzer.not.result", "{source} isn't an MDE Client Analyzer result. Its root element is <{root}>.");

    /// <summary>What to give.</summary>
    public static readonly TextEntry AnalyzerNotResultHint = new("analyzer.not.result.hint", "Select the result zip, its extracted folder, MDEClientAnalyzer.xml or mde.xml.");

    /// <summary>A zip or folder holding no result.</summary>
    public static readonly TextEntry AnalyzerNoResult = new("analyzer.no.result", "{source} doesn't contain an MDE Client Analyzer result.");

    /// <summary>What it should hold.</summary>
    public static readonly TextEntry AnalyzerNoResultHint = new("analyzer.no.result.hint", "Expected SystemInfoLogs\\MDEClientAnalyzer.xml (Windows) or mde.xml (Linux, macOS).");

    /// <summary>A result too large.</summary>
    public static readonly TextEntry AnalyzerTooLarge = new("analyzer.too.large", "{source}: the result exceeds the {most} MB limit.");

    /// <summary>XML declaring a document type.</summary>
    public static readonly TextEntry AnalyzerDocumentType = new("analyzer.document.type", "{source}: XML with a DOCTYPE declaration isn't allowed.");

    /// <summary>Not XML.</summary>
    public static readonly TextEntry AnalyzerNotXml = new("analyzer.not.xml", "{source} isn't valid XML: {reason}");

    /// <summary>A refusal to list custom detection rules.</summary>
    public static readonly TextEntry DetectionsHintScope = new("detections.hint.scope", "Reading custom detection rules requires CustomDetection.Read.All. Azure CLI tokens include it only if an admin has consented to it for the Azure CLI app. Otherwise, use a profile with browser sign-in and an app registration that has it.");

    /// <summary>A refusal to list custom detection rules, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry DetectionsHintScopeApp = new("detections.hint.scope.app", "Reading custom detection rules requires CustomDetection.Read.All. Add it to the profile's app registration and grant admin consent. The account also needs a Defender XDR role that can see the rules.");
}
