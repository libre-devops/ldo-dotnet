using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step reading Defender for Endpoint's alerts.</summary>
public static partial class CloudTexts
{
    /// <summary>The alerts read: those not yet resolved.</summary>
    public static readonly TextEntry AlertStepOpen = new("alert.step.open", "not resolved: new or in progress");

    /// <summary>The alerts read: every status.</summary>
    public static readonly TextEntry AlertStepAny = new("alert.step.any", "any status");

    /// <summary>What an alerts check expects: none.</summary>
    public static readonly TextEntry AlertStepExpectNone = new("alert.step.expect.none", "none: any alert needs a look");

    /// <summary>What an alerts check expects: some.</summary>
    public static readonly TextEntry AlertStepExpectSome = new("alert.step.expect.some", "at least one: none needs a look");

    /// <summary>No alerts found.</summary>
    public static readonly TextEntry AlertStepNone = new("alert.step.none", "No alerts.");

    /// <summary>One alert found.</summary>
    public static readonly TextEntry AlertStepFoundOne = new("alert.step.found.one", "1 alert.");

    /// <summary>Some alerts found.</summary>
    public static readonly TextEntry AlertStepFoundMany = new("alert.step.found.many", "{count} alerts.");

    /// <summary>One alert found where none was expected.</summary>
    public static readonly TextEntry AlertStepUnexpectedOne = new("alert.step.unexpected.one", "1 alert, where none was expected.");

    /// <summary>Some alerts found where none were expected.</summary>
    public static readonly TextEntry AlertStepUnexpectedMany = new("alert.step.unexpected.many", "{count} alerts, where none were expected.");

    /// <summary>No alerts found where some were expected.</summary>
    public static readonly TextEntry AlertStepMissing = new("alert.step.missing", "No alerts, where some were expected.");

    /// <summary>The label of the note that the read stopped at its most.</summary>
    public static readonly TextEntry AlertStepCappedLabel = new("alert.step.capped.label", "note", kind: TextKind.Label);

    /// <summary>The read stopped at its most.</summary>
    public static readonly TextEntry AlertStepCapped = new("alert.step.capped", "Read the newest {most} alerts in the window; there may be more. A shorter window reads them all.");
}
