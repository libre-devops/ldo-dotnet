using LibreDevOps.Ldo.Core.Changes;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Why a role that is not as asked is left alone all the same.</summary>
public enum LeftAloneWhy
{
    /// <summary>It is not left alone.</summary>
    None,

    /// <summary>An activation of it waits for approval already.</summary>
    WaitingForApproval,

    /// <summary>It is held outright, not activated, so there is nothing to deactivate.</summary>
    AssignedOutright,

    /// <summary>It was activated less than five minutes ago, and Microsoft refuses to deactivate it yet.</summary>
    ActivatedTooRecently,

    /// <summary>An activation of it was granted and is still being provisioned: it is not active yet, and is not asked for again.</summary>
    ActivationInProgress,
}

/// <summary>
/// What was decided for one role. It holds no request body and no start time: the body is built
/// from it when it is sent, so the start is the moment it goes.
/// </summary>
public sealed record PimChange : PlannedChange
{
    /// <summary>The role.</summary>
    public required RoleKey Role { get; init; }

    /// <summary>Activate or deactivate.</summary>
    public required PimAction Action { get; init; }

    /// <summary>The reason PIM records, trimmed.</summary>
    public required string Reason { get; init; }

    /// <summary>Who the request is for: the signed-in person's object id, read from that area's token.</summary>
    public required string PrincipalId { get; init; }

    /// <summary>The role as it stood when planned; null when it could not be found.</summary>
    public Standing? Standing { get; init; }

    /// <summary>How long it will be active for (an activation).</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>The longest its settings allow, when they say.</summary>
    public TimeSpan? Longest { get; init; }

    /// <summary>Whether the person chose the duration, rather than taking the longest.</summary>
    public bool DurationWasChosen { get; init; }

    /// <summary>The ticket's number, trimmed.</summary>
    public string? Ticket { get; init; }

    /// <summary>The ticket system's name, trimmed.</summary>
    public string? TicketSystem { get; init; }

    /// <summary>The Azure eligibility the request links to, as a GUID.</summary>
    public string? LinkedEligibilityId { get; init; }

    /// <summary>Why it is left alone, when it is.</summary>
    public LeftAloneWhy Why { get; init; }

    /// <summary>What Microsoft will check that the app cannot: approval, MFA, an authentication context.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];

    /// <summary>Whether the role's settings require approval for an activation: a request sent waits for an approver.</summary>
    public bool RequiresApproval { get; init; }
}
