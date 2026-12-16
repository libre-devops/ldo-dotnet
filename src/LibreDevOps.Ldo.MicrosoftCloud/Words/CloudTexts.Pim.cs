using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: Privileged Identity Management.</summary>
public static partial class CloudTexts
{
    /// <summary>A group role's name: being a member or an owner of a group.</summary>
    public static readonly TextEntry PimGroupRole = new("pim.group.role", "{access} of {group}");

    /// <summary>Hint: the tenant has no PIM licence.</summary>
    public static readonly TextEntry PimHintLicence = new("pim.hint.licence", "PIM needs Microsoft Entra ID P2 or ID Governance in the tenant.");

    /// <summary>Hint: the sign-in lacks PIM's Graph permissions.</summary>
    public static readonly TextEntry PimHintScopes = new("pim.hint.scopes", "Entra roles and groups need a sign-in with PIM's Graph permissions, which the Azure CLI's sign-in never carries: use a profile that signs in in a browser.");

    /// <summary>A deactivation given what only an activation takes.</summary>
    public static readonly TextEntry PimAskOnlyActivation = new("pim.ask.only.activation", "Only an activation takes a reason, a duration or a ticket.");

    /// <summary>An activation with no reason.</summary>
    public static readonly TextEntry PimAskNoReason = new("pim.ask.no.reason", "An activation says why.");

    /// <summary>What to do about a missing reason.</summary>
    public static readonly TextEntry PimAskNoReasonHint = new("pim.ask.no.reason.hint", "Say why you need the role: PIM records it.");

    /// <summary>A reason over the length allowed.</summary>
    public static readonly TextEntry PimAskReasonLong = new("pim.ask.reason.long", "The reason is longer than {limit} characters.");

    /// <summary>A reason on more than one line.</summary>
    public static readonly TextEntry PimAskReasonOneLine = new("pim.ask.reason.one.line", "The reason is one line of text.");

    /// <summary>A ticket number on more than one line.</summary>
    public static readonly TextEntry PimAskTicketOneLine = new("pim.ask.ticket.one.line", "A ticket's number is one line of text.");

    /// <summary>A ticket system's name on more than one line.</summary>
    public static readonly TextEntry PimAskSystemOneLine = new("pim.ask.system.one.line", "A ticket system's name is one line of text.");

    /// <summary>A ticket system with no ticket.</summary>
    public static readonly TextEntry PimAskSystemAlone = new("pim.ask.system.alone", "A ticket system is named only with the ticket's number.");

    /// <summary>A duration that is not whole minutes.</summary>
    public static readonly TextEntry PimAskWholeMinutes = new("pim.ask.whole.minutes", "A role is activated for whole minutes.");

    /// <summary>How to write a duration.</summary>
    public static readonly TextEntry PimDurationHint = new("pim.duration.hint", "Use, for example, 8h, 30m or 1h30m.");

    /// <summary>A bare number given as a duration.</summary>
    public static readonly TextEntry PimDurationNoUnit = new("pim.duration.no.unit", "'{text}' has no unit.");

    /// <summary>A duration that cannot be read.</summary>
    public static readonly TextEntry PimDurationUnreadable = new("pim.duration.unreadable", "Cannot read the duration '{text}'.");

    /// <summary>A duration of nothing.</summary>
    public static readonly TextEntry PimDurationZero = new("pim.duration.zero", "The duration '{text}' must be more than zero.");

    /// <summary>A role with no PIM policy.</summary>
    public static readonly TextEntry PimSettingsNone = new("pim.settings.none", "There are no PIM settings for {name}.");

    /// <summary>A group access that is neither member nor owner.</summary>
    public static readonly TextEntry PimAccessBad = new("pim.access.bad", "'{value}' is not member or owner.");

    /// <summary>Text that is not an Azure scope.</summary>
    public static readonly TextEntry PimScopeBad = new("pim.scope.bad", "'{value}' is not an Azure scope.");

    /// <summary>What an Azure scope looks like.</summary>
    public static readonly TextEntry PimScopeBadHint = new("pim.scope.bad.hint", "Use /subscriptions/ID, a resource group or resource under it, or /providers/Microsoft.Management/managementGroups/NAME.");
}
