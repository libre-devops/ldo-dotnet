using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The words of approving and denying PIM requests.</summary>
public static partial class CloudTexts
{
    /// <summary>A request's name in a plan.</summary>
    public static readonly TextEntry DecisionName = new("pim.decision.name", "{who}: {role}");

    /// <summary>No step of the approval waits on the person.</summary>
    public static readonly TextEntry DecisionNotYours = new("pim.decision.not.yours", "This request isn't pending your approval.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionNotYoursHint = new("pim.decision.not.yours.hint", "Another approver may have already approved or denied it, or it may have expired. Refresh to see its current status.");

    /// <summary>The person decided it already, the other way.</summary>
    public static readonly TextEntry DecisionDecided = new("pim.decision.decided", "You already reviewed this request ({result}).");

    /// <summary>The request has no approval the app can read.</summary>
    public static readonly TextEntry DecisionNoApproval = new("pim.decision.no.approval", "Couldn't find an approval for this request.");

    /// <summary>Another approver decided first.</summary>
    public static readonly TextEntry DecisionConflictHint = new("pim.decision.conflict.hint", "Another approver has already approved or denied it. Refresh to see its current status.");

    /// <summary>The reason is missing.</summary>
    public static readonly TextEntry DecisionReasonMissing = new("pim.decision.reason.missing", "Reason is required. PIM records it with your decision.");

    /// <summary>The reason is too long.</summary>
    public static readonly TextEntry DecisionReasonTooLong = new("pim.decision.reason.too.long", "Reason must be {most} characters or fewer.");
}
