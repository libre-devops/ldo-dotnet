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
}
