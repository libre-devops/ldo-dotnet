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
    public static readonly TextEntry ApprovalsTitle = new("approvals.title", "Approve requests");

    /// <summary>What the page is.</summary>
    public static readonly TextEntry ApprovalsIntro = new("approvals.intro", "PIM requests pending your approval, across Entra roles, Azure resources and groups.");

    /// <summary>How many wait.</summary>
    public static readonly TextEntry ApprovalsCount = new("approvals.count", "{count} pending request.", "{count} pending requests.");

    /// <summary>None wait.</summary>
    public static readonly TextEntry ApprovalsNone = new("approvals.none", "No pending requests.");

    /// <summary>Not read yet.</summary>
    public static readonly TextEntry ApprovalsNotRead = new("approvals.not.read", "Not loaded yet.");

    /// <summary>The rail's words for the count.</summary>
    public static readonly TextEntry ApprovalsMark = new("approvals.mark", "{count} pending");

    /// <summary>The refresh button.</summary>
    public static readonly TextEntry ApprovalsRefresh = new("approvals.refresh", "Refresh");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteApprovals = new("palette.approvals", "Load pending PIM approvals");

    /// <summary>The column of who asked.</summary>
    public static readonly TextEntry ApprovalsWho = new("approvals.who", "Requestor", kind: TextKind.Label);

    /// <summary>The column of the role.</summary>
    public static readonly TextEntry ApprovalsRole = new("approvals.role", "Role", kind: TextKind.Label);

    /// <summary>The column of where.</summary>
    public static readonly TextEntry ApprovalsScope = new("approvals.scope", "Scope", kind: TextKind.Label);

    /// <summary>The column of how long.</summary>
    public static readonly TextEntry ApprovalsFor = new("approvals.for", "Duration", kind: TextKind.Label);

    /// <summary>The column of when.</summary>
    public static readonly TextEntry ApprovalsAsked = new("approvals.asked", "Requested", kind: TextKind.Label);

    /// <summary>Asked minutes ago.</summary>
    public static readonly TextEntry ApprovalsAskedMinutes = new("approvals.asked.minutes", "{minutes} min ago");

    /// <summary>Asked hours ago.</summary>
    public static readonly TextEntry ApprovalsAskedHours = new("approvals.asked.hours", "{hours} h {minutes} min ago");

    /// <summary>Asked days ago.</summary>
    public static readonly TextEntry ApprovalsAskedDays = new("approvals.asked.days", "{days} d ago");

    /// <summary>Who asked, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsWho = new("approvals.details.who", "Requested by");

    /// <summary>Their id, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsWhoId = new("approvals.details.who.id", "Requestor object ID");

    /// <summary>The area, in the details.</summary>
    public static readonly TextEntry ApprovalsDetailsArea = new("approvals.details.area", "Type");

    /// <summary>The details heading when nothing is chosen.</summary>
    public static readonly TextEntry ApprovalsChoose = new("approvals.choose", "Select a request to see its details.");

    /// <summary>The approve button.</summary>
    public static readonly TextEntry DecisionApprove = new("approvals.approve", "Approve");

    /// <summary>The deny button.</summary>
    public static readonly TextEntry DecisionDeny = new("approvals.deny", "Deny");

    /// <summary>The heading of an approval.</summary>
    public static readonly TextEntry DecisionApproveTitle = new("approvals.approve.title", "Approve {who}'s request");

    /// <summary>The heading of a denial.</summary>
    public static readonly TextEntry DecisionDenyTitle = new("approvals.deny.title", "Deny {who}'s request");

    /// <summary>The reason's label.</summary>
    public static readonly TextEntry DecisionReason = new("approvals.reason", "Reason", kind: TextKind.Label);

    /// <summary>The review button.</summary>
    public static readonly TextEntry DecisionReview = new("approvals.review", "Review");

    /// <summary>The back button.</summary>
    public static readonly TextEntry DecisionBack = new("approvals.back", "Edit reason");

    /// <summary>The close button.</summary>
    public static readonly TextEntry DecisionClose = new("approvals.close", "Close");

    /// <summary>Reading the approval.</summary>
    public static readonly TextEntry DecisionReading = new("approvals.reading", "Checking the request...");

    /// <summary>The plan, to approve.</summary>
    public static readonly TextEntry DecisionWillApprove = new("approvals.will.approve", "Ready to approve {who}'s request.");

    /// <summary>The plan, to deny.</summary>
    public static readonly TextEntry DecisionWillDeny = new("approvals.will.deny", "Ready to deny {who}'s request.");

    /// <summary>Sent once.</summary>
    public static readonly TextEntry DecisionOnce = new("approvals.once", "This can't be undone.");

    /// <summary>Decided already as asked.</summary>
    public static readonly TextEntry DecisionAsAsked = new("approvals.as.asked", "Already decided. Nothing to send.");

    /// <summary>Approved.</summary>
    public static readonly TextEntry DecisionApproved = new("approvals.approved", "Approved {who}'s request.");

    /// <summary>Denied.</summary>
    public static readonly TextEntry DecisionDenied = new("approvals.denied", "Denied {who}'s request.");

    /// <summary>Why the profile cannot be switched while a decision is open.</summary>
    public static readonly TextEntry ProfilesBusyDecision = new("profiles.busy.decision", "An approval is open on the Approvals page. Send or close it first.");

    /// <summary>Why a profile cannot be switched while a hunt's record is open.</summary>
    public static readonly TextEntry ProfilesBusyRecord = new("profiles.busy.record", "A Jira comment is open on the Hunting page. Send or close it first.");

    /// <summary>A profile switch refused while devices are being watched.</summary>
    public static readonly TextEntry ProfilesBusyWatch = new("profiles.busy.watch", "A watch is running on the Device checks page. Stop it first.");

    /// <summary>A decision on several requests, as a heading: approving.</summary>
    public static readonly TextEntry DecisionApproveManyTitle = new("approvals.approve.many.title", "Approve {count} request", "Approve {count} requests");

    /// <summary>A decision on several requests, as a heading: denying.</summary>
    public static readonly TextEntry DecisionDenyManyTitle = new("approvals.deny.many.title", "Deny {count} request", "Deny {count} requests");

    /// <summary>The send button of a decision on several: approving.</summary>
    public static readonly TextEntry DecisionApproveMany = new("approvals.approve.many", "Approve {count}", "Approve {count}");

    /// <summary>The send button of a decision on several: denying.</summary>
    public static readonly TextEntry DecisionDenyMany = new("approvals.deny.many", "Deny {count}", "Deny {count}");

    /// <summary>A request of several that will be approved.</summary>
    public static readonly TextEntry DecisionLineApprove = new("approvals.line.approve", "Will be approved");

    /// <summary>A request of several that will be denied.</summary>
    public static readonly TextEntry DecisionLineDeny = new("approvals.line.deny", "Will be denied");

    /// <summary>A request of several, approved.</summary>
    public static readonly TextEntry DecisionLineApproved = new("approvals.line.approved", "Approved");

    /// <summary>A request of several, denied.</summary>
    public static readonly TextEntry DecisionLineDenied = new("approvals.line.denied", "Denied");

    /// <summary>A request of several that PIM rejected, with no message of its own.</summary>
    public static readonly TextEntry DecisionLineRefused = new("approvals.line.refused", "Failed");

    /// <summary>A request of several not sent, since one before it was refused.</summary>
    public static readonly TextEntry DecisionLineNotSent = new("approvals.line.not.sent", "Not sent: an earlier request failed");

    /// <summary>A plan on several that is ready: approving.</summary>
    public static readonly TextEntry DecisionManyWillApprove = new("approvals.many.will.approve", "Ready to approve {count} request.", "Ready to approve {count} requests, one at a time.");

    /// <summary>A plan on several that is ready: denying.</summary>
    public static readonly TextEntry DecisionManyWillDeny = new("approvals.many.will.deny", "Ready to deny {count} request.", "Ready to deny {count} requests, one at a time.");

    /// <summary>What happens if one is refused.</summary>
    public static readonly TextEntry DecisionManyOnce = new("approvals.many.once", "If a request fails, the rest aren't sent. This can't be undone.");

    /// <summary>A plan on several where a request cannot be read.</summary>
    public static readonly TextEntry DecisionManyProblems = new("approvals.many.problems", "Couldn't load the approval for a request. Nothing has been sent.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionManyProblemsHint = new("approvals.many.problems.hint", "Leave it out to continue with the rest, or close and try again later.");

    /// <summary>A plan on several with more to send than the most at once.</summary>
    public static readonly TextEntry DecisionManyTooMany = new("approvals.many.too.many", "{count} requests to send, but the maximum is {most}. Leave some out.");

    /// <summary>A plan on several with nothing to send.</summary>
    public static readonly TextEntry DecisionManyNothing = new("approvals.many.nothing", "None of these requests is pending your approval. Nothing to send.");

    /// <summary>A decision on several, all approved.</summary>
    public static readonly TextEntry DecisionManyApproved = new("approvals.many.approved", "Approved {count} request.", "Approved {count} requests.");

    /// <summary>A decision on several, all denied.</summary>
    public static readonly TextEntry DecisionManyDenied = new("approvals.many.denied", "Denied {count} request.", "Denied {count} requests.");

    /// <summary>A decision on several where PIM refused one.</summary>
    public static readonly TextEntry DecisionManyRefused = new("approvals.many.refused", "{sent} of {count} sent before a request failed. The rest weren't sent.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionManyRefusedHint = new("approvals.many.refused.hint", "See each request for its status. The list has been refreshed: select any still pending to try again.");

    /// <summary>How many are ticked.</summary>
    public static readonly TextEntry ApprovalsSelected = new("approvals.selected", "{count} selected");

    /// <summary>The ticked bar's approve button.</summary>
    public static readonly TextEntry ApprovalsApproveTicked = new("approvals.approve.ticked", "Approve {count}...", "Approve {count}...");

    /// <summary>The ticked bar's deny button.</summary>
    public static readonly TextEntry ApprovalsDenyTicked = new("approvals.deny.ticked", "Deny {count}...", "Deny {count}...");

    /// <summary>A row's tick box, read aloud.</summary>
    public static readonly TextEntry ApprovalsTick = new("approvals.tick", "Select to approve or deny this request with others");
}
