using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step pivoting on indicators.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the line saying what the step looks for.</summary>
    public static readonly TextEntry PivotStepType = new("pivot.step.type", "indicator type", kind: TextKind.Label);

    /// <summary>It looks for IP addresses.</summary>
    public static readonly TextEntry PivotStepIp = new("pivot.step.ip", "IP addresses");

    /// <summary>It looks for file hashes.</summary>
    public static readonly TextEntry PivotStepHash = new("pivot.step.hash", "file hashes (MD5, SHA-1 or SHA-256)");

    /// <summary>It looks for users.</summary>
    public static readonly TextEntry PivotStepUser = new("pivot.step.user", "users (user principal names)");

    /// <summary>The label of the line saying where its indicators come from.</summary>
    public static readonly TextEntry PivotStepIndicators = new("pivot.step.indicators", "indicators", kind: TextKind.Label);

    /// <summary>Its indicators are what the runbook is given at Run.</summary>
    public static readonly TextEntry PivotStepFromInput = new("pivot.step.from.input", "{name}, entered at Run");

    /// <summary>The label of the line saying what was left out.</summary>
    public static readonly TextEntry PivotStepSkippedLabel = new("pivot.step.skipped.label", "skipped", kind: TextKind.Label);

    /// <summary>Values from earlier steps that are not of the kind looked for, left out.</summary>
    public static readonly TextEntry PivotStepSkipped = new(
        "pivot.step.skipped", "{count} value from earlier steps isn't of this indicator type.", "{count} values from earlier steps aren't of this indicator type.");

    /// <summary>More indicators than one query looks for: only the first are.</summary>
    public static readonly TextEntry PivotStepFirst = new("pivot.step.first", "Searched the first {most} of {count}.");

    /// <summary>The label of the line naming the indicators seen nowhere.</summary>
    public static readonly TextEntry PivotStepNotSeen = new("pivot.step.not.seen", "not seen", kind: TextKind.Label);

    /// <summary>The label of the line naming the tables this tenant does not have.</summary>
    public static readonly TextEntry PivotStepMissingTables = new("pivot.step.missing.tables", "tables not in this tenant", kind: TextKind.Label);

    /// <summary>The label of the line naming the columns this tenant's tables lack.</summary>
    public static readonly TextEntry PivotStepMissingColumns = new("pivot.step.missing.columns", "columns not in this tenant", kind: TextKind.Label);

    /// <summary>The label of the line naming the tables searched.</summary>
    public static readonly TextEntry PivotStepSearched = new("pivot.step.searched", "tables searched", kind: TextKind.Label);

    /// <summary>Nothing to look for: the input was left empty, and earlier steps gave nothing of the kind.</summary>
    public static readonly TextEntry PivotStepNothing = new("pivot.step.nothing", "No indicators to search.");

    /// <summary>Not one of them seen.</summary>
    public static readonly TextEntry PivotStepNone = new("pivot.step.none", "No sightings. Indicators searched: {count}.");

    /// <summary>Where they were seen.</summary>
    public static readonly TextEntry PivotStepSeen = new("pivot.step.seen", "Sightings: {sightings}. Indicators seen: {seen} of {count}.");

    /// <summary>None of the tables searched are in this tenant, so nothing was searched.</summary>
    public static readonly TextEntry PivotStepNoTables = new("pivot.step.no.tables", "Nothing searched: none of the tables are in this tenant. Check that the profile uses the right tenant.");
}
