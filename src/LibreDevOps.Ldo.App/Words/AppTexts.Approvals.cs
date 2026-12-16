using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The approvals page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry ApprovalsName = new("approvals.name", "Approvals");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry ApprovalsPrompt = new("approvals.prompt", "$ ldo pim approvals", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry ApprovalsTitle = new("approvals.title", "Waiting on you");

    /// <summary>What the page is.</summary>
    public static readonly TextEntry ApprovalsIntro = new("approvals.intro", "Requests for a role, in every area, that PIM asks you to approve. Choose one to see everything it asked for.");

    /// <summary>How many wait.</summary>
    public static readonly TextEntry ApprovalsCount = new("approvals.count", "{count} request waits on you.", "{count} requests wait on you.");

    /// <summary>None wait.</summary>
    public static readonly TextEntry ApprovalsNone = new("approvals.none", "Nothing waits on you.");

    /// <summary>Not read yet.</summary>
    public static readonly TextEntry ApprovalsNotRead = new("approvals.not.read", "Not read yet.");

    /// <summary>The rail's words for the count.</summary>
    public static readonly TextEntry ApprovalsMark = new("approvals.mark", "{count} waiting on you");

    /// <summary>The refresh button.</summary>
    public static readonly TextEntry ApprovalsRefresh = new("approvals.refresh", "Refresh");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteApprovals = new("palette.approvals", "Read the PIM requests waiting on you");

    /// <summary>The column of who asked.</summary>
    public static readonly TextEntry ApprovalsWho = new("approvals.who", "Who", kind: TextKind.Label);

    /// <summary>The column of the role.</summary>
    public static readonly TextEntry ApprovalsRole = new("approvals.role", "Role", kind: TextKind.Label);

    /// <summary>The column of where.</summary>
    public static readonly TextEntry ApprovalsScope = new("approvals.scope", "Scope", kind: TextKind.Label);

    /// <summary>The column of how long.</summary>
    public static readonly TextEntry ApprovalsFor = new("approvals.for", "For", kind: TextKind.Label);

    /// <summary>The column of when.</summary>
    public static readonly TextEntry ApprovalsAsked = new("approvals.asked", "Asked", kind: TextKind.Label);

    /// <summary>Asked minutes ago.</summary>
    public static readonly TextEntry ApprovalsAskedMinutes = new("approvals.asked.minutes", "{minutes} min ago");

    /// <summary>Asked hours ago.</summary>
    public static readonly TextEntry ApprovalsAskedHours = new("approvals.asked.hours", "{hours} h {minutes} min ago");

    /// <summary>Asked days ago.</summary>
    public static readonly TextEntry ApprovalsAskedDays = new("approvals.asked.days", "{days} d ago");

    /// <summary>Who asked, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsWho = new("approvals.details.who", "Asked by");

    /// <summary>Their id, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsWhoId = new("approvals.details.who.id", "Their object ID");

    /// <summary>The area, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsArea = new("approvals.details.area", "Area");

    /// <summary>The details heading when nothing is chosen.</summary>
    public static readonly TextEntry ApprovalsChoose = new("approvals.choose", "Choose a request to see what it asked for.");
}
