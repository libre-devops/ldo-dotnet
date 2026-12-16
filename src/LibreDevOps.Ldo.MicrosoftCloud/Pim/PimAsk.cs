using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Whether a role is to be activated or deactivated.</summary>
public enum PimAction
{
    /// <summary>Make an eligible role active, for a time.</summary>
    Activate,

    /// <summary>End an activation early.</summary>
    Deactivate,
}

/// <summary>A field of what is asked, which a problem belongs to.</summary>
public enum AskField
{
    /// <summary>The reason.</summary>
    Reason,

    /// <summary>How long.</summary>
    Duration,

    /// <summary>The ticket's number.</summary>
    Ticket,

    /// <summary>The ticket system's name.</summary>
    TicketSystem,
}

/// <summary>What a person asks of PIM, for one or more roles of one area.</summary>
/// <param name="Action">Activate or deactivate.</param>
/// <param name="Roles">The roles.</param>
/// <param name="Reason">Why. Every activation says.</param>
/// <param name="Duration">How long, as typed; null for the longest each role allows.</param>
/// <param name="Ticket">The ticket's number, or null.</param>
/// <param name="TicketSystem">The system the ticket is in, or null.</param>
public sealed record PimAsk(PimAction Action, IReadOnlyList<RoleKey> Roles, string Reason, string? Duration, string? Ticket, string? TicketSystem);

/// <summary>Something wrong with one field of what is asked.</summary>
/// <param name="Field">The field.</param>
/// <param name="Problem">What is wrong.</param>
public sealed record AskProblem(AskField Field, Problem Problem);
