using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The triage overlay's title for one incident.</summary>
    public static readonly TextEntry TriageTitle = new("triage.title", "Change incident {id}: {title}");

    /// <summary>The triage overlay's title for several.</summary>
    public static readonly TextEntry TriageTitleMany = new("triage.title.many", "Change {count} incidents");

    /// <summary>The button on an incident's details.</summary>
    public static readonly TextEntry TriageChange = new("triage.change", "Change");

    /// <summary>The button for the ticked incidents.</summary>
    public static readonly TextEntry TriageChangeTicked = new("triage.change.ticked", "Change {count} ticked", "Change {count} ticked");

    /// <summary>Why the profile cannot be switched while incidents are being changed.</summary>
    public static readonly TextEntry ProfilesBusyTriage = new("profiles.busy.triage", "A change to incidents is open on the Incidents page: send it or close it first.");

    /// <summary>A row's tick box.</summary>
    public static readonly TextEntry TriageTick = new("triage.tick", "Tick to change with others");

    /// <summary>The selection bar's note.</summary>
    public static readonly TextEntry TriageTickedNote = new("triage.ticked.note", "One change to every incident ticked, each read first.");

    /// <summary>The owner label.</summary>
    public static readonly TextEntry TriageOwner = new("triage.owner", "Owner", kind: TextKind.Label);

    /// <summary>The status label.</summary>
    public static readonly TextEntry TriageStatus = new("triage.status", "Status", kind: TextKind.Label);

    /// <summary>The classification label.</summary>
    public static readonly TextEntry TriageClassification = new("triage.classification", "Classification", kind: TextKind.Label);

    /// <summary>The determination label.</summary>
    public static readonly TextEntry TriageDetermination = new("triage.determination", "Determination", kind: TextKind.Label);

    /// <summary>The resolving comment's label.</summary>
    public static readonly TextEntry TriageResolving = new("triage.resolving", "Why it was resolved", kind: TextKind.Label);

    /// <summary>The tags label.</summary>
    public static readonly TextEntry TriageTags = new("triage.tags", "Tags", kind: TextKind.Label);

    /// <summary>The comment label.</summary>
    public static readonly TextEntry TriageComment = new("triage.comment", "Comment", kind: TextKind.Label);

    /// <summary>The choice that leaves a field as it is.</summary>
    public static readonly TextEntry TriageLeave = new("triage.leave", "Leave as it is");

    /// <summary>The owner choice for whoever is signed in.</summary>
    public static readonly TextEntry TriageMe = new("triage.me", "Me");

    /// <summary>The owner choice for nobody.</summary>
    public static readonly TextEntry TriageNobody = new("triage.nobody", "Nobody");

    /// <summary>The owner choice for someone named.</summary>
    public static readonly TextEntry TriageNamed = new("triage.named", "Someone else");

    /// <summary>The owner name box's hint.</summary>
    public static readonly TextEntry TriageOwnerHint = new("triage.owner.hint", "Their sign-in name");

    /// <summary>Someone else chosen, with no name.</summary>
    public static readonly TextEntry TriageOwnerMissing = new("triage.owner.missing", "Give the owner's sign-in name, or choose another owner.");

    /// <summary>The add tags box's hint.</summary>
    public static readonly TextEntry TriageAddHint = new("triage.add.hint", "Tags to add, with commas between");

    /// <summary>The take away tags box's hint.</summary>
    public static readonly TextEntry TriageRemoveHint = new("triage.remove.hint", "Tags to take away");

    /// <summary>The comment box's hint.</summary>
    public static readonly TextEntry TriageCommentHint = new("triage.comment.hint", "Added to each incident, unless it has one that says the same");

    /// <summary>The review button.</summary>
    public static readonly TextEntry TriageReview = new("triage.review", "Review");

    /// <summary>The send button.</summary>
    public static readonly TextEntry TriageSend = new("triage.send", "Send {count} change", "Send {count} changes");

    /// <summary>While reading.</summary>
    public static readonly TextEntry TriageBusy = new("triage.busy", "Reading each incident...");

    /// <summary>While sending.</summary>
    public static readonly TextEntry TriageSending = new("triage.sending", "Sending...");

    /// <summary>Back from the plan to the form.</summary>
    public static readonly TextEntry TriageBack = new("triage.back", "Back");

    /// <summary>A plan's line: a new status.</summary>
    public static readonly TextEntry TriageToStatus = new("triage.to.status", "status to {status}");

    /// <summary>A plan's line: a new owner.</summary>
    public static readonly TextEntry TriageToOwner = new("triage.to.owner", "owner to {owner}");

    /// <summary>A plan's line: nobody owns it.</summary>
    public static readonly TextEntry TriageToNobody = new("triage.to.nobody", "no owner");

    /// <summary>A plan's line: what it was.</summary>
    public static readonly TextEntry TriageToVerdict = new("triage.to.verdict", "{classification}: {determination}");

    /// <summary>A plan's line: why it was resolved.</summary>
    public static readonly TextEntry TriageToReason = new("triage.to.reason", "why it was resolved");

    /// <summary>A plan's line: its tags, whole.</summary>
    public static readonly TextEntry TriageToTags = new("triage.to.tags", "tags {tags}");

    /// <summary>A plan's line: no tags left.</summary>
    public static readonly TextEntry TriageToNoTags = new("triage.to.no.tags", "no tags");

    /// <summary>A plan's line: a comment.</summary>
    public static readonly TextEntry TriageToComment = new("triage.to.comment", "a comment");

    /// <summary>A plan's line: already as asked.</summary>
    public static readonly TextEntry TriageAsAsked = new("triage.as.asked", "Already as asked: nothing to change.");

    /// <summary>A plan's line: left out.</summary>
    public static readonly TextEntry TriageLeftOut = new("triage.left.out", "Left out.");

    /// <summary>A line once sent.</summary>
    public static readonly TextEntry TriageChanged = new("triage.changed", "Changed.");

    /// <summary>A line not sent, after a refusal.</summary>
    public static readonly TextEntry TriageNotSent = new("triage.not.sent", "Not sent: an earlier change was refused.");

    /// <summary>The plan, ready.</summary>
    public static readonly TextEntry TriageWill = new("triage.will", "{count} change to send.", "{count} changes to send.");

    /// <summary>How the plan is sent.</summary>
    public static readonly TextEntry TriageOnce = new("triage.once", "A comment is a change of its own. Each is sent once, and never again if no answer comes back; the queue is read again afterwards.");

    /// <summary>Some incidents could not be read.</summary>
    public static readonly TextEntry TriageProblems = new("triage.problems", "Some incidents could not be read.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TriageProblemsHint = new("triage.problems.hint", "Leave them out to send the rest.");

    /// <summary>More than are sent at once.</summary>
    public static readonly TextEntry TriageTooMany = new("triage.too.many", "That is {count} changes, more than the {most} sent at once. Leave some out.");

    /// <summary>Everything is as asked.</summary>
    public static readonly TextEntry TriageNothing = new("triage.nothing", "Nothing to send: every incident is already as asked.");

    /// <summary>All sent.</summary>
    public static readonly TextEntry TriageSent = new("triage.sent", "Sent {count} change.", "Sent {count} changes.");

    /// <summary>One refused.</summary>
    public static readonly TextEntry TriageRefused = new("triage.refused", "{sent} of {count} changes sent: one was refused, so the rest were not tried.");

    /// <summary>What to do about a refusal.</summary>
    public static readonly TextEntry TriageRefusedHint = new("triage.refused.hint", "See why on the incident, put it right, and review again: what was sent is left alone.");
}
