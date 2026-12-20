using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step reading Defender for Endpoint's alerts.</summary>
public static partial class CloudTexts
{
    /// <summary>The alerts read: those not yet resolved.</summary>
    public static readonly TextEntry AlertStepOpen = new("alert.step.open", "unresolved (new or in progress)");

    /// <summary>The alerts read: every status.</summary>
    public static readonly TextEntry AlertStepAny = new("alert.step.any", "all");

    /// <summary>The label of where the alerts are read from.</summary>
    public static readonly TextEntry AlertStepSource = new("alert.step.source", "source", kind: TextKind.Label);

    /// <summary>The alerts read: from every service Defender XDR gathers them from.</summary>
    public static readonly TextEntry AlertStepSourceAll = new("alert.step.source.all", "all services (Defender XDR)");

    /// <summary>What an alerts check expects: none.</summary>
    public static readonly TextEntry AlertStepExpectNone = new("alert.step.expect.none", "none (warning if any found)");

    /// <summary>What an alerts check expects: some.</summary>
    public static readonly TextEntry AlertStepExpectSome = new("alert.step.expect.some", "at least one (warning if none found)");

    /// <summary>No alerts found.</summary>
    public static readonly TextEntry AlertStepNone = new("alert.step.none", "No alerts.");

    /// <summary>One alert found.</summary>
    public static readonly TextEntry AlertStepFoundOne = new("alert.step.found.one", "1 alert.");

    /// <summary>Some alerts found.</summary>
    public static readonly TextEntry AlertStepFoundMany = new("alert.step.found.many", "{count} alerts.");

    /// <summary>One alert found where none was expected.</summary>
    public static readonly TextEntry AlertStepUnexpectedOne = new("alert.step.unexpected.one", "1 alert found, expected none.");

    /// <summary>Some alerts found where none were expected.</summary>
    public static readonly TextEntry AlertStepUnexpectedMany = new("alert.step.unexpected.many", "{count} alerts found, expected none.");

    /// <summary>No alerts found where some were expected.</summary>
    public static readonly TextEntry AlertStepMissing = new("alert.step.missing", "No alerts found, expected at least one.");

    /// <summary>The label of the note that the read stopped at its most.</summary>
    public static readonly TextEntry AlertStepCappedLabel = new("alert.step.capped.label", "note", kind: TextKind.Label);

    /// <summary>The read stopped at its most.</summary>
    public static readonly TextEntry AlertStepCapped = new("alert.step.capped", "Showing the newest {most} alerts in the time range. There may be more: use a shorter time range to see them all.");

    /// <summary>Some alerts found by a read that may have left some out.</summary>
    public static readonly TextEntry AlertStepCappedFound = new("alert.step.capped.found", "{count} or more alerts.");

    /// <summary>Some alerts found where none were expected, by a read that may have left some out.</summary>
    public static readonly TextEntry AlertStepCappedUnexpected = new("alert.step.capped.unexpected", "{count} or more alerts found, expected none.");

    /// <summary>No alerts found by a read that may have left some out.</summary>
    public static readonly TextEntry AlertStepCappedNone = new("alert.step.capped.none", "No alerts found in the first {most}. There may be more: use a shorter time range.");
}
