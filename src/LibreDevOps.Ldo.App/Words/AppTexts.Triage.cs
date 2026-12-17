using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The triage overlay's title for one incident.</summary>
    public static readonly TextEntry TriageTitle = new("triage.title", "Manage incident {id}: {title}");

    /// <summary>The triage overlay's title for several.</summary>
    public static readonly TextEntry TriageTitleMany = new("triage.title.many", "Manage {count} incidents");

    /// <summary>The button on an incident's details.</summary>
    public static readonly TextEntry TriageChange = new("triage.change", "Manage incident...");

    /// <summary>The button for the ticked incidents.</summary>
    public static readonly TextEntry TriageChangeTicked = new("triage.change.ticked", "Manage {count} incident...", "Manage {count} incidents...");

    /// <summary>Why the profile cannot be switched while incidents are being changed.</summary>
    public static readonly TextEntry ProfilesBusyTriage = new("profiles.busy.triage", "An incident update is open on the Incidents page. Apply or close it first.");

    /// <summary>A row's tick box.</summary>
    public static readonly TextEntry TriageTick = new("triage.tick", "Select to update with other incidents");

    /// <summary>The selection bar's note.</summary>
    public static readonly TextEntry TriageTickedNote = new("triage.ticked.note", "Changes apply to every selected incident.");

    /// <summary>The owner label.</summary>
    public static readonly TextEntry TriageOwner = new("triage.owner", "Owner", kind: TextKind.Label);

    /// <summary>The status label.</summary>
    public static readonly TextEntry TriageStatus = new("triage.status", "Status", kind: TextKind.Label);

    /// <summary>The classification label.</summary>
    public static readonly TextEntry TriageClassification = new("triage.classification", "Classification", kind: TextKind.Label);

    /// <summary>The determination label.</summary>
    public static readonly TextEntry TriageDetermination = new("triage.determination", "Determination", kind: TextKind.Label);

    /// <summary>The resolving comment's label.</summary>
    public static readonly TextEntry TriageResolving = new("triage.resolving", "Resolving comment", kind: TextKind.Label);

    /// <summary>The tags label.</summary>
    public static readonly TextEntry TriageTags = new("triage.tags", "Tags", kind: TextKind.Label);

    /// <summary>The comment label.</summary>
    public static readonly TextEntry TriageComment = new("triage.comment", "Comment", kind: TextKind.Label);

    /// <summary>The choice that leaves a field as it is.</summary>
    public static readonly TextEntry TriageLeave = new("triage.leave", "No change");

    /// <summary>The owner choice for whoever is signed in.</summary>
    public static readonly TextEntry TriageMe = new("triage.me", "Me");

    /// <summary>The owner choice for nobody.</summary>
    public static readonly TextEntry TriageNobody = new("triage.nobody", "Unassigned");

    /// <summary>The owner choice for someone named.</summary>
    public static readonly TextEntry TriageNamed = new("triage.named", "Other user");

    /// <summary>The owner name box's hint.</summary>
    public static readonly TextEntry TriageOwnerHint = new("triage.owner.hint", "user@contoso.example");

    /// <summary>Someone else chosen, with no name.</summary>
    public static readonly TextEntry TriageOwnerMissing = new("triage.owner.missing", "Owner is required: enter a user name or choose another option.");

    /// <summary>The add tags box's hint.</summary>
    public static readonly TextEntry TriageAddHint = new("triage.add.hint", "Tags to add, comma-separated");

    /// <summary>The take away tags box's hint.</summary>
    public static readonly TextEntry TriageRemoveHint = new("triage.remove.hint", "Tags to remove, comma-separated");

    /// <summary>The comment box's hint.</summary>
    public static readonly TextEntry TriageCommentHint = new("triage.comment.hint", "Optional");

    /// <summary>The review button.</summary>
    public static readonly TextEntry TriageReview = new("triage.review", "Review");

    /// <summary>The send button.</summary>
    public static readonly TextEntry TriageSend = new("triage.send", "Apply {count} change", "Apply {count} changes");

    /// <summary>While reading.</summary>
    public static readonly TextEntry TriageBusy = new("triage.busy", "Loading incidents...");

    /// <summary>While sending.</summary>
    public static readonly TextEntry TriageSending = new("triage.sending", "Applying...");

    /// <summary>Back from the plan to the form.</summary>
    public static readonly TextEntry TriageBack = new("triage.back", "Back");

    /// <summary>A plan's line: a new status.</summary>
    public static readonly TextEntry TriageToStatus = new("triage.to.status", "Status: {status}");

    /// <summary>A plan's line: a new owner.</summary>
    public static readonly TextEntry TriageToOwner = new("triage.to.owner", "Owner: {owner}");

    /// <summary>A plan's line: nobody owns it.</summary>
    public static readonly TextEntry TriageToNobody = new("triage.to.nobody", "Owner: Unassigned");

    /// <summary>A plan's line: what it was.</summary>
    public static readonly TextEntry TriageToVerdict = new("triage.to.verdict", "Classification: {classification}, {determination}");

    /// <summary>A plan's line: why it was resolved.</summary>
    public static readonly TextEntry TriageToReason = new("triage.to.reason", "Resolving comment");

    /// <summary>A plan's line: its tags, whole.</summary>
    public static readonly TextEntry TriageToTags = new("triage.to.tags", "Tags: {tags}");

    /// <summary>A plan's line: no tags left.</summary>
    public static readonly TextEntry TriageToNoTags = new("triage.to.no.tags", "Tags: none");

    /// <summary>A plan's line: a comment.</summary>
    public static readonly TextEntry TriageToComment = new("triage.to.comment", "New comment");

    /// <summary>A plan's line: already as asked.</summary>
    public static readonly TextEntry TriageAsAsked = new("triage.as.asked", "No change needed.");

    /// <summary>A plan's line: left out.</summary>
    public static readonly TextEntry TriageLeftOut = new("triage.left.out", "Excluded.");

    /// <summary>A line once sent.</summary>
    public static readonly TextEntry TriageChanged = new("triage.changed", "Updated.");

    /// <summary>A line not sent, after a refusal.</summary>
    public static readonly TextEntry TriageNotSent = new("triage.not.sent", "Not sent: an earlier change was rejected.");

    /// <summary>The plan, ready.</summary>
    public static readonly TextEntry TriageWill = new("triage.will", "{count} change to apply.", "{count} changes to apply.");

    /// <summary>How the plan is sent.</summary>
    public static readonly TextEntry TriageOnce = new("triage.once", "Each change, including each comment, is sent once and isn't retried if the request times out. The queue refreshes afterwards.");

    /// <summary>Some incidents could not be read.</summary>
    public static readonly TextEntry TriageProblems = new("triage.problems", "Couldn't load some incidents.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TriageProblemsHint = new("triage.problems.hint", "Exclude them to apply the rest.");

    /// <summary>More than are sent at once.</summary>
    public static readonly TextEntry TriageTooMany = new("triage.too.many", "Too many changes ({count}). The limit is {most} at a time: exclude some.");

    /// <summary>Everything is as asked.</summary>
    public static readonly TextEntry TriageNothing = new("triage.nothing", "No changes needed: the selected incidents already match.");

    /// <summary>All sent.</summary>
    public static readonly TextEntry TriageSent = new("triage.sent", "Applied {count} change.", "Applied {count} changes.");

    /// <summary>One refused.</summary>
    public static readonly TextEntry TriageRefused = new("triage.refused", "Applied {sent} of {count} changes. One was rejected, so the rest weren't sent.");

    /// <summary>What to do about a refusal.</summary>
    public static readonly TextEntry TriageRefusedHint = new("triage.refused.hint", "Check the error on the incident, fix it and review again. Changes already applied are kept.");
}
