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
    public static readonly TextEntry PimIntro = new("pim.intro", "Your eligible and active assignments for Entra roles, Azure resources and groups, and your pending requests. Select roles to activate or deactivate them.");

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
    public static readonly TextEntry PimTabUncounted = new("pim.tab.uncounted", "Excludes {areas}, which couldn't be loaded");

    /// <summary>Two areas named together.</summary>
    public static readonly TextEntry PimAreasTwo = new("pim.areas.two", "{first} and {second}");

    /// <summary>The check that keeps roles with no end date, on the Active tab.</summary>
    public static readonly TextEntry PimPermanent = new("pim.permanent", "Permanent only");

    /// <summary>What Permanent only does.</summary>
    public static readonly TextEntry PimPermanentHint = new("pim.permanent.hint", "Shows only permanent assignments, with no end date");

    /// <summary>What the Eligible tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownEligible = new("pim.shown.eligible", "{shown} of {count} eligible roles shown");

    /// <summary>What the Active tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownActive = new("pim.shown.active", "{shown} of {count} active roles shown");

    /// <summary>What the Pending tab shows when something is filtered out.</summary>
    public static readonly TextEntry PimShownPending = new("pim.shown.pending", "{shown} of {count} pending requests shown");

    /// <summary>What an area's heading does when clicked.</summary>
    public static readonly TextEntry PimFoldTip = new("pim.fold.tip", "Collapse or expand this section");

    /// <summary>The button that clears the filter, the area chips and Permanent only.</summary>
    public static readonly TextEntry PimClearFilters = new("pim.clear.filters", "Clear filters");

    /// <summary>When an active role ends: a time left of an hour or more.</summary>
    public static readonly TextEntry PimEndsInHours = new("pim.ends.hours", "in {hours} h {minutes} min");

    /// <summary>When an active role ends: a time left of under an hour.</summary>
    public static readonly TextEntry PimEndsInMinutes = new("pim.ends.minutes", "in {minutes} min");

    /// <summary>The ends column for a role that is not active.</summary>
    public static readonly TextEntry PimEndsNever = new("pim.ends.never", "not active");

    /// <summary>A role whose activation waits for approval.</summary>
    public static readonly TextEntry PimWaiting = new("pim.state.waiting", "Pending approval");

    /// <summary>An Entra role's scope when it is the whole directory.</summary>
    public static readonly TextEntry PimScopeDirectory = new("pim.scope.directory", "Directory");

    /// <summary>A role held outright, not activated.</summary>
    public static readonly TextEntry PimAssigned = new("pim.state.assigned", "Assigned");

    /// <summary>When a role held without an end ends.</summary>
    public static readonly TextEntry PimEndsNoEnd = new("pim.ends.no.end", "permanent");

    /// <summary>A group's member access.</summary>
    public static readonly TextEntry PimAccessMember = new("pim.access.member", "Member");

    /// <summary>A group's owner access.</summary>
    public static readonly TextEntry PimAccessOwner = new("pim.access.owner", "Owner");

    /// <summary>Shown while the roles are read.</summary>
    public static readonly TextEntry PimLoading = new("pim.loading", "Loading roles...");

    /// <summary>An area that could not be read.</summary>
    public static readonly TextEntry PimWarning = new("pim.warning", "Couldn't load {area}: {problem}");

    /// <summary>The request panel's title for an activation.</summary>
    public static readonly TextEntry PimRequestActivate = new("pim.request.activate", "Activate {role}");

    /// <summary>The request panel's title for a deactivation.</summary>
    public static readonly TextEntry PimRequestDeactivate = new("pim.request.deactivate", "Deactivate {role}");

    /// <summary>Where the role in the request panel is held.</summary>
    public static readonly TextEntry PimRequestOn = new("pim.request.on", "on {scope}");

    /// <summary>The reason field's label.</summary>
    public static readonly TextEntry PimFieldReason = new("pim.field.reason", "Reason");

    /// <summary>The hint inside the reason field.</summary>
    public static readonly TextEntry PimFieldReasonHint = new("pim.field.reason.hint", "Investigating incident 4021");

    /// <summary>The duration field's label.</summary>
    public static readonly TextEntry PimFieldDuration = new("pim.field.duration", "Duration");

    /// <summary>The hint inside the duration field.</summary>
    public static readonly TextEntry PimFieldDurationHint = new("pim.field.duration.hint", "Such as 2h or 90m; empty for the longest");

    /// <summary>The duration chosen at the slider's top: the longest the role allows.</summary>
    public static readonly TextEntry PimDurationLongest = new("pim.duration.longest", "{duration}, the longest allowed");

    /// <summary>The duration at the slider's top when the roles allow different longest times.</summary>
    public static readonly TextEntry PimDurationEachLongest = new("pim.duration.each.longest", "Each role's longest, {duration} at least");

    /// <summary>Shown while the roles' settings are read for the duration's slider.</summary>
    public static readonly TextEntry PimDurationReading = new("pim.duration.reading", "Reading what the roles allow...");

    /// <summary>The ticket field's label.</summary>
    public static readonly TextEntry PimFieldTicket = new("pim.field.ticket", "Ticket number");

    /// <summary>The hint inside the ticket field.</summary>
    public static readonly TextEntry PimFieldTicketHint = new("pim.field.ticket.hint", "Such as INC0012345");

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
    public static readonly TextEntry PimReading = new("pim.reading", "Checking roles...");

    /// <summary>Shown while a change is sent.</summary>
    public static readonly TextEntry PimSending = new("pim.sending", "Sending...");

    /// <summary>What the panel says before anything is sent.</summary>
    public static readonly TextEntry PimSentOnce = new("pim.sent.once", "Nothing sent yet. Requests aren't retried after a timeout or server error.");

    /// <summary>What the panel says once the request was sent.</summary>
    public static readonly TextEntry PimSentDone = new("pim.sent.done", "Sent. Roles refreshed.");

    /// <summary>How many roles a plan changes.</summary>
    public static readonly TextEntry PimPlanCount = new("pim.plan.count", "{count} to change, {already} already done");

    /// <summary>A plan too old to send.</summary>
    public static readonly TextEntry PimPlanStale = new("pim.plan.stale", "This plan is more than five minutes old. Review it again before sending.");

    /// <summary>A planned activation.</summary>
    public static readonly TextEntry PimLineActivate = new("pim.line.activate", "Activate for {duration}");

    /// <summary>A planned activation for the role's longest.</summary>
    public static readonly TextEntry PimLineActivateLongest = new("pim.line.activate.longest", "Activate for {duration} (maximum)");

    /// <summary>A planned deactivation.</summary>
    public static readonly TextEntry PimLineDeactivate = new("pim.line.deactivate", "Deactivate");

    /// <summary>An activation of a role active already.</summary>
    public static readonly TextEntry PimLineActiveAlready = new("pim.line.active.already", "Already active, skipped");

    /// <summary>A deactivation of a role not active.</summary>
    public static readonly TextEntry PimLineInactiveAlready = new("pim.line.inactive.already", "Not active, skipped");

    /// <summary>A role whose activation waits already.</summary>
    public static readonly TextEntry PimLineWaiting = new("pim.line.waiting", "Pending approval, skipped");

    /// <summary>A role held outright.</summary>
    public static readonly TextEntry PimLineAssigned = new("pim.line.assigned", "Assigned (not activated), skipped");

    /// <summary>A role activated too recently to deactivate.</summary>
    public static readonly TextEntry PimLineTooSoon = new("pim.line.too.soon", "Activated less than 5 minutes ago, skipped");

    /// <summary>A role whose activation PIM took and is still provisioning.</summary>
    public static readonly TextEntry PimLineInProgress = new("pim.line.in.progress", "Activation in progress, skipped");

    /// <summary>A change PIM made.</summary>
    public static readonly TextEntry PimResultChanged = new("pim.result.changed", "Succeeded");

    /// <summary>A change waiting for approval.</summary>
    public static readonly TextEntry PimResultWaiting = new("pim.result.waiting", "Pending approval");

    /// <summary>A change taken whose answer could not be read.</summary>
    public static readonly TextEntry PimResultUnread = new("pim.result.unread", "Accepted, but the response couldn't be read");

    /// <summary>A change that failed.</summary>
    public static readonly TextEntry PimResultFailed = new("pim.result.failed", "Failed");

    /// <summary>A change not sent after a failure.</summary>
    public static readonly TextEntry PimResultNotAttempted = new("pim.result.not.attempted", "Not sent: an earlier request failed");

    /// <summary>A change not sent after a stop.</summary>
    public static readonly TextEntry PimResultStopped = new("pim.result.stopped", "Cancelled");

    /// <summary>What PIM answered.</summary>
    public static readonly TextEntry PimResultStatus = new("pim.result.status", "PIM status: {status}");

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

    /// <summary>A label in the details panel: Scope ID.</summary>
    public static readonly TextEntry PimDetailsScopeId = new("pim.details.scope.id", "Scope ID");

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

    /// <summary>A label in the details panel: Maximum activation duration.</summary>
    public static readonly TextEntry PimDetailsLongest = new("pim.details.longest", "Maximum activation duration");

    /// <summary>A label in the details panel: Require MFA.</summary>
    public static readonly TextEntry PimDetailsMfa = new("pim.details.mfa", "Require MFA");

    /// <summary>A label in the details panel: Require reason.</summary>
    public static readonly TextEntry PimDetailsReason = new("pim.details.reason", "Require reason");

    /// <summary>A label in the details panel: Require ticket information.</summary>
    public static readonly TextEntry PimDetailsTicket = new("pim.details.ticket", "Require ticket information");

    /// <summary>A label in the details panel: Require approval.</summary>
    public static readonly TextEntry PimDetailsApproval = new("pim.details.approval", "Require approval");

    /// <summary>A label in the details panel: Approvers.</summary>
    public static readonly TextEntry PimDetailsApprovers = new("pim.details.approvers", "Approvers");

    /// <summary>A label in the details panel: Authentication context.</summary>
    public static readonly TextEntry PimDetailsContext = new("pim.details.context", "Authentication context");

    /// <summary>A label in the details panel: Eligible assignment expires after.</summary>
    public static readonly TextEntry PimDetailsEligibleExpiry = new("pim.details.eligible.expiry", "Eligible assignment expires after");

    /// <summary>A label in the details panel: Active assignment expires after.</summary>
    public static readonly TextEntry PimDetailsActiveExpiry = new("pim.details.active.expiry", "Active assignment expires after");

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

    /// <summary>A label in the details panel: Requested.</summary>
    public static readonly TextEntry PimDetailsAsked = new("pim.details.asked", "Requested");

    /// <summary>A label in the details panel: Duration.</summary>
    public static readonly TextEntry PimDetailsFor = new("pim.details.for", "Duration");

    /// <summary>A label in the details panel: Start time.</summary>
    public static readonly TextEntry PimDetailsStarts = new("pim.details.starts", "Start time");

    /// <summary>A label in the details panel: End time.</summary>
    public static readonly TextEntry PimDetailsEnds = new("pim.details.ends", "End time");

    /// <summary>A label in the details panel: Reason.</summary>
    public static readonly TextEntry PimDetailsReasonGiven = new("pim.details.reason.given", "Reason");

    /// <summary>A label in the details panel: Ticket.</summary>
    public static readonly TextEntry PimDetailsTicketGiven = new("pim.details.ticket.given", "Ticket");

    /// <summary>A label in the details panel: Request ID.</summary>
    public static readonly TextEntry PimDetailsRequestId = new("pim.details.request.id", "Request ID");

    /// <summary>Under an Entra role at an administrative unit: PIM keeps one policy for the directory.</summary>
    public static readonly TextEntry PimDetailsDirectory = new("pim.details.directory", "These settings apply directory-wide.");

    /// <summary>While a role's settings are read.</summary>
    public static readonly TextEntry PimDetailsReading = new("pim.details.reading", "Loading settings...");

    /// <summary>When a role's settings could not be read.</summary>
    public static readonly TextEntry PimDetailsUnread = new("pim.details.unread", "Couldn't load settings: {problem}");

    /// <summary>A label in the details panel: Try again.</summary>
    public static readonly TextEntry PimDetailsTryAgain = new("pim.details.try.again", "Try again");

    /// <summary>A label in the details panel: Copy role name.</summary>
    public static readonly TextEntry PimDetailsCopyName = new("pim.details.copy.name", "Copy role name");

    /// <summary>A label in the details panel: Copy as JSON.</summary>
    public static readonly TextEntry PimDetailsCopyJson = new("pim.details.copy.json", "Copy as JSON");

    /// <summary>Shows the record as the service sent it.</summary>
    public static readonly TextEntry PimDetailsShowRaw = new("pim.details.show.raw", "Show raw");

    /// <summary>What a screen reader calls the box holding the record as the service sent it.</summary>
    public static readonly TextEntry PimDetailsRaw = new("pim.details.raw", "Raw JSON");

    /// <summary>A label in the details panel: Copied.</summary>
    public static readonly TextEntry PimDetailsCopied = new("pim.details.copied", "Copied.");

    /// <summary>A label in the details panel: Not copied: another program has the clipboard..</summary>
    public static readonly TextEntry PimDetailsCopyFailed = new("pim.details.copy.failed", "Couldn't copy: the clipboard is in use. Try again.");

    /// <summary>The name a screen reader gives the panel's close button.</summary>
    public static readonly TextEntry PimDetailsClose = new("pim.details.close", "Close details");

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
    public static readonly TextEntry PimPlanTooMany = new("pim.plan.too.many", "{count} roles to change, but the maximum per request is {most}. Leave out {over}.");

    /// <summary>Why nothing can be sent: a role could not be planned.</summary>
    public static readonly TextEntry PimPlanProblems = new("pim.plan.problems", "{count} role can't be changed. Leave it out to send the rest.", "{count} roles can't be changed. Leave them out to send the rest.");

    /// <summary>Why nothing can be sent: nothing would change.</summary>
    public static readonly TextEntry PimPlanNothing = new("pim.plan.nothing", "No changes to send.");

    /// <summary>A plan line taken out of the plan.</summary>
    public static readonly TextEntry PimLineLeftOut = new("pim.line.left.out", "Left out");

    /// <summary>The button that takes a role out of the plan.</summary>
    public static readonly TextEntry PimLeaveOut = new("pim.leave.out", "Leave out");

    /// <summary>The button that puts a role back in the plan.</summary>
    public static readonly TextEntry PimPutBack = new("pim.put.back", "Include");

    /// <summary>How many roles are ticked.</summary>
    public static readonly TextEntry PimSelected = new("pim.selected", "{count} selected");

    /// <summary>The selection bar's button on the Eligible tab.</summary>
    public static readonly TextEntry PimTickedActivate = new("pim.ticked.activate", "Activate {count} role...", "Activate {count} roles...");

    /// <summary>The selection bar's button on the Active tab.</summary>
    public static readonly TextEntry PimTickedDeactivate = new("pim.ticked.deactivate", "Deactivate {count} role...", "Deactivate {count} roles...");

    /// <summary>The button that unticks every role.</summary>
    public static readonly TextEntry PimClearSelection = new("pim.clear.selection", "Clear selection");

    /// <summary>What a row's tick box is for, as a screen reader says it.</summary>
    public static readonly TextEntry PimTick = new("pim.tick", "Select to activate or deactivate this role with others");

    /// <summary>Said once the ticked roles are copied.</summary>
    public static readonly TextEntry PimCopiedRows = new("pim.copied.rows", "Copied {count} role as tab-separated text.", "Copied {count} roles as tab-separated text.");

    /// <summary>Said when the clipboard was busy.</summary>
    public static readonly TextEntry PimCopyRowsFailed = new("pim.copy.rows.failed", "Couldn't copy the roles: the clipboard is in use. Try again.");

    /// <summary>A note that an activated role ends soon.</summary>
    public static readonly TextEntry PimEndingSoon = new("pim.ending.soon", "{role} ({area}) expires at {time}, in {minutes} min. Activate it again on the PIM page if you still need it.");

    /// <summary>A note that an activated role has ended.</summary>
    public static readonly TextEntry PimEnded = new("pim.ended", "{role} ({area}) expired at {time}.");

    /// <summary>The PIM page's mark while one role ends soon.</summary>
    public static readonly TextEntry PimEndingMark = new("pim.ending.mark", "{role} expires at {time}");

    /// <summary>The PIM page's mark while several roles end soon.</summary>
    public static readonly TextEntry PimEndingMarkMany = new("pim.ending.mark.many", "{count} roles expire by {time}");
}
