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
}
