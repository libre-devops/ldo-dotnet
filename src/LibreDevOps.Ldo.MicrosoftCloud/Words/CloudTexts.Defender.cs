using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

public static partial class CloudTexts
{
    /// <summary>A cloud without Defender for Endpoint's API.</summary>
    public static readonly TextEntry DefenderNoCloud = new("defender.no.cloud", "Defender for Endpoint has no API in the {cloud} cloud.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DefenderNoCloudHint = new("defender.no.cloud.hint", "Use a profile in the public or US Government cloud.");

    /// <summary>Reading devices refused for want of a permission or a role.</summary>
    public static readonly TextEntry MachineHintScope = new("machine.hint.scope", "Reading devices needs Machine.Read.All for an app, or, for a person (the Azure CLI's sign-in included), a Defender role that can see them, such as Security Reader, and a device group that holds them.");

    /// <summary>A name that is not a device name.</summary>
    public static readonly TextEntry MachineNameBad = new("machine.name.bad", "'{name}' is not a device name that can go in a query.");

    /// <summary>What a device name looks like.</summary>
    public static readonly TextEntry MachineNameBadHint = new("machine.name.bad.hint", "Use the host name or FQDN, such as web01 or web01.corp.example.");

    /// <summary>Not a Defender machine id.</summary>
    public static readonly TextEntry MachineIdBad = new("machine.id.bad", "'{id}' is not a Defender device id: those are 40 hex characters.");

    /// <summary>No device with an id.</summary>
    public static readonly TextEntry MachineNotFound = new("machine.not.found", "No Defender device has the id {id}.");

    /// <summary>Too many names at once.</summary>
    public static readonly TextEntry MachineTooMany = new("machine.too.many", "That is {count} names, more than the {most} looked up at once.");

    /// <summary>The label of a devices step's days.</summary>
    public static readonly TextEntry DevicesStepOlder = new("devices.step.older", "not seen for", kind: TextKind.Label);

    /// <summary>A devices step's days.</summary>
    public static readonly TextEntry DevicesStepDays = new("devices.step.days", "{days} days or more");

    /// <summary>A devices step that expects none.</summary>
    public static readonly TextEntry DevicesStepExpectNone = new("devices.step.expect.none", "none: any device gone quiet needs a look");

    /// <summary>A devices step that expects some.</summary>
    public static readonly TextEntry DevicesStepExpectSome = new("devices.step.expect.some", "at least one: none needs a look");

    /// <summary>A devices step that found none.</summary>
    public static readonly TextEntry DevicesStepNone = new("devices.step.none", "Every device has been seen in the last {days} days.");

    /// <summary>A devices step that found one.</summary>
    public static readonly TextEntry DevicesStepFoundOne = new("devices.step.found.one", "1 device not seen for {days} days.");

    /// <summary>A devices step that found several.</summary>
    public static readonly TextEntry DevicesStepFoundMany = new("devices.step.found.many", "{count} devices not seen for {days} days.");

    /// <summary>A devices step that found one where it expected none.</summary>
    public static readonly TextEntry DevicesStepUnexpectedOne = new("devices.step.unexpected.one", "1 device not seen for {days} days, where none was expected.");

    /// <summary>A devices step that found several where it expected none.</summary>
    public static readonly TextEntry DevicesStepUnexpectedMany = new("devices.step.unexpected.many", "{count} devices not seen for {days} days, where none were expected.");

    /// <summary>A devices step that found none where it expected some.</summary>
    public static readonly TextEntry DevicesStepMissing = new("devices.step.missing", "Every device has been seen in the last {days} days, where some were expected not to be.");

    /// <summary>Reading a device's alerts refused for want of a permission.</summary>
    public static readonly TextEntry AlertHintScope = new("alert.hint.scope", "Reading a device's alerts needs Alert.Read.All or Alert.ReadWrite.All for an app, or, for a person (the Azure CLI's sign-in included), a Defender role that can view data, such as Security Reader, and a device group that holds the device.");

    /// <summary>Reading a device's vulnerabilities refused for want of a permission.</summary>
    public static readonly TextEntry VulnerabilityHintScope = new("vulnerability.hint.scope", "Reading a device's vulnerabilities needs Vulnerability.Read.All for an app, or Vulnerability.Read for a person (the Azure CLI's sign-in included), with a Defender role that can view vulnerability management data and a device group that holds the device.");

    /// <summary>A device with more vulnerabilities than Defender sends at once.</summary>
    public static readonly TextEntry VulnerabilityHintTooMany = new("vulnerability.hint.too.many", "Defender has more vulnerabilities for this device than it sends at once: its export of software vulnerabilities per device reads them all.");

    /// <summary>Reading devices in Entra refused for want of a permission.</summary>
    public static readonly TextEntry EntraDeviceHintScope = new("entra.device.hint.scope", "Reading devices in Entra, and the groups they are in, needs Device.Read.All on the sign-in, with a role that may read the directory, such as Directory Readers or Global Reader.");

    /// <summary>An Entra object that is not there.</summary>
    public static readonly TextEntry EntraDeviceNotFound = new("entra.device.not.found", "Entra has no object with the id {id}: it may have been deleted.");

    /// <summary>Reading Intune refused for want of a permission or a licence.</summary>
    public static readonly TextEntry IntuneHintScope = new("intune.hint.scope", "Reading Intune needs DeviceManagementManagedDevices.Read.All on the sign-in, which the Azure CLI's sign-in never carries: use a profile that signs in with an app that has it. The tenant needs an Intune licence too.");

    /// <summary>Nothing looks wrong with a device.</summary>
    public static readonly TextEntry DeviceNoteFine = new("device.note.fine", "Its records in Defender, Entra and Intune look right.");

    /// <summary>A device not in Entra.</summary>
    public static readonly TextEntry DeviceNoteNoEntra = new("device.note.no.entra", "Not in Entra.");

    /// <summary>Several Entra objects with the name.</summary>
    public static readonly TextEntry DeviceNoteEntraMany = new("device.note.entra.many", "{count} Entra objects share this name: the older ones are likely stale registrations.");

    /// <summary>An Entra object disabled.</summary>
    public static readonly TextEntry DeviceNoteEntraDisabled = new("device.note.entra.disabled", "Entra object {id} is disabled.");

    /// <summary>A device not in Defender.</summary>
    public static readonly TextEntry DeviceNoteNoDefender = new("device.note.no.defender", "No Defender record.");

    /// <summary>Several Defender records.</summary>
    public static readonly TextEntry DeviceNoteDefenderMany = new("device.note.defender.many", "{count} Defender records: the newest is shown.");

    /// <summary>Not onboarded to Defender.</summary>
    public static readonly TextEntry DeviceNoteOnboarding = new("device.note.onboarding", "Defender's onboarding status is {status}.");

    /// <summary>A sensor not active.</summary>
    public static readonly TextEntry DeviceNoteHealth = new("device.note.health", "Defender's health is {health}.");

    /// <summary>A device Defender has not seen for a while.</summary>
    public static readonly TextEntry DeviceNoteQuiet = new("device.note.quiet", "Defender last saw it {days} days ago.");

    /// <summary>Defender holds no Entra link.</summary>
    public static readonly TextEntry DeviceNoteDefenderNoEntra = new("device.note.defender.no.entra", "Defender has no Entra device ID for it: it is not Entra joined or registered.");

    /// <summary>Defender linked to another Entra object.</summary>
    public static readonly TextEntry DeviceNoteDefenderLinked = new("device.note.defender.linked", "Defender links it to Entra device {id}, which is not one of the Entra objects with this name.");

    /// <summary>A device not in Intune.</summary>
    public static readonly TextEntry DeviceNoteNoIntune = new("device.note.no.intune", "Not enrolled in Intune.");

    /// <summary>Several Intune records.</summary>
    public static readonly TextEntry DeviceNoteIntuneMany = new("device.note.intune.many", "{count} Intune records: the most recently synced is shown.");

    /// <summary>A device not compliant.</summary>
    public static readonly TextEntry DeviceNoteNotCompliant = new("device.note.not.compliant", "Intune's compliance state is {state}.");

    /// <summary>Intune linked to another Entra object.</summary>
    public static readonly TextEntry DeviceNoteIntuneLinked = new("device.note.intune.linked", "Intune links it to Entra device {id}, which is not one of the Entra objects with this name.");

    /// <summary>A group not found.</summary>
    public static readonly TextEntry EntraGroupNotFound = new("entra.group.not.found", "No Entra group is {group}.");

    /// <summary>A group name more than one group has.</summary>
    public static readonly TextEntry EntraGroupAmbiguous = new("entra.group.ambiguous", "{count} Entra groups are called {group}.");

    /// <summary>What to do about a shared group name.</summary>
    public static readonly TextEntry EntraGroupAmbiguousHint = new("entra.group.ambiguous.hint", "Give the one meant by its object id.");

    /// <summary>A group that cannot be one.</summary>
    public static readonly TextEntry EntraGroupBad = new("entra.group.bad", "'{group}' is not a group's name or object id.");

    /// <summary>Reading groups refused.</summary>
    public static readonly TextEntry EntraGroupHintScope = new("entra.group.hint.scope", "Reading Entra's groups and their members needs GroupMember.Read.All or Directory.Read.All on the sign-in, with a role that may read the directory.");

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
    public static readonly TextEntry DeviceCheckNothing = new("device.check.nothing", "Nothing is asked of the devices.");

    /// <summary>What to do with no checks.</summary>
    public static readonly TextEntry DeviceCheckNothingHint = new("device.check.nothing.hint", "Choose at least one: in Entra, onboarded, active, a tag, a device group, a group, in Intune, compliant, antivirus up to date or a signature version.");

    /// <summary>Not in Entra.</summary>
    public static readonly TextEntry DeviceCheckNoEntra = new("device.check.no.entra", "not in Entra");

    /// <summary>Disabled in Entra.</summary>
    public static readonly TextEntry DeviceCheckDisabled = new("device.check.disabled", "disabled in Entra");

    /// <summary>In Entra once.</summary>
    public static readonly TextEntry DeviceCheckPresent = new("device.check.present", "present");

    /// <summary>In Entra more than once.</summary>
    public static readonly TextEntry DeviceCheckShared = new("device.check.shared", "{count} objects share the name");

    /// <summary>Not in Defender.</summary>
    public static readonly TextEntry DeviceCheckNoDefender = new("device.check.no.defender", "no Defender record");

    /// <summary>Onboarded.</summary>
    public static readonly TextEntry DeviceCheckIsOnboarded = new("device.check.is.onboarded", "onboarded, {health}");

    /// <summary>Not onboarded.</summary>
    public static readonly TextEntry DeviceCheckNotOnboarded = new("device.check.not.onboarded", "not onboarded");

    /// <summary>Tagged.</summary>
    public static readonly TextEntry DeviceCheckTagged = new("device.check.tagged", "tagged");

    /// <summary>Not tagged.</summary>
    public static readonly TextEntry DeviceCheckUntagged = new("device.check.untagged", "tag missing");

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
    public static readonly TextEntry AntivirusVersionBad = new("antivirus.version.bad", "'{version}' is not a version: give up to four numbers split by dots, such as 1.419.0.0.");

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
    public static readonly TextEntry DeviceCheckNoAntivirus = new("device.check.no.antivirus", "not in Advanced Hunting");

    /// <summary>Signatures current.</summary>
    public static readonly TextEntry DeviceCheckAvUpToDate = new("device.check.av.up.to.date", "up to date, {signature}");

    /// <summary>Signatures not current.</summary>
    public static readonly TextEntry DeviceCheckAvOutOfDate = new("device.check.av.out.of.date", "out of date, {signature}");

    /// <summary>The check does not apply or has not run.</summary>
    public static readonly TextEntry DeviceCheckAvNotAssessed = new("device.check.av.not.assessed", "not assessed, {signature}");

    /// <summary>No signature version.</summary>
    public static readonly TextEntry DeviceCheckAvUnknown = new("device.check.av.unknown", "signature not reported");

    /// <summary>Reading the tenant's alerts refused.</summary>
    public static readonly TextEntry AlertsHintScope = new("alerts.hint.scope", "Reading alerts needs Alert.Read.All or Alert.ReadWrite.All for an app, or, for a person (the Azure CLI's sign-in included), a Defender role that can view data, such as Security Reader. A person sees only the alerts on devices in the device groups their role covers.");

    /// <summary>Reading the tenant's indicators refused.</summary>
    public static readonly TextEntry IndicatorsHintScope = new("indicators.hint.scope", "Listing indicators needs Ti.ReadWrite.All for an app to see them all (with Ti.ReadWrite an app sees only those it made), or Ti.ReadWrite on a person's sign-in. Defender has no read-only permission for them, though this only reads.");

    /// <summary>A timeline asked of no kind of event.</summary>
    public static readonly TextEntry TimelineNoKinds = new("timeline.no.kinds", "No kind of event was chosen.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TimelineNoKindsHint = new("timeline.no.kinds.hint", "Choose at least one: processes, network, files, registry, logons, image loads, other events or alerts.");

    /// <summary>A pivot given nothing.</summary>
    public static readonly TextEntry PivotNone = new("pivot.none", "No indicators were given.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PivotNoneHint = new("pivot.none.hint", "Paste addresses, hashes or user principal names, one a line or separated by commas.");

    /// <summary>A pivot given too many.</summary>
    public static readonly TextEntry PivotTooMany = new("pivot.too.many", "{count} indicators is more than one query looks for ({most}).");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PivotTooManyHint = new("pivot.too.many.hint", "Split the list, and look for it in parts.");

    /// <summary>Not an address.</summary>
    public static readonly TextEntry PivotNotIp = new("pivot.not.ip", "'{value}' is not an IP address.");

    /// <summary>What an address looks like.</summary>
    public static readonly TextEntry PivotNotIpHint = new("pivot.not.ip.hint", "Give one address, such as 203.0.113.7 or 2001:db8::1 (a range is not searched).");

    /// <summary>Not a hash.</summary>
    public static readonly TextEntry PivotNotHash = new("pivot.not.hash", "'{value}' is not an MD5, SHA-1 or SHA-256 hash.");

    /// <summary>What a hash looks like.</summary>
    public static readonly TextEntry PivotNotHashHint = new("pivot.not.hash.hint", "A hash is 32, 40 or 64 hexadecimal characters.");

    /// <summary>Not a user principal name.</summary>
    public static readonly TextEntry PivotNotUser = new("pivot.not.user", "'{value}' is not a user principal name.");

    /// <summary>What one looks like.</summary>
    public static readonly TextEntry PivotNotUserHint = new("pivot.not.user.hint", "Give the sign-in name, such as alice@contoso.example: letters without accents, digits and ' . _ - ! # ^ ~ + before the @.");

    /// <summary>A result that cannot be read.</summary>
    public static readonly TextEntry AnalyzerUnreadable = new("analyzer.unreadable", "{source} cannot be read: {reason}");

    /// <summary>XML that is not an analyzer result.</summary>
    public static readonly TextEntry AnalyzerNotResult = new("analyzer.not.result", "{source} is not an MDE Client Analyzer result: its XML is <{root}>.");

    /// <summary>What to give.</summary>
    public static readonly TextEntry AnalyzerNotResultHint = new("analyzer.not.result.hint", "Give the result zip, its folder, or MDEClientAnalyzer.xml or mde.xml.");

    /// <summary>A zip or folder holding no result.</summary>
    public static readonly TextEntry AnalyzerNoResult = new("analyzer.no.result", "{source} holds no MDE Client Analyzer result.");

    /// <summary>What it should hold.</summary>
    public static readonly TextEntry AnalyzerNoResultHint = new("analyzer.no.result.hint", "It should hold SystemInfoLogs\\MDEClientAnalyzer.xml (Windows) or mde.xml (Linux, macOS).");

    /// <summary>A result too large.</summary>
    public static readonly TextEntry AnalyzerTooLarge = new("analyzer.too.large", "{source}: the result is larger than {most} MB.");

    /// <summary>XML declaring a document type.</summary>
    public static readonly TextEntry AnalyzerDocumentType = new("analyzer.document.type", "{source}: refusing XML that declares a document type.");

    /// <summary>Not XML.</summary>
    public static readonly TextEntry AnalyzerNotXml = new("analyzer.not.xml", "{source} cannot be read as XML: {reason}");

    /// <summary>A refusal to list custom detection rules.</summary>
    public static readonly TextEntry DetectionsHintScope = new("detections.hint.scope", "Custom detection rules need CustomDetection.Read.All on the sign-in. The Azure CLI's sign-in carries it only if an admin consents it for the Azure CLI's own app: otherwise use a profile that signs in in a browser with an app that has it.");
}
