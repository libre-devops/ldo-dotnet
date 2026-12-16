using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// What was decided for one request waiting on the person: the step of its approval to record
/// the decision on, found when it was planned. The path holds only ids checked as GUIDs.
/// </summary>
public sealed record DecisionChange : PlannedChange
{
    /// <summary>The request as read.</summary>
    public required PimRequest Request { get; init; }

    /// <summary>Approve or deny.</summary>
    public required PimDecision Decision { get; init; }

    /// <summary>The reason PIM records with the decision, trimmed.</summary>
    public required string Reason { get; init; }

    /// <summary>The step's path, with its ids as names: what a span records.</summary>
    public string StepTemplate { get; init; } = string.Empty;

    /// <summary>The step's path, to send the decision to; empty when there is none to send.</summary>
    public string StepPath { get; init; } = string.Empty;
}
