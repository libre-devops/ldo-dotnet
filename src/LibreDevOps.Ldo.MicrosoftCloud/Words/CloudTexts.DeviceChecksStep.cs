using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step checking named devices.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the line naming the devices checked, as the runbook gives them.</summary>
    public static readonly TextEntry DeviceChecksStepDevices = new("device.checks.step.devices", "devices", kind: TextKind.Label);

    /// <summary>A device the runbook is given at Run, among the devices named.</summary>
    public static readonly TextEntry DeviceChecksStepFromInput = new("device.checks.step.from.input", "{name}, entered at Run");

    /// <summary>The label of the line naming the checks made.</summary>
    public static readonly TextEntry DeviceChecksStepChecks = new("device.checks.step.checks", "checks", kind: TextKind.Label);

    /// <summary>The label of the line saying what was left out.</summary>
    public static readonly TextEntry DeviceChecksStepSkippedLabel = new("device.checks.step.skipped.label", "skipped", kind: TextKind.Label);

    /// <summary>Values from earlier steps that are not device names, left out.</summary>
    public static readonly TextEntry DeviceChecksStepSkipped = new(
        "device.checks.step.skipped", "{count} value from earlier steps isn't a device name.", "{count} values from earlier steps aren't device names.");

    /// <summary>More devices than one check takes: only the first are checked.</summary>
    public static readonly TextEntry DeviceChecksStepFirst = new("device.checks.step.first", "Checked the first {most} of {count}.");

    /// <summary>The label of the line saying a service refused the read.</summary>
    public static readonly TextEntry DeviceChecksStepNotRead = new("device.checks.step.not.read", "read failed", kind: TextKind.Label);

    /// <summary>A service refused the read, so its checks weren't made: which, and why.</summary>
    public static readonly TextEntry DeviceChecksStepNotReadWhy = new("device.checks.step.not.read.why", "{checks}: {why}");

    /// <summary>Nothing to check: the input was left empty, and earlier steps gave no device.</summary>
    public static readonly TextEntry DeviceChecksStepNothing = new("device.checks.step.nothing", "No devices to check.");

    /// <summary>How many devices passed every check.</summary>
    public static readonly TextEntry DeviceChecksStepPassed = new("device.checks.step.passed", "Devices that passed all checks: {passed} of {count}.");

    /// <summary>How many passed every check made, and the checks that couldn't be made.</summary>
    public static readonly TextEntry DeviceChecksStepUnchecked = new("device.checks.step.unchecked", "Devices that passed all checks: {passed} of {count}. Couldn't check: {checks}.");

    /// <summary>A check a device failed, in its table's Result column.</summary>
    public static readonly TextEntry DeviceChecksStepFailed = new("device.checks.step.failed", "Failed");

    /// <summary>A check that couldn't be made on a device, in its table's Result column.</summary>
    public static readonly TextEntry DeviceChecksStepError = new("device.checks.step.error", "Couldn't check");
}
