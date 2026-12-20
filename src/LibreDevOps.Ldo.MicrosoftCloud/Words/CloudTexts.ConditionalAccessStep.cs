using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step listing the Conditional Access policies changed lately.</summary>
public static partial class CloudTexts
{
    /// <summary>How far back a Conditional Access check looks, with the span: created or modified in the last 7 days.</summary>
    public static readonly TextEntry CaStepChanged = new("ca.step.changed", "created or modified in {span}");

    /// <summary>The label of the state a Conditional Access check lists.</summary>
    public static readonly TextEntry CaStepStateLabel = new("ca.step.state.label", "state", kind: TextKind.Label);

    /// <summary>A policy's state: on.</summary>
    public static readonly TextEntry CaStepEnabled = new("ca.step.enabled", "enabled");

    /// <summary>A policy's state: report-only.</summary>
    public static readonly TextEntry CaStepReportOnly = new("ca.step.report.only", "report-only");

    /// <summary>A policy's state: off.</summary>
    public static readonly TextEntry CaStepDisabled = new("ca.step.disabled", "disabled");

    /// <summary>The policies listed are in any state.</summary>
    public static readonly TextEntry CaStepAnyState = new("ca.step.any.state", "all");

    /// <summary>What a Conditional Access check expects.</summary>
    public static readonly TextEntry CaStepExpect = new("ca.step.expect", "none (warning if any found)");

    /// <summary>No policy in any state created or modified in the window.</summary>
    public static readonly TextEntry CaStepNone = new("ca.step.none", "No policies created or modified in {span}.");

    /// <summary>No policy in the state asked for created or modified in the window.</summary>
    public static readonly TextEntry CaStepNoneIn = new("ca.step.none.in", "No {state} policies created or modified in {span}.");

    /// <summary>One policy in any state created or modified in the window.</summary>
    public static readonly TextEntry CaStepFoundOne = new("ca.step.found.one", "1 policy created or modified in {span}, expected none.");

    /// <summary>One policy in the state asked for created or modified in the window.</summary>
    public static readonly TextEntry CaStepFoundOneIn = new("ca.step.found.one.in", "1 {state} policy created or modified in {span}, expected none.");

    /// <summary>Some policies in any state created or modified in the window.</summary>
    public static readonly TextEntry CaStepFoundMany = new("ca.step.found.many", "{count} policies created or modified in {span}, expected none.");

    /// <summary>Some policies in the state asked for created or modified in the window.</summary>
    public static readonly TextEntry CaStepFoundManyIn = new("ca.step.found.many.in", "{count} {state} policies created or modified in {span}, expected none.");

    /// <summary>The label of the note that the table lists only some of the policies.</summary>
    public static readonly TextEntry CaStepShowing = new("ca.step.showing", "showing", kind: TextKind.Label);

    /// <summary>The table lists only some of the policies.</summary>
    public static readonly TextEntry CaStepFirst = new("ca.step.first", "first {most} of {count} policies, most recent first");
}
