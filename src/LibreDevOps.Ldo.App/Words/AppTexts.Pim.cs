using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the PIM page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name in the list of pages.</summary>
    public static readonly TextEntry PimName = new("pim.name", "PIM");

    /// <summary>The prompt line above the page's title.</summary>
    public static readonly TextEntry PimPrompt = new("pim.prompt", "$ ldo pim list", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry PimTitle = new("pim.title", "Privileged Identity Management");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry PimIntro = new("pim.intro", "The roles you can activate, and the ones that are active now.");

    /// <summary>The hint inside the filter box.</summary>
    public static readonly TextEntry PimFilter = new("pim.filter", "Filter roles");

    /// <summary>The button that reads the roles again.</summary>
    public static readonly TextEntry PimRefresh = new("pim.refresh", "Refresh");

    /// <summary>Column heading: the role's name.</summary>
    public static readonly TextEntry PimColumnRole = new("pim.column.role", "role", kind: TextKind.Label);

    /// <summary>Column heading: what the role covers.</summary>
    public static readonly TextEntry PimColumnScope = new("pim.column.scope", "scope", kind: TextKind.Label);

    /// <summary>Column heading: active or eligible.</summary>
    public static readonly TextEntry PimColumnState = new("pim.column.state", "state", kind: TextKind.Label);

    /// <summary>Column heading: when an active role ends.</summary>
    public static readonly TextEntry PimColumnEnds = new("pim.column.ends", "ends", kind: TextKind.Label);

    /// <summary>A role that is active now.</summary>
    public static readonly TextEntry PimActive = new("pim.state.active", "Active");

    /// <summary>A role that can be activated.</summary>
    public static readonly TextEntry PimEligible = new("pim.state.eligible", "Eligible");

    /// <summary>The button that starts activating a role.</summary>
    public static readonly TextEntry PimActivate = new("pim.activate", "Activate");

    /// <summary>The button that starts deactivating a role.</summary>
    public static readonly TextEntry PimDeactivate = new("pim.deactivate", "Deactivate");

    /// <summary>The area's name: Entra ID directory roles.</summary>
    public static readonly TextEntry PimAreaEntra = new("pim.area.entra", "Entra");

    /// <summary>The area's name: Azure roles.</summary>
    public static readonly TextEntry PimAreaAzure = new("pim.area.azure", "Azure");

    /// <summary>The area's name: groups.</summary>
    public static readonly TextEntry PimAreaGroups = new("pim.area.groups", "Groups");

    /// <summary>The Eligible tab, with its count, or two dots while reading, or a dash when nothing could be read.</summary>
    public static readonly TextEntry PimTabEligible = new("pim.tab.eligible", "Eligible {count}");

    /// <summary>The Active tab, with its count.</summary>
    public static readonly TextEntry PimTabActive = new("pim.tab.active", "Active {count}");

    /// <summary>The Pending tab, with its count.</summary>
    public static readonly TextEntry PimTabPending = new("pim.tab.pending", "Pending {count}");

    /// <summary>The tabs' tooltip when an area could not be read.</summary>
    public static readonly TextEntry PimTabUncounted = new("pim.tab.uncounted", "Not counting {areas}, which could not be read");

    /// <summary>Two areas named together.</summary>
    public static readonly TextEntry PimAreasTwo = new("pim.areas.two", "{first} and {second}");

    /// <summary>The check that keeps roles with no end date, on the Active tab.</summary>
    public static readonly TextEntry PimPermanent = new("pim.permanent", "Permanent only");

    /// <summary>What Permanent only does.</summary>
    public static readonly TextEntry PimPermanentHint = new("pim.permanent.hint", "Only standing access: roles with no end date");

    /// <summary>What the Eligible tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownEligible = new("pim.shown.eligible", "{shown} of {count} eligible roles shown");

    /// <summary>What the Active tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownActive = new("pim.shown.active", "{shown} of {count} active roles shown");

    /// <summary>What the Pending tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownPending = new("pim.shown.pending", "{shown} of {count} pending requests shown");

    /// <summary>What an area's heading does when clicked.</summary>
    public static readonly TextEntry PimFoldTip = new("pim.fold.tip", "Fold this area's rows away, or open them again");

    /// <summary>The button that clears the filter, the area chips and Permanent only.</summary>
    public static readonly TextEntry PimClearFilters = new("pim.clear.filters", "Clear filters");

    /// <summary>When an active role ends: a time left of an hour or more.</summary>
    public static readonly TextEntry PimEndsInHours = new("pim.ends.hours", "in {hours} h {minutes} min");

    /// <summary>When an active role ends: a time left of under an hour.</summary>
    public static readonly TextEntry PimEndsInMinutes = new("pim.ends.minutes", "in {minutes} min");

    /// <summary>The ends column for a role that is not active.</summary>
    public static readonly TextEntry PimEndsNever = new("pim.ends.never", "not active");

    /// <summary>A role whose activation waits for approval.</summary>
    public static readonly TextEntry PimWaiting = new("pim.state.waiting", "Waiting for approval");

    /// <summary>An Entra role's scope when it is the whole directory.</summary>
    public static readonly TextEntry PimScopeDirectory = new("pim.scope.directory", "Directory");

    /// <summary>A role held outright, not activated.</summary>
    public static readonly TextEntry PimAssigned = new("pim.state.assigned", "Assigned");

    /// <summary>When a role held without an end ends.</summary>
    public static readonly TextEntry PimEndsNoEnd = new("pim.ends.no.end", "no end");

    /// <summary>A group's member access.</summary>
    public static readonly TextEntry PimAccessMember = new("pim.access.member", "Member");

    /// <summary>A group's owner access.</summary>
    public static readonly TextEntry PimAccessOwner = new("pim.access.owner", "Owner");

    /// <summary>Shown while the roles are read.</summary>
    public static readonly TextEntry PimLoading = new("pim.loading", "Reading your roles");

    /// <summary>An area that could not be read.</summary>
    public static readonly TextEntry PimWarning = new("pim.warning", "{area} could not be read: {problem}");

    /// <summary>The request panel's title for an activation.</summary>
    public static readonly TextEntry PimRequestActivate = new("pim.request.activate", "Activate {role}");

    /// <summary>The request panel's title for a deactivation.</summary>
    public static readonly TextEntry PimRequestDeactivate = new("pim.request.deactivate", "Deactivate {role}");

    /// <summary>Where the role in the request panel is held.</summary>
    public static readonly TextEntry PimRequestOn = new("pim.request.on", "on {scope}");

    /// <summary>The reason field's label.</summary>
    public static readonly TextEntry PimFieldReason = new("pim.field.reason", "Reason");

    /// <summary>The hint inside the reason field.</summary>
    public static readonly TextEntry PimFieldReasonHint = new("pim.field.reason.hint", "What you need it for. PIM keeps it, and approvers see it.");

    /// <summary>The duration field's label.</summary>
    public static readonly TextEntry PimFieldDuration = new("pim.field.duration", "For how long");

    /// <summary>The hint inside the duration field.</summary>
    public static readonly TextEntry PimFieldDurationHint = new("pim.field.duration.hint", "The longest it allows");

    /// <summary>The ticket field's label.</summary>
    public static readonly TextEntry PimFieldTicket = new("pim.field.ticket", "Ticket");

    /// <summary>The hint inside the ticket field.</summary>
    public static readonly TextEntry PimFieldTicketHint = new("pim.field.ticket.hint", "If the role wants one");

    /// <summary>The ticket system field's label.</summary>
    public static readonly TextEntry PimFieldSystem = new("pim.field.system", "Ticket system");

    /// <summary>The hint inside the ticket system field.</summary>
    public static readonly TextEntry PimFieldSystemHint = new("pim.field.system.hint", "Optional");

    /// <summary>The button that plans the change.</summary>
    public static readonly TextEntry PimReview = new("pim.review", "Review");

    /// <summary>The button that sends a planned change.</summary>
    public static readonly TextEntry PimSend = new("pim.send", "Send");

    /// <summary>The button that closes the request panel.</summary>
    public static readonly TextEntry PimClose = new("pim.close", "Close");

    /// <summary>Shown while a change is planned.</summary>
    public static readonly TextEntry PimReading = new("pim.reading", "Reading what the change needs");

    /// <summary>Shown while a change is sent.</summary>
    public static readonly TextEntry PimSending = new("pim.sending", "Sending");

    /// <summary>What the panel says before anything is sent.</summary>
    public static readonly TextEntry PimSentOnce = new("pim.sent.once", "Nothing has been sent yet. Each request is sent once, and never again after a timeout or a server error.");

    /// <summary>What the panel says once the request was sent.</summary>
    public static readonly TextEntry PimSentDone = new("pim.sent.done", "Sent once. Your roles have been read again.");

    /// <summary>How many roles a plan changes.</summary>
    public static readonly TextEntry PimPlanCount = new("pim.plan.count", "{count} to change, {already} as asked already");

    /// <summary>A plan too old to send.</summary>
    public static readonly TextEntry PimPlanStale = new("pim.plan.stale", "This plan is more than five minutes old. Review it again before sending.");

    /// <summary>A planned activation.</summary>
    public static readonly TextEntry PimLineActivate = new("pim.line.activate", "Activate for {duration}");

    /// <summary>A planned activation for the role's longest.</summary>
    public static readonly TextEntry PimLineActivateLongest = new("pim.line.activate.longest", "Activate for {duration}, the longest it allows");

    /// <summary>A planned deactivation.</summary>
    public static readonly TextEntry PimLineDeactivate = new("pim.line.deactivate", "Deactivate");

    /// <summary>An activation of a role active already.</summary>
    public static readonly TextEntry PimLineActiveAlready = new("pim.line.active.already", "Active already: nothing to send");

    /// <summary>A deactivation of a role not active.</summary>
    public static readonly TextEntry PimLineInactiveAlready = new("pim.line.inactive.already", "Not active: nothing to send");

    /// <summary>A role whose activation waits already.</summary>
    public static readonly TextEntry PimLineWaiting = new("pim.line.waiting", "Waiting for approval already: left alone");

    /// <summary>A role held outright.</summary>
    public static readonly TextEntry PimLineAssigned = new("pim.line.assigned", "Assigned outright, not activated: left alone");

    /// <summary>A role activated too recently to deactivate.</summary>
    public static readonly TextEntry PimLineTooSoon = new("pim.line.too.soon", "Activated less than five minutes ago: left alone");

    /// <summary>A change PIM made.</summary>
    public static readonly TextEntry PimResultChanged = new("pim.result.changed", "Done");

    /// <summary>A change waiting for approval.</summary>
    public static readonly TextEntry PimResultWaiting = new("pim.result.waiting", "Sent: waiting for approval");

    /// <summary>A change taken whose answer could not be read.</summary>
    public static readonly TextEntry PimResultUnread = new("pim.result.unread", "Sent and taken, but its answer could not be read");

    /// <summary>A change that failed.</summary>
    public static readonly TextEntry PimResultFailed = new("pim.result.failed", "Failed");

    /// <summary>A change not sent after a failure.</summary>
    public static readonly TextEntry PimResultNotAttempted = new("pim.result.not.attempted", "Not sent: an earlier request failed");

    /// <summary>A change not sent after a stop.</summary>
    public static readonly TextEntry PimResultStopped = new("pim.result.stopped", "Not sent: stopped");

    /// <summary>What PIM answered.</summary>
    public static readonly TextEntry PimResultStatus = new("pim.result.status", "PIM answered {status}");

    /// <summary>The note in the corner for each role a request was sent for.</summary>
    public static readonly TextEntry PimToast = new("pim.toast", "{role}: {result}");

    /// <summary>The kind of role, under its name in the details panel.</summary>
    public static readonly TextEntry PimDetailsKindAzure = new("pim.details.kind.azure", "Azure role");

    /// <summary>A label in the details panel: Entra role.</summary>
    public static readonly TextEntry PimDetailsKindEntra = new("pim.details.kind.entra", "Entra role");

    /// <summary>A label in the details panel: PIM for Groups.</summary>
    public static readonly TextEntry PimDetailsKindGroups = new("pim.details.kind.groups", "PIM for Groups");

    /// <summary>The details panel's heading over the role's facts.</summary>
    public static readonly TextEntry PimDetailsRole = new("pim.details.role", "role");

    /// <summary>The details panel's heading over a pending request's facts.</summary>
    public static readonly TextEntry PimDetailsRequest = new("pim.details.request", "request");

    /// <summary>The details panel's heading over the role's PIM settings.</summary>
    public static readonly TextEntry PimDetailsSettings = new("pim.details.settings", "settings");

    /// <summary>A label in the details panel.</summary>
    public static readonly TextEntry PimDetailsScope = new("pim.details.scope", "Scope");

    /// <summary>A label in the details panel: Scope id.</summary>
    public static readonly TextEntry PimDetailsScopeId = new("pim.details.scope.id", "Scope id");

    /// <summary>A label in the details panel: Membership.</summary>
    public static readonly TextEntry PimDetailsMembership = new("pim.details.membership", "Membership");

    /// <summary>A label in the details panel: Eligible from.</summary>
    public static readonly TextEntry PimDetailsEligibleFrom = new("pim.details.eligible.from", "Eligible from");

    /// <summary>A label in the details panel: Eligible until.</summary>
    public static readonly TextEntry PimDetailsEligibleUntil = new("pim.details.eligible.until", "Eligible until");

    /// <summary>A label in the details panel: Active since.</summary>
    public static readonly TextEntry PimDetailsActiveSince = new("pim.details.active.since", "Active since");

    /// <summary>A label in the details panel: Active until.</summary>
    public static readonly TextEntry PimDetailsActiveUntil = new("pim.details.active.until", "Active until");

    /// <summary>A time that nothing ends.</summary>
    public static readonly TextEntry PimDetailsNoEnd = new("pim.details.no.end", "No end date");

    /// <summary>A label in the details panel: Longest activation.</summary>
    public static readonly TextEntry PimDetailsLongest = new("pim.details.longest", "Longest activation");

    /// <summary>A label in the details panel: Needs MFA.</summary>
    public static readonly TextEntry PimDetailsMfa = new("pim.details.mfa", "Needs MFA");

    /// <summary>A label in the details panel: Needs a reason.</summary>
    public static readonly TextEntry PimDetailsReason = new("pim.details.reason", "Needs a reason");

    /// <summary>A label in the details panel: Needs a ticket.</summary>
    public static readonly TextEntry PimDetailsTicket = new("pim.details.ticket", "Needs a ticket");

    /// <summary>A label in the details panel: Needs approval.</summary>
    public static readonly TextEntry PimDetailsApproval = new("pim.details.approval", "Needs approval");

    /// <summary>A label in the details panel: Approvers.</summary>
    public static readonly TextEntry PimDetailsApprovers = new("pim.details.approvers", "Approvers");

    /// <summary>A label in the details panel: Authentication context.</summary>
    public static readonly TextEntry PimDetailsContext = new("pim.details.context", "Authentication context");

    /// <summary>A label in the details panel: Eligible assignments.</summary>
    public static readonly TextEntry PimDetailsEligibleExpiry = new("pim.details.eligible.expiry", "Eligible assignments");

    /// <summary>A label in the details panel: Active assignments.</summary>
    public static readonly TextEntry PimDetailsActiveExpiry = new("pim.details.active.expiry", "Active assignments");

    /// <summary>A setting that is on.</summary>
    public static readonly TextEntry PimDetailsYes = new("pim.details.yes", "yes");

    /// <summary>A setting that is off.</summary>
    public static readonly TextEntry PimDetailsNo = new("pim.details.no", "no");

    /// <summary>A label in the details panel: Role.</summary>
    public static readonly TextEntry PimDetailsRoleName = new("pim.details.role.name", "Role");

    /// <summary>A label in the details panel: Action.</summary>
    public static readonly TextEntry PimDetailsAction = new("pim.details.action", "Action");

    /// <summary>A label in the details panel: Status.</summary>
    public static readonly TextEntry PimDetailsStatus = new("pim.details.status", "Status");

    /// <summary>A label in the details panel: Asked.</summary>
    public static readonly TextEntry PimDetailsAsked = new("pim.details.asked", "Asked");

    /// <summary>A label in the details panel: For.</summary>
    public static readonly TextEntry PimDetailsFor = new("pim.details.for", "For");

    /// <summary>A label in the details panel: Starts.</summary>
    public static readonly TextEntry PimDetailsStarts = new("pim.details.starts", "Starts");

    /// <summary>A label in the details panel: Ends.</summary>
    public static readonly TextEntry PimDetailsEnds = new("pim.details.ends", "Ends");

    /// <summary>A label in the details panel: Reason.</summary>
    public static readonly TextEntry PimDetailsReasonGiven = new("pim.details.reason.given", "Reason");

    /// <summary>A label in the details panel: Ticket.</summary>
    public static readonly TextEntry PimDetailsTicketGiven = new("pim.details.ticket.given", "Ticket");

    /// <summary>A label in the details panel: Request id.</summary>
    public static readonly TextEntry PimDetailsRequestId = new("pim.details.request.id", "Request id");

    /// <summary>Under an Entra role at an administrative unit: PIM keeps one policy for the directory.</summary>
    public static readonly TextEntry PimDetailsDirectory = new("pim.details.directory", "Settings are those of the whole directory.");

    /// <summary>While a role's settings are read.</summary>
    public static readonly TextEntry PimDetailsReading = new("pim.details.reading", "Reading settings...");

    /// <summary>When a role's settings could not be read.</summary>
    public static readonly TextEntry PimDetailsUnread = new("pim.details.unread", "Settings could not be read: {problem}");

    /// <summary>A label in the details panel: Try again.</summary>
    public static readonly TextEntry PimDetailsTryAgain = new("pim.details.try.again", "Try again");

    /// <summary>A label in the details panel: Copy role name.</summary>
    public static readonly TextEntry PimDetailsCopyName = new("pim.details.copy.name", "Copy role name");

    /// <summary>A label in the details panel: Copy as JSON.</summary>
    public static readonly TextEntry PimDetailsCopyJson = new("pim.details.copy.json", "Copy as JSON");

    /// <summary>Shows the record as the service sent it.</summary>
    public static readonly TextEntry PimDetailsShowRaw = new("pim.details.show.raw", "Show raw");

    /// <summary>What a screen reader calls the box holding the record as the service sent it.</summary>
    public static readonly TextEntry PimDetailsRaw = new("pim.details.raw", "The record as the service sent it");

    /// <summary>A label in the details panel: Copied..</summary>
    public static readonly TextEntry PimDetailsCopied = new("pim.details.copied", "Copied.");

    /// <summary>A label in the details panel: Not copied: another program has the clipboard..</summary>
    public static readonly TextEntry PimDetailsCopyFailed = new("pim.details.copy.failed", "The clipboard was busy. Try again.");

    /// <summary>The name a screen reader gives the panel's close button.</summary>
    public static readonly TextEntry PimDetailsClose = new("pim.details.close", "Close the details");

    /// <summary>A request's title, activating more than one role.</summary>
    public static readonly TextEntry PimRequestActivateMany = new("pim.request.activate.many", "Activate {count} role", "Activate {count} roles");

    /// <summary>A request's title, deactivating more than one role.</summary>
    public static readonly TextEntry PimRequestDeactivateMany = new("pim.request.deactivate.many", "Deactivate {count} role", "Deactivate {count} roles");

    /// <summary>The roles of a request, when there are more than are named.</summary>
    public static readonly TextEntry PimRequestMore = new("pim.request.more", "{names} and {count} more");

    /// <summary>The send button once a plan would activate roles.</summary>
    public static readonly TextEntry PimSendActivate = new("pim.send.activate", "Activate {count} role", "Activate {count} roles");

    /// <summary>The send button once a plan would deactivate roles.</summary>
    public static readonly TextEntry PimSendDeactivate = new("pim.send.deactivate", "Deactivate {count} role", "Deactivate {count} roles");

    /// <summary>Why nothing can be sent: more than one go allows.</summary>
    public static readonly TextEntry PimPlanTooMany = new("pim.plan.too.many", "{count} roles would change, and the most in one go is {most}. Leave {over} out.");

    /// <summary>Why nothing can be sent: a role could not be planned.</summary>
    public static readonly TextEntry PimPlanProblems = new("pim.plan.problems", "{count} role cannot be planned. Leave it out to send the rest.", "{count} roles cannot be planned. Leave them out to send the rest.");

    /// <summary>Why nothing can be sent: nothing would change.</summary>
    public static readonly TextEntry PimPlanNothing = new("pim.plan.nothing", "Nothing to send: every role is as asked already, left alone or left out.");

    /// <summary>A plan line taken out of the plan.</summary>
    public static readonly TextEntry PimLineLeftOut = new("pim.line.left.out", "Left out: not sent this time");

    /// <summary>The button that takes a role out of the plan.</summary>
    public static readonly TextEntry PimLeaveOut = new("pim.leave.out", "Leave out");

    /// <summary>The button that puts a role back in the plan.</summary>
    public static readonly TextEntry PimPutBack = new("pim.put.back", "Put back");

    /// <summary>How many roles are ticked.</summary>
    public static readonly TextEntry PimSelected = new("pim.selected", "{count} selected");

    /// <summary>The selection bar's button on the Eligible tab.</summary>
    public static readonly TextEntry PimTickedActivate = new("pim.ticked.activate", "Activate {count} role...", "Activate {count} roles...");

    /// <summary>The selection bar's button on the Active tab.</summary>
    public static readonly TextEntry PimTickedDeactivate = new("pim.ticked.deactivate", "Deactivate {count} role...", "Deactivate {count} roles...");

    /// <summary>The button that unticks every role.</summary>
    public static readonly TextEntry PimClearSelection = new("pim.clear.selection", "Clear selection");

    /// <summary>What a row's tick box is for, as a screen reader says it.</summary>
    public static readonly TextEntry PimTick = new("pim.tick", "Choose this role, to ask for it with others in one request");

    /// <summary>Said once the ticked roles are copied.</summary>
    public static readonly TextEntry PimCopiedRows = new("pim.copied.rows", "Copied {count} role as tab-separated text.", "Copied {count} roles as tab-separated text.");

    /// <summary>Said when the clipboard was busy.</summary>
    public static readonly TextEntry PimCopyRowsFailed = new("pim.copy.rows.failed", "The clipboard was busy, so the roles were not copied. Try again.");

    /// <summary>A note that an activated role ends soon.</summary>
    public static readonly TextEntry PimEndingSoon = new("pim.ending.soon", "{role} in {area} ends at {time}, in {minutes} min. Activate it again on the PIM page if you still need it.");

    /// <summary>A note that an activated role has ended.</summary>
    public static readonly TextEntry PimEnded = new("pim.ended", "{role} in {area} ended at {time}.");

    /// <summary>The PIM page's mark while one role ends soon.</summary>
    public static readonly TextEntry PimEndingMark = new("pim.ending.mark", "{role} ends at {time}");

    /// <summary>The PIM page's mark while several roles end soon.</summary>
    public static readonly TextEntry PimEndingMarkMany = new("pim.ending.mark.many", "{count} of your roles end by {time}");
}
