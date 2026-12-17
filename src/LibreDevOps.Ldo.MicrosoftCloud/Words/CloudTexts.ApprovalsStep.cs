using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step listing the PIM requests waiting on the person to approve them.</summary>
public static partial class CloudTexts
{
    /// <summary>The label for what an approvals check reads.</summary>
    public static readonly TextEntry ApprovalsStepReadsLabel = new("approvals.step.reads.label", "reads", kind: TextKind.Label);

    /// <summary>What an approvals check reads.</summary>
    public static readonly TextEntry ApprovalsStepReads = new("approvals.step.reads", "the PIM requests waiting on you to approve them, in Azure, Entra and groups");

    /// <summary>What an approvals check expects.</summary>
    public static readonly TextEntry ApprovalsStepExpect = new("approvals.step.expect", "none: any request waiting needs a look");

    /// <summary>Nothing waiting.</summary>
    public static readonly TextEntry ApprovalsStepNone = new("approvals.step.none", "No requests waiting on you.");

    /// <summary>One request waiting.</summary>
    public static readonly TextEntry ApprovalsStepFoundOne = new("approvals.step.found.one", "1 request waiting on you to approve it.");

    /// <summary>Some requests waiting.</summary>
    public static readonly TextEntry ApprovalsStepFoundMany = new("approvals.step.found.many", "{count} requests waiting on you to approve them.");

    /// <summary>The label for an area that could not be read.</summary>
    public static readonly TextEntry ApprovalsStepFailedLabel = new("approvals.step.failed.label", "not read", kind: TextKind.Label);

    /// <summary>An area that could not be read, and why.</summary>
    public static readonly TextEntry ApprovalsStepFailed = new("approvals.step.failed", "{area}: {problem}");
}
