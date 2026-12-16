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

    /// <summary>The approve button.</summary>
    public static readonly TextEntry DecisionApprove = new("approvals.approve", "Approve");

    /// <summary>The deny button.</summary>
    public static readonly TextEntry DecisionDeny = new("approvals.deny", "Deny");

    /// <summary>The heading of an approval.</summary>
    public static readonly TextEntry DecisionApproveTitle = new("approvals.approve.title", "Approve {who}'s request");

    /// <summary>The heading of a denial.</summary>
    public static readonly TextEntry DecisionDenyTitle = new("approvals.deny.title", "Deny {who}'s request");

    /// <summary>The reason's label.</summary>
    public static readonly TextEntry DecisionReason = new("approvals.reason", "Reason, recorded with your decision", kind: TextKind.Label);

    /// <summary>The review button.</summary>
    public static readonly TextEntry DecisionReview = new("approvals.review", "Review");

    /// <summary>The back button.</summary>
    public static readonly TextEntry DecisionBack = new("approvals.back", "Change the reason");

    /// <summary>The close button.</summary>
    public static readonly TextEntry DecisionClose = new("approvals.close", "Close");

    /// <summary>Reading the approval.</summary>
    public static readonly TextEntry DecisionReading = new("approvals.reading", "Reading the request's approval...");

    /// <summary>The plan, to approve.</summary>
    public static readonly TextEntry DecisionWillApprove = new("approvals.will.approve", "Your step of the approval waits on you: this approves {who}'s request.");

    /// <summary>The plan, to deny.</summary>
    public static readonly TextEntry DecisionWillDeny = new("approvals.will.deny", "Your step of the approval waits on you: this denies {who}'s request.");

    /// <summary>Sent once.</summary>
    public static readonly TextEntry DecisionOnce = new("approvals.once", "It is sent once, and cannot be taken back here.");

    /// <summary>Decided already as asked.</summary>
    public static readonly TextEntry DecisionAsAsked = new("approvals.as.asked", "You decided it already, as asked: nothing is sent.");

    /// <summary>Approved.</summary>
    public static readonly TextEntry DecisionApproved = new("approvals.approved", "Approved {who}'s request.");

    /// <summary>Denied.</summary>
    public static readonly TextEntry DecisionDenied = new("approvals.denied", "Denied {who}'s request.");

    /// <summary>Why the profile cannot be switched while a decision is open.</summary>
    public static readonly TextEntry ProfilesBusyDecision = new("profiles.busy.decision", "A decision is open on the Approvals page: send it or close it first.");

    /// <summary>Why a profile cannot be switched while a hunt's record is open.</summary>
    public static readonly TextEntry ProfilesBusyRecord = new("profiles.busy.record", "A Jira record is open on the Hunting page: send it or close it first.");

    /// <summary>A profile switch refused while devices are being watched.</summary>
    public static readonly TextEntry ProfilesBusyWatch = new("profiles.busy.watch", "Devices are being watched on the Device checks page: stop watching first.");

    /// <summary>A decision on several requests, as a heading: approving.</summary>
    public static readonly TextEntry DecisionApproveManyTitle = new("approvals.approve.many.title", "Approve {count} request", "Approve {count} requests");

    /// <summary>A decision on several requests, as a heading: denying.</summary>
    public static readonly TextEntry DecisionDenyManyTitle = new("approvals.deny.many.title", "Deny {count} request", "Deny {count} requests");

    /// <summary>The send button of a decision on several: approving.</summary>
    public static readonly TextEntry DecisionApproveMany = new("approvals.approve.many", "Approve {count}", "Approve {count}");

    /// <summary>The send button of a decision on several: denying.</summary>
    public static readonly TextEntry DecisionDenyMany = new("approvals.deny.many", "Deny {count}", "Deny {count}");

    /// <summary>A request of several that will be approved.</summary>
    public static readonly TextEntry DecisionLineApprove = new("approvals.line.approve", "Your step waits on you: this approves it");

    /// <summary>A request of several that will be denied.</summary>
    public static readonly TextEntry DecisionLineDeny = new("approvals.line.deny", "Your step waits on you: this denies it");

    /// <summary>A request of several, approved.</summary>
    public static readonly TextEntry DecisionLineApproved = new("approvals.line.approved", "Approved");

    /// <summary>A request of several, denied.</summary>
    public static readonly TextEntry DecisionLineDenied = new("approvals.line.denied", "Denied");

    /// <summary>A request of several that PIM refused, with no words of its own.</summary>
    public static readonly TextEntry DecisionLineRefused = new("approvals.line.refused", "Refused");

    /// <summary>A request of several not sent, since one before it was refused.</summary>
    public static readonly TextEntry DecisionLineNotSent = new("approvals.line.not.sent", "Not sent: one before it was refused");

    /// <summary>A plan on several that is ready: approving.</summary>
    public static readonly TextEntry DecisionManyWillApprove = new("approvals.many.will.approve", "This approves {count} request, sent once.", "This approves {count} requests, one at a time, each sent once.");

    /// <summary>A plan on several that is ready: denying.</summary>
    public static readonly TextEntry DecisionManyWillDeny = new("approvals.many.will.deny", "This denies {count} request, sent once.", "This denies {count} requests, one at a time, each sent once.");

    /// <summary>What happens if one is refused.</summary>
    public static readonly TextEntry DecisionManyOnce = new("approvals.many.once", "If PIM refuses one, the rest are not sent. Nothing sent can be taken back here.");

    /// <summary>A plan on several where a request cannot be read.</summary>
    public static readonly TextEntry DecisionManyProblems = new("approvals.many.problems", "A request's approval could not be read, so nothing is sent yet.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionManyProblemsHint = new("approvals.many.problems.hint", "Leave it out to decide the rest, or close this and try again later.");

    /// <summary>A plan on several with more to send than the most at once.</summary>
    public static readonly TextEntry DecisionManyTooMany = new("approvals.many.too.many", "That is {count} to send, more than the {most} sent at once: leave some out.");

    /// <summary>A plan on several with nothing to send.</summary>
    public static readonly TextEntry DecisionManyNothing = new("approvals.many.nothing", "None of these waits on you now: nothing is sent.");

    /// <summary>A decision on several, all approved.</summary>
    public static readonly TextEntry DecisionManyApproved = new("approvals.many.approved", "Approved {count} request.", "Approved {count} requests.");

    /// <summary>A decision on several, all denied.</summary>
    public static readonly TextEntry DecisionManyDenied = new("approvals.many.denied", "Denied {count} request.", "Denied {count} requests.");

    /// <summary>A decision on several where PIM refused one.</summary>
    public static readonly TextEntry DecisionManyRefused = new("approvals.many.refused", "{sent} of {count} sent before PIM refused one; the rest were not sent.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry DecisionManyRefusedHint = new("approvals.many.refused.hint", "Each request says what became of it. The page is read again, so what still waits can be ticked and decided again.");

    /// <summary>How many are ticked.</summary>
    public static readonly TextEntry ApprovalsSelected = new("approvals.selected", "{count} selected");

    /// <summary>The ticked bar's approve button.</summary>
    public static readonly TextEntry ApprovalsApproveTicked = new("approvals.approve.ticked", "Approve {count}...", "Approve {count}...");

    /// <summary>The ticked bar's deny button.</summary>
    public static readonly TextEntry ApprovalsDenyTicked = new("approvals.deny.ticked", "Deny {count}...", "Deny {count}...");

    /// <summary>A row's tick box, read aloud.</summary>
    public static readonly TextEntry ApprovalsTick = new("approvals.tick", "Choose this request, to decide it with others under one reason");
}
