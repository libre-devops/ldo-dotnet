using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step listing the PIM requests waiting on the person to approve them.</summary>
public static partial class CloudTexts
{
    /// <summary>The label for what an approvals check reads.</summary>
    public static readonly TextEntry ApprovalsStepReadsLabel = new("approvals.step.reads.label", "reads", kind: TextKind.Label);

    /// <summary>What an approvals check reads.</summary>
    public static readonly TextEntry ApprovalsStepReads = new("approvals.step.reads", "PIM requests pending your approval in Azure, Entra and groups");

    /// <summary>What an approvals check expects.</summary>
    public static readonly TextEntry ApprovalsStepExpect = new("approvals.step.expect", "none (warning if any pending)");

    /// <summary>Nothing waiting.</summary>
    public static readonly TextEntry ApprovalsStepNone = new("approvals.step.none", "No requests pending your approval.");

    /// <summary>One request waiting.</summary>
    public static readonly TextEntry ApprovalsStepFoundOne = new("approvals.step.found.one", "1 request pending your approval.");

    /// <summary>Some requests waiting.</summary>
    public static readonly TextEntry ApprovalsStepFoundMany = new("approvals.step.found.many", "{count} requests pending your approval.");

    /// <summary>The label for an area that could not be read.</summary>
    public static readonly TextEntry ApprovalsStepFailedLabel = new("approvals.step.failed.label", "read failed", kind: TextKind.Label);

    /// <summary>An area that could not be read, and why.</summary>
    public static readonly TextEntry ApprovalsStepFailed = new("approvals.step.failed", "{area}: {problem}");

    /// <summary>The Azure area's name in a summary.</summary>
    public static readonly TextEntry ApprovalsStepAreaAzure = new("approvals.step.area.azure", "Azure roles");

    /// <summary>The Entra area's name in a summary.</summary>
    public static readonly TextEntry ApprovalsStepAreaEntra = new("approvals.step.area.entra", "Entra roles");

    /// <summary>The groups area's name in a summary.</summary>
    public static readonly TextEntry ApprovalsStepAreaGroups = new("approvals.step.area.groups", "PIM for Groups");

    /// <summary>Areas named together: the first ones, then the last.</summary>
    public static readonly TextEntry ApprovalsStepAreas = new("approvals.step.areas", "{first} and {last}");

    /// <summary>Nothing waiting in the areas read, and some could not be read.</summary>
    public static readonly TextEntry ApprovalsStepPartNone = new("approvals.step.part.none", "No requests pending your approval in {read}. Couldn't read {unread}.");

    /// <summary>One request waiting in the areas read, and some could not be read.</summary>
    public static readonly TextEntry ApprovalsStepPartOne = new("approvals.step.part.one", "1 request pending your approval in {read}. Couldn't read {unread}.");

    /// <summary>Some requests waiting in the areas read, and some could not be read.</summary>
    public static readonly TextEntry ApprovalsStepPartMany = new("approvals.step.part.many", "{count} requests pending your approval in {read}. Couldn't read {unread}.");

    /// <summary>No area could be read.</summary>
    public static readonly TextEntry ApprovalsStepUnread = new("approvals.step.unread", "Couldn't read requests pending your approval in {unread}.");
}
