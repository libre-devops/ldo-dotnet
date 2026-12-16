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

    /// <summary>An app's sign-in.</summary>
    public static readonly TextEntry PimPrincipalApp = new("pim.principal.app", "This profile signs in as an app, which has no roles of its own to activate.");

    /// <summary>A token that names nobody.</summary>
    public static readonly TextEntry PimPrincipalNone = new("pim.principal.none", "The sign-in's token does not say who it is for.");

    /// <summary>What to do about a sign-in that is not a person's.</summary>
    public static readonly TextEntry PimPrincipalHint = new("pim.principal.hint", "Use a profile that signs in as you.");

    /// <summary>A role that is no longer the person's.</summary>
    public static readonly TextEntry PimPlanNotYours = new("pim.plan.not.yours", "{name} is neither held nor eligible for you now.");

    /// <summary>What to do about a role that is no longer the person's.</summary>
    public static readonly TextEntry PimPlanNotYoursHint = new("pim.plan.not.yours.hint", "Read the roles again.");

    /// <summary>Settings without a longest activation.</summary>
    public static readonly TextEntry PimPlanNoLongest = new("pim.plan.no.longest", "The settings of {name} do not say how long it may be active.");

    /// <summary>What to do when the settings do not say how long.</summary>
    public static readonly TextEntry PimPlanNoLongestHint = new("pim.plan.no.longest.hint", "Say how long.");

    /// <summary>Settings that allow no time at all.</summary>
    public static readonly TextEntry PimPlanZeroLongest = new("pim.plan.zero.longest", "The settings of {name} give it no time to be active.");

    /// <summary>A duration over the longest allowed.</summary>
    public static readonly TextEntry PimPlanTooLong = new("pim.plan.too.long", "{name} can be active for {longest} at most.");

    /// <summary>What to do about a duration over the longest.</summary>
    public static readonly TextEntry PimPlanTooLongHint = new("pim.plan.too.long.hint", "Give that or less, or leave the duration empty for the longest.");

    /// <summary>A role that wants a ticket.</summary>
    public static readonly TextEntry PimPlanTicket = new("pim.plan.ticket", "{name} wants a ticket.");

    /// <summary>What to do about a role that wants a ticket.</summary>
    public static readonly TextEntry PimPlanTicketHint = new("pim.plan.ticket.hint", "Give its number.");

    /// <summary>An Azure role whose eligibility cannot be named.</summary>
    public static readonly TextEntry PimPlanNoEligibility = new("pim.plan.no.eligibility", "Azure PIM did not say which eligibility {name} comes from.");

    /// <summary>A role whose activation waits for named approvers.</summary>
    public static readonly TextEntry PimNoteApprovalBy = new("pim.note.approval.by", "{name} needs approval by {approvers}: the request waits for it.");

    /// <summary>A role whose activation waits for approval.</summary>
    public static readonly TextEntry PimNoteApproval = new("pim.note.approval", "{name} needs approval: the request waits for it.");

    /// <summary>A role that wants MFA.</summary>
    public static readonly TextEntry PimNoteMfa = new("pim.note.mfa", "{name} needs MFA: if the request is refused, sign in again with MFA.");

    /// <summary>A role that wants an authentication context.</summary>
    public static readonly TextEntry PimNoteContext = new("pim.note.context", "{name} asks for the authentication context {claim}, which cannot be given from here: if the request is refused, activate it in the portal.");

    /// <summary>A request PIM answered with a refusal.</summary>
    public static readonly TextEntry PimSentCameBack = new("pim.sent.came.back", "The request for {name} came back {status}.");

    /// <summary>Hint: refused for want of MFA.</summary>
    public static readonly TextEntry PimRefusedMfa = new("pim.refused.mfa", "The role wants MFA, and this sign-in has not done it: sign in again with MFA, then try again.");

    /// <summary>Hint: refused for want of an authentication context.</summary>
    public static readonly TextEntry PimRefusedContext = new("pim.refused.context", "The role wants a Conditional Access authentication context, which cannot be given from here: activate it in the portal.");

    /// <summary>Hint: deactivated too soon.</summary>
    public static readonly TextEntry PimRefusedTooSoon = new("pim.refused.too.soon", "A role cannot be deactivated in its first five minutes: try again shortly.");

    /// <summary>Hint: already active.</summary>
    public static readonly TextEntry PimRefusedExists = new("pim.refused.exists", "The role is active already.");

    /// <summary>Hint: a request waits already.</summary>
    public static readonly TextEntry PimRefusedPending = new("pim.refused.pending", "A request for this role is waiting already.");

    /// <summary>Hint: the reason was refused.</summary>
    public static readonly TextEntry PimRefusedReason = new("pim.refused.reason", "The role wants a reason it will accept.");

    /// <summary>Hint: a ticket is wanted.</summary>
    public static readonly TextEntry PimRefusedTicket = new("pim.refused.ticket", "The role wants a ticket: give its number.");

    /// <summary>Hint: too long.</summary>
    public static readonly TextEntry PimRefusedExpiration = new("pim.refused.expiration", "The role will not be active for that long: give less time.");

    /// <summary>Where a preview's start time goes.</summary>
    public static readonly TextEntry PimSetWhenSent = new("pim.set.when.sent", "(set when sent)");

    /// <summary>A runbook step's label for a role.</summary>
    public static readonly TextEntry StepRole = new("step.role", "role", kind: TextKind.Label);

    /// <summary>A runbook step's label for where a role is.</summary>
    public static readonly TextEntry StepArea = new("step.area", "area", kind: TextKind.Label);

    /// <summary>A runbook step's label for a role's scope.</summary>
    public static readonly TextEntry StepScope = new("step.scope", "scope", kind: TextKind.Label);

    /// <summary>A runbook step's label for how long an activation lasts.</summary>
    public static readonly TextEntry StepLasts = new("step.lasts", "lasts", kind: TextKind.Label);

    /// <summary>A runbook step's label for the reason.</summary>
    public static readonly TextEntry StepReason = new("step.reason", "reason", kind: TextKind.Label);

    /// <summary>A runbook step's label for when an activation ends.</summary>
    public static readonly TextEntry StepEnds = new("step.ends", "ends", kind: TextKind.Label);

    /// <summary>How long, when no time was given.</summary>
    public static readonly TextEntry StepLongest = new("step.longest", "the longest it allows", kind: TextKind.Label);

    /// <summary>When an active role has no end.</summary>
    public static readonly TextEntry StepNoEnd = new("step.no.end", "no end", kind: TextKind.Label);

    /// <summary>The PIM step, when what it asks is wrong.</summary>
    public static readonly TextEntry StepPimAsk = new("step.pim.ask", "The step asks for something PIM will not take: {problem}");

    /// <summary>The PIM step, when the area could not be read.</summary>
    public static readonly TextEntry StepPimUnread = new("step.pim.unread", "Your {area} roles could not be read: {problem}");

    /// <summary>The PIM step, when the person has no such role.</summary>
    public static readonly TextEntry StepPimNoRole = new("step.pim.no.role", "You have no role named {role} in {area} to activate.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimNoRoleHint = new("step.pim.no.role.hint", "The PIM page lists the roles you hold. Ask for the role, or change the runbook.");

    /// <summary>The PIM step, when the name matches more than one role.</summary>
    public static readonly TextEntry StepPimSeveral = new("step.pim.several", "{count} of your roles are named {role}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimSeveralHint = new("step.pim.several.hint", "Give the runbook the role's scope as well.");

    /// <summary>The PIM step, when the role was active already.</summary>
    public static readonly TextEntry StepPimAlready = new("step.pim.already", "{role} is active already, so nothing was sent.");

    /// <summary>The PIM step, when the role was activated.</summary>
    public static readonly TextEntry StepPimActivated = new("step.pim.activated", "Activated {role} for {lasts}.");

    /// <summary>The PIM step, when the role waits for approval.</summary>
    public static readonly TextEntry StepPimWaits = new("step.pim.waits", "{role} waits for approval.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StepPimWaitsHint = new("step.pim.waits.hint", "Run again from this step once it is approved. Nothing more is sent until then.");

    /// <summary>The PIM step, when PIM refused.</summary>
    public static readonly TextEntry StepPimRefused = new("step.pim.refused", "{role} was not activated: {problem}");

    /// <summary>The read-only PIM step's plan: the areas it reads.</summary>
    public static readonly TextEntry StepPimReads = new("step.pim.reads", "reads", kind: TextKind.Label);

    /// <summary>What the read-only PIM step reads.</summary>
    public static readonly TextEntry StepPimReadsAreas = new("step.pim.reads.areas", "your roles in Azure, Entra and groups, changing nothing");

    /// <summary>An area as the read-only PIM step found it.</summary>
    public static readonly TextEntry StepPimAreaRead = new("step.pim.area.read", "{eligible} eligible, {active} active");

    /// <summary>The read-only PIM step, when every area was read.</summary>
    public static readonly TextEntry StepPimReadAll = new("step.pim.read.all", "Read your roles in every area: {eligible} eligible, {active} active.");

    /// <summary>The read-only PIM step, when an area could not be read.</summary>
    public static readonly TextEntry StepPimReadMissing = new("step.pim.read.missing", "{areas} could not be read: {problem}");
}
