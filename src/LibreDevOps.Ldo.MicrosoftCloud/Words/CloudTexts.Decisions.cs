using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of approving and denying PIM requests.</summary>
public static partial class CloudTexts
{
    /// <summary>A request's name in a plan.</summary>
    public static readonly TextEntry DecisionName = new("pim.decision.name", "{who}: {role}");

    /// <summary>No step of the approval waits on the person.</summary>
    public static readonly TextEntry DecisionNotYours = new("pim.decision.not.yours", "No step of its approval waits on you now.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionNotYoursHint = new("pim.decision.not.yours.hint", "Another approver may have decided it, or it may have ended. Refresh to see where it stands.");

    /// <summary>The person decided it already, the other way.</summary>
    public static readonly TextEntry DecisionDecided = new("pim.decision.decided", "You decided it already: {result}.");

    /// <summary>The request has no approval the app can read.</summary>
    public static readonly TextEntry DecisionNoApproval = new("pim.decision.no.approval", "The request names no approval that can be read.");

    /// <summary>Another approver decided first.</summary>
    public static readonly TextEntry DecisionConflictHint = new("pim.decision.conflict.hint", "Another approver decided it first. Refresh to see where it stands.");

    /// <summary>The reason is missing.</summary>
    public static readonly TextEntry DecisionReasonMissing = new("pim.decision.reason.missing", "Give a reason: PIM records it with your decision.");

    /// <summary>The reason is too long.</summary>
    public static readonly TextEntry DecisionReasonTooLong = new("pim.decision.reason.too.long", "Keep the reason to {most} characters.");
}
