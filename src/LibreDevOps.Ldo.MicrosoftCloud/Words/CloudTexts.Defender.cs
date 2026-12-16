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
}
