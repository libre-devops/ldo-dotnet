using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>Microsoft's services' sentences. This part: Privileged Identity Management.</summary>
public static partial class CloudTexts
{
    /// <summary>A group role's name: being a member or an owner of a group.</summary>
    public static readonly TextEntry PimGroupRole = new("pim.group.role", "{access} of {group}");

    /// <summary>Hint: the tenant has no PIM licence.</summary>
    public static readonly TextEntry PimHintLicence = new("pim.hint.licence", "PIM requires a Microsoft Entra ID P2 or ID Governance licence in the tenant.");

    /// <summary>Hint: the sign-in lacks PIM's Graph permissions.</summary>
    public static readonly TextEntry PimHintScopes = new("pim.hint.scopes", "PIM for Entra roles and groups requires Graph permissions that Azure CLI tokens don't include. Use a profile with browser sign-in.");

    /// <summary>Hint: a profile's own app registration lacks the Graph permissions of PIM for Entra roles.</summary>
    public static readonly TextEntry PimHintScopesEntra = new("pim.hint.scopes.entra", "PIM for Entra roles requires RoleManagement.Read.Directory, and RoleAssignmentSchedule.ReadWrite.Directory to activate or approve. Add them to the profile's app registration and grant admin consent.");

    /// <summary>Hint: a profile's own app registration lacks the Graph permissions of PIM for Groups.</summary>
    public static readonly TextEntry PimHintScopesGroups = new("pim.hint.scopes.groups", "PIM for Groups requires PrivilegedEligibilitySchedule.Read.AzureADGroup and RoleManagementPolicy.Read.AzureADGroup, and PrivilegedAssignmentSchedule.ReadWrite.AzureADGroup to activate or approve. Add them to the profile's app registration and grant admin consent.");

    /// <summary>A deactivation given what only an activation takes.</summary>
    public static readonly TextEntry PimAskOnlyActivation = new("pim.ask.only.activation", "Reason, duration and ticket apply only to activations.");

    /// <summary>An activation with no reason.</summary>
    public static readonly TextEntry PimAskNoReason = new("pim.ask.no.reason", "Reason is required.");

    /// <summary>What to do about a missing reason.</summary>
    public static readonly TextEntry PimAskNoReasonHint = new("pim.ask.no.reason.hint", "Enter why you need the role. PIM records it.");

    /// <summary>A reason over the length allowed.</summary>
    public static readonly TextEntry PimAskReasonLong = new("pim.ask.reason.long", "Reason must be {limit} characters or fewer.");

    /// <summary>A reason on more than one line.</summary>
    public static readonly TextEntry PimAskReasonOneLine = new("pim.ask.reason.one.line", "Reason must be a single line.");

    /// <summary>A ticket number on more than one line.</summary>
    public static readonly TextEntry PimAskTicketOneLine = new("pim.ask.ticket.one.line", "Ticket number must be a single line.");

    /// <summary>A ticket system's name on more than one line.</summary>
    public static readonly TextEntry PimAskSystemOneLine = new("pim.ask.system.one.line", "Ticket system must be a single line.");

    /// <summary>A ticket system with no ticket.</summary>
    public static readonly TextEntry PimAskSystemAlone = new("pim.ask.system.alone", "Ticket system requires a ticket number.");

    /// <summary>A duration that is not whole minutes.</summary>
    public static readonly TextEntry PimAskWholeMinutes = new("pim.ask.whole.minutes", "Duration must be in whole minutes.");

    /// <summary>How to write a duration.</summary>
    public static readonly TextEntry PimDurationHint = new("pim.duration.hint", "Use a format such as 8h, 30m or 1h30m.");

    /// <summary>A bare number given as a duration.</summary>
    public static readonly TextEntry PimDurationNoUnit = new("pim.duration.no.unit", "Duration '{text}' has no unit.");

    /// <summary>A duration that cannot be read.</summary>
    public static readonly TextEntry PimDurationUnreadable = new("pim.duration.unreadable", "Invalid duration '{text}'.");

    /// <summary>A duration of nothing.</summary>
    public static readonly TextEntry PimDurationZero = new("pim.duration.zero", "Duration '{text}' must be greater than zero.");

    /// <summary>A role with no PIM policy.</summary>
    public static readonly TextEntry PimSettingsNone = new("pim.settings.none", "No PIM settings found for {name}.");

    /// <summary>A group access that is neither member nor owner.</summary>
    public static readonly TextEntry PimAccessBad = new("pim.access.bad", "'{value}' isn't valid. Use member or owner.");

    /// <summary>Text that is not an Azure scope.</summary>
    public static readonly TextEntry PimScopeBad = new("pim.scope.bad", "'{value}' isn't a valid Azure scope.");

    /// <summary>What an Azure scope looks like.</summary>
    public static readonly TextEntry PimScopeBadHint = new("pim.scope.bad.hint", "Use /subscriptions/ID, a resource group or resource under it, or /providers/Microsoft.Management/managementGroups/NAME.");

    /// <summary>An app's sign-in.</summary>
    public static readonly TextEntry PimPrincipalApp = new("pim.principal.app", "This profile signs in as an app, which has no PIM roles to activate.");

    /// <summary>A token that names nobody.</summary>
    public static readonly TextEntry PimPrincipalNone = new("pim.principal.none", "The token doesn't identify a user.");

    /// <summary>What to do about a sign-in that is not a person's.</summary>
    public static readonly TextEntry PimPrincipalHint = new("pim.principal.hint", "Use a profile that signs in with your user account.");

    /// <summary>A role that is no longer the person's.</summary>
    public static readonly TextEntry PimPlanNotYours = new("pim.plan.not.yours", "{name} is no longer active or eligible for you.");

    /// <summary>What to do about a role that is no longer the person's.</summary>
    public static readonly TextEntry PimPlanNotYoursHint = new("pim.plan.not.yours.hint", "Refresh your roles.");

    /// <summary>Settings without a longest activation.</summary>
    public static readonly TextEntry PimPlanNoLongest = new("pim.plan.no.longest", "The PIM settings for {name} don't specify a maximum activation duration.");

    /// <summary>What to do when the settings do not say how long.</summary>
    public static readonly TextEntry PimPlanNoLongestHint = new("pim.plan.no.longest.hint", "Enter a duration.");

    /// <summary>Settings that allow no time at all.</summary>
    public static readonly TextEntry PimPlanZeroLongest = new("pim.plan.zero.longest", "The PIM settings for {name} set a maximum activation duration of zero.");

    /// <summary>A duration over the longest allowed.</summary>
    public static readonly TextEntry PimPlanTooLong = new("pim.plan.too.long", "The maximum activation duration for {name} is {longest}.");

    /// <summary>What to do about a duration over the longest.</summary>
    public static readonly TextEntry PimPlanTooLongHint = new("pim.plan.too.long.hint", "Enter a shorter duration, or leave it empty to use the maximum.");

    /// <summary>A role that wants a ticket.</summary>
    public static readonly TextEntry PimPlanTicket = new("pim.plan.ticket", "{name} requires ticket information.");

    /// <summary>What to do about a role that wants a ticket.</summary>
    public static readonly TextEntry PimPlanTicketHint = new("pim.plan.ticket.hint", "Enter the ticket number.");

    /// <summary>An Azure role whose eligibility cannot be named.</summary>
    public static readonly TextEntry PimPlanNoEligibility = new("pim.plan.no.eligibility", "Azure PIM didn't return the eligibility for {name}.");

    /// <summary>A role whose activation waits for named approvers.</summary>
    public static readonly TextEntry PimNoteApprovalBy = new("pim.note.approval.by", "{name} requires approval from {approvers}. The request stays pending until approved.");

    /// <summary>A role whose activation waits for approval.</summary>
    public static readonly TextEntry PimNoteApproval = new("pim.note.approval", "{name} requires approval. The request stays pending until approved.");

    /// <summary>A role that wants MFA.</summary>
    public static readonly TextEntry PimNoteMfa = new("pim.note.mfa", "{name} requires MFA. If the request is rejected, sign in again with MFA.");

    /// <summary>A role that wants an authentication context.</summary>
    public static readonly TextEntry PimNoteContext = new("pim.note.context", "{name} requires the authentication context {claim}, which this app can't satisfy. If the request is rejected, activate it in the Azure portal.");

    /// <summary>A request PIM answered with a refusal.</summary>
    public static readonly TextEntry PimSentCameBack = new("pim.sent.came.back", "Request for {name} returned status {status}.");

    /// <summary>Hint: refused for want of MFA.</summary>
    public static readonly TextEntry PimRefusedMfa = new("pim.refused.mfa", "The role requires MFA and this session hasn't completed it. Sign in again with MFA, then retry.");

    /// <summary>Hint: refused for want of an authentication context.</summary>
    public static readonly TextEntry PimRefusedContext = new("pim.refused.context", "The role requires a Conditional Access authentication context, which this app can't satisfy. Activate it in the Azure portal.");

    /// <summary>Hint: deactivated too soon.</summary>
    public static readonly TextEntry PimRefusedTooSoon = new("pim.refused.too.soon", "A role can't be deactivated within 5 minutes of activation. Try again shortly.");

    /// <summary>Hint: already active.</summary>
    public static readonly TextEntry PimRefusedExists = new("pim.refused.exists", "The role is already active.");

    /// <summary>Hint: a request waits already.</summary>
    public static readonly TextEntry PimRefusedPending = new("pim.refused.pending", "A request for this role is already pending.");

    /// <summary>Hint: the reason was refused.</summary>
    public static readonly TextEntry PimRefusedReason = new("pim.refused.reason", "The reason doesn't meet the role's requirements.");

    /// <summary>Hint: a ticket is wanted.</summary>
    public static readonly TextEntry PimRefusedTicket = new("pim.refused.ticket", "The role requires ticket information. Enter the ticket number.");

    /// <summary>Hint: too long.</summary>
    public static readonly TextEntry PimRefusedExpiration = new("pim.refused.expiration", "The duration exceeds the role's maximum. Enter a shorter duration.");

    /// <summary>Where a preview's start time goes.</summary>
    public static readonly TextEntry PimSetWhenSent = new("pim.set.when.sent", "(set when sent)");

    /// <summary>A runbook step's label for a role.</summary>
    public static readonly TextEntry StepRole = new("step.role", "role", kind: TextKind.Label);

    /// <summary>A runbook step's label for where a role is.</summary>
    public static readonly TextEntry StepArea = new("step.area", "area", kind: TextKind.Label);

    /// <summary>A runbook step's label for a role's scope.</summary>
    public static readonly TextEntry StepScope = new("step.scope", "scope", kind: TextKind.Label);

    /// <summary>A runbook step's label for how long an activation lasts.</summary>
    public static readonly TextEntry StepLasts = new("step.lasts", "duration", kind: TextKind.Label);

    /// <summary>A runbook step's label for the reason.</summary>
    public static readonly TextEntry StepReason = new("step.reason", "reason", kind: TextKind.Label);

    /// <summary>A runbook step's label for when an activation ends.</summary>
    public static readonly TextEntry StepEnds = new("step.ends", "ends", kind: TextKind.Label);

    /// <summary>How long, when no time was given.</summary>
    public static readonly TextEntry StepLongest = new("step.longest", "maximum allowed", kind: TextKind.Label);

    /// <summary>When an active role has no end.</summary>
    public static readonly TextEntry StepNoEnd = new("step.no.end", "permanent", kind: TextKind.Label);

    /// <summary>A runbook step's label for the ticket number an activation gives.</summary>
    public static readonly TextEntry StepTicket = new("step.ticket", "ticket number", kind: TextKind.Label);

    /// <summary>A runbook step's label for the system the ticket is in.</summary>
    public static readonly TextEntry StepTicketSystem = new("step.ticket.system", "ticket system", kind: TextKind.Label);

    /// <summary>The PIM step, when what it asks is wrong.</summary>
    public static readonly TextEntry StepPimAsk = new("step.pim.ask", "Invalid PIM request in this step: {problem}");

    /// <summary>The PIM step, when the area could not be read.</summary>
    public static readonly TextEntry StepPimUnread = new("step.pim.unread", "Couldn't read your {area} roles: {problem}");

    /// <summary>A PIM step that passes because the person holds no such role, active or eligible.</summary>
    public static readonly TextEntry StepPimNotHeld = new("step.pim.not.held", "You have no active or eligible {role} assignment in {area}, so nothing was activated. Later steps run with your current access. If you expected this role, check its name in the runbook.");

    /// <summary>The PIM step, when the name matches more than one role.</summary>
    public static readonly TextEntry StepPimSeveral = new("step.pim.several", "{count} of your roles match {role}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimSeveralHint = new("step.pim.several.hint", "Add the role's scope to the step.");

    /// <summary>The PIM step, when the role was active already.</summary>
    public static readonly TextEntry StepPimAlready = new("step.pim.already", "{role} is already active. No request sent.");

    /// <summary>The PIM step, when the role was activated.</summary>
    public static readonly TextEntry StepPimActivated = new("step.pim.activated", "Activated {role} for {lasts}.");

    /// <summary>The PIM step, when the role waits for approval.</summary>
    public static readonly TextEntry StepPimWaits = new("step.pim.waits", "{role} is pending approval.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimWaitsHint = new("step.pim.waits.hint", "Once it's approved, select Re-run failed steps. No further requests are sent until then.");

    /// <summary>The PIM step, when PIM refused.</summary>
    public static readonly TextEntry StepPimRefused = new("step.pim.refused", "Couldn't activate {role}: {problem}");

    /// <summary>What to do when the role's policy requires ticket information and the step gives no ticket number.</summary>
    public static readonly TextEntry StepPimTicketHint = new("step.pim.ticket.hint", "Add a ticket number to this step in the runbook, then run the runbook again.");

    /// <summary>The PIM step, when PIM took the activation and the role isn't active yet.</summary>
    public static readonly TextEntry StepPimInProgress = new("step.pim.in.progress", "Activation of {role} is in progress.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimInProgressHint = new("step.pim.in.progress.hint", "Wait a minute, then select Re-run failed steps. No further requests are sent until then.");

    /// <summary>The PIM step in a preview, when a run would activate the role.</summary>
    public static readonly TextEntry StepPimWould = new("step.pim.would", "Would activate {role} for {lasts}.");

    /// <summary>The PIM step in a preview, when a run would request a role whose policy requires approval.</summary>
    public static readonly TextEntry StepPimWouldRequest = new("step.pim.would.request", "Would request {role} for {lasts}. Requires approval: a run stops at this step until it's approved.");

    /// <summary>The PIM step in a preview, when an activation of the role is in progress already.</summary>
    public static readonly TextEntry StepPimPreviewInProgress = new("step.pim.preview.in.progress", "Activation of {role} is in progress. No request sent.");

    /// <summary>What a preview says about a role pending approval.</summary>
    public static readonly TextEntry StepPimPreviewWaitsHint = new("step.pim.preview.waits.hint", "A run stops at this step until it's approved.");

    /// <summary>A note on what Microsoft will check when the request is sent, such as approval or MFA.</summary>
    public static readonly TextEntry StepPimNote = new("step.pim.note", "note", kind: TextKind.Label);

    /// <summary>The request a run would send, shown by a preview.</summary>
    public static readonly TextEntry StepPimRequest = new("step.pim.request", "HTTP request", kind: TextKind.Label);

    /// <summary>The read-only PIM step's plan: the areas it reads.</summary>
    public static readonly TextEntry StepPimReads = new("step.pim.reads", "reads", kind: TextKind.Label);

    /// <summary>What the read-only PIM step reads.</summary>
    public static readonly TextEntry StepPimReadsAreas = new("step.pim.reads.areas", "your roles in Azure, Entra and groups (read-only)");

    /// <summary>An area as the read-only PIM step found it.</summary>
    public static readonly TextEntry StepPimAreaRead = new("step.pim.area.read", "{eligible} eligible, {active} active");

    /// <summary>The read-only PIM step, when every area was read.</summary>
    public static readonly TextEntry StepPimReadAll = new("step.pim.read.all", "Roles in all areas: {eligible} eligible, {active} active.");

    /// <summary>The read-only PIM step, when an area could not be read.</summary>
    public static readonly TextEntry StepPimReadMissing = new("step.pim.read.missing", "Couldn't read roles in {areas}: {problem}");
}
