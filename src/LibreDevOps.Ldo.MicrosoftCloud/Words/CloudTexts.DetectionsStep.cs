using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step listing the custom detection rules that are off.</summary>
public static partial class CloudTexts
{
    /// <summary>The rules listed: those Defender turned off itself.</summary>
    public static readonly TextEntry DetectionsStepAuto = new("detections.step.auto", "auto-disabled");

    /// <summary>The rules listed: those turned off by a person.</summary>
    public static readonly TextEntry DetectionsStepDisabled = new("detections.step.disabled", "disabled");

    /// <summary>The rules listed: those off either way.</summary>
    public static readonly TextEntry DetectionsStepEither = new("detections.step.either", "auto-disabled or disabled");

    /// <summary>What a detection rules check expects.</summary>
    public static readonly TextEntry DetectionsStepExpect = new("detections.step.expect", "none (warning if any found)");

    /// <summary>No rules found in the status asked for.</summary>
    public static readonly TextEntry DetectionsStepNone = new("detections.step.none", "No {status} rules.");

    /// <summary>One rule found in the status asked for.</summary>
    public static readonly TextEntry DetectionsStepFoundOne = new("detections.step.found.one", "1 {status} rule found, expected none.");

    /// <summary>Some rules found in the status asked for.</summary>
    public static readonly TextEntry DetectionsStepFoundMany = new("detections.step.found.many", "{count} {status} rules found, expected none.");

    /// <summary>The label of the note about auto-disabled rules.</summary>
    public static readonly TextEntry DetectionsStepNoteLabel = new("detections.step.note.label", "note", kind: TextKind.Label);

    /// <summary>Why Defender turns a rule off, as far as anyone can tell now: Graph no longer says.</summary>
    public static readonly TextEntry DetectionsStepAutoNote = new("detections.step.auto.note", "Defender turns a rule off itself, usually after repeated query failures. Fix each query before you enable the rule again.");

    /// <summary>The label of the note that the table lists only some of the rules.</summary>
    public static readonly TextEntry DetectionsStepShowing = new("detections.step.showing", "showing", kind: TextKind.Label);

    /// <summary>The table lists only some of the rules.</summary>
    public static readonly TextEntry DetectionsStepFirst = new("detections.step.first", "first {most} of {count} rules, by name");
}
