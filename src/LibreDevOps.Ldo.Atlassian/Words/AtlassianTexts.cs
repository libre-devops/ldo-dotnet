using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Words;

/// <summary>The Atlassian layer's sentences.</summary>
public static class AtlassianTexts
{
    /// <summary>A profile name that is not valid.</summary>
    public static readonly TextEntry SettingsBadName = new("settings.atlassian.bad.name", "Invalid Atlassian profile name: {name}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsBadNameHint = new("settings.atlassian.bad.name.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A default that is not a profile.</summary>
    public static readonly TextEntry SettingsNoDefault = new("settings.atlassian.no.default", "atlassian.default_profile is set to {name}, but there's no profile with that name.");

    /// <summary>No API token kept for a profile.</summary>
    public static readonly TextEntry TokenNone = new("atlassian.token.none", "No API token saved for Atlassian profile {profile}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TokenNoneHint = new("atlassian.token.none.hint", "Create one at " + Jira.JiraApi.TokenPage + " and add it on the Jira page. It's stored in Windows Credential Manager, not the settings file.");

    /// <summary>What to do when the site does not take the email and token.</summary>
    public static readonly TextEntry HintNotAccepted = new("atlassian.hint.not.accepted", "Jira rejected the email address and API token. Check the profile's email address and that the token hasn't expired or been revoked, then enter a new token on the Jira page if needed.");

    /// <summary>What to do when the account may not see something.</summary>
    public static readonly TextEntry HintNotAllowed = new("atlassian.hint.not.allowed", "The account signed in but doesn't have permission. Ask a Jira admin for access to the project.");

    /// <summary>Something that is not an issue key.</summary>
    public static readonly TextEntry IssueKeyBad = new("jira.issue.key.bad", "{key} isn't a valid issue key.");

    /// <summary>What an issue key looks like.</summary>
    public static readonly TextEntry IssueKeyBadHint = new("jira.issue.key.bad.hint", "An issue key is a project key, a hyphen and a number, for example OPS-123.");

    /// <summary>A query holding a control character.</summary>
    public static readonly TextEntry QueryControl = new("jira.query.control", "The JQL query can't contain control characters.");

    /// <summary>What a query looks like.</summary>
    public static readonly TextEntry QueryHint = new("jira.query.hint", "Enter the query on one line, for example project = OPS AND statusCategory != Done ORDER BY updated DESC.");

    /// <summary>Text that is not a project key.</summary>
    public static readonly TextEntry ProjectKeyBad = new("jira.project.key.bad", "{key} isn't a valid project key.");

    /// <summary>What a project key looks like.</summary>
    public static readonly TextEntry ProjectKeyBadHint = new("jira.project.key.bad.hint", "A project key contains letters, digits and underscores and starts with a letter, for example OPS.");

    /// <summary>A comment with nothing in it.</summary>
    public static readonly TextEntry CommentEmpty = new("jira.comment.empty", "Comment can't be empty.");

    /// <summary>A comment holding a control character.</summary>
    public static readonly TextEntry CommentControl = new("jira.comment.control", "Comment can't contain control characters.");

    /// <summary>A record's first line.</summary>
    public static readonly TextEntry RecordHeading = new("jira.record.heading", "{title}, {date}");

    /// <summary>A record's line for one check.</summary>
    public static readonly TextEntry RecordCheck = new("jira.record.check", "{name}: {summary}");

    /// <summary>A record's line for a check that has no results, when what became of it isn't known.</summary>
    public static readonly TextEntry RecordNotRun = new("jira.record.not.run", "{name}: not run.");

    /// <summary>A record's line for a check that read only part of what it should, before its summary.</summary>
    public static readonly TextEntry RecordPartial = new("jira.record.partial", "{name}: partial results. {summary}");

    /// <summary>A record's line for a check that failed, with the reason as the run page gives it.</summary>
    public static readonly TextEntry RecordFailed = new("jira.record.failed", "{name}: failed. {problem}");

    /// <summary>A record's line for a check that was cancelled.</summary>
    public static readonly TextEntry RecordCancelled = new("jira.record.cancelled", "{name}: cancelled.");

    /// <summary>A record's line for a check that was skipped.</summary>
    public static readonly TextEntry RecordSkipped = new("jira.record.skipped", "{name}: skipped because an earlier step didn't succeed.");

    /// <summary>A record's line for a check the person turned off on their device.</summary>
    public static readonly TextEntry RecordTurnedOff = new("jira.record.turned.off", "{name}: disabled on this device.");

    /// <summary>A record's line for a check whose own run condition wasn't met.</summary>
    public static readonly TextEntry RecordNotNeeded = new("jira.record.not.needed", "{name}: condition not met.");

    /// <summary>A record's line for a manual check answered Done; the person's note, when there is one, goes under it.</summary>
    public static readonly TextEntry RecordManualDone = new("jira.record.manual.done", "{name}: done.");

    /// <summary>A record's line for a manual check answered Found something; the person's note goes under it.</summary>
    public static readonly TextEntry RecordManualFound = new("jira.record.manual.found", "{name}: found something.");

    /// <summary>A record's line for a manual check the person skipped.</summary>
    public static readonly TextEntry RecordManualSkipped = new("jira.record.manual.skipped", "{name}: skipped.");

    /// <summary>A previewed record's line for a manual check, which a preview doesn't ask.</summary>
    public static readonly TextEntry RecordManualPreview = new("jira.record.manual.preview", "{name}: the answer given at run time.");

    /// <summary>A check's rows that aren't listed: past the first few, or past the room the record has.</summary>
    public static readonly TextEntry RecordMore = new("jira.record.more", "and {count} more");

    /// <summary>A record's last line, when every check ran.</summary>
    public static readonly TextEntry RecordTotal = new("jira.record.total", "Checks: {checks}. Findings: {findings}.");

    /// <summary>A record's last line, when some checks didn't run.</summary>
    public static readonly TextEntry RecordTotalSome = new("jira.record.total.some", "Checks: {ran} of {checks}. Findings: {findings}.");

    /// <summary>Label: the Jira site.</summary>
    public static readonly TextEntry StepSite = new("step.jira.site", "site", kind: TextKind.Label);

    /// <summary>Label: the issue.</summary>
    public static readonly TextEntry StepIssue = new("step.jira.issue", "issue", kind: TextKind.Label);

    /// <summary>Label: what the step does.</summary>
    public static readonly TextEntry StepAdds = new("step.jira.adds", "action", kind: TextKind.Label);

    /// <summary>What the record step adds.</summary>
    public static readonly TextEntry StepAddsComment = new("step.jira.adds.comment", "add comment with results");

    /// <summary>What the record step adds when the check results are left out.</summary>
    public static readonly TextEntry StepAddsCommentOnly = new("step.jira.adds.comment.only", "add comment");

    /// <summary>Label: the comment's first line, as written.</summary>
    public static readonly TextEntry StepComment = new("step.jira.comment", "comment", kind: TextKind.Label);

    /// <summary>Label: the issue's address.</summary>
    public static readonly TextEntry StepLink = new("step.jira.link", "link", kind: TextKind.Label);

    /// <summary>The record was added.</summary>
    public static readonly TextEntry StepRecorded = new("step.jira.recorded", "Added comment to {issue}. Checks: {checks}. Findings: {findings}.");

    /// <summary>The record was added by the previous attempt, whose answer was lost, so it wasn't sent again.</summary>
    public static readonly TextEntry StepRecordedEarlier = new("step.jira.recorded.earlier", "Added comment to {issue} on the previous attempt. Checks: {checks}. Findings: {findings}.");

    /// <summary>The comment was added, without the check results.</summary>
    public static readonly TextEntry StepRecordedOnly = new("step.jira.recorded.only", "Added comment to {issue}.");

    /// <summary>The comment was added by the previous attempt, without the check results.</summary>
    public static readonly TextEntry StepRecordedEarlierOnly = new("step.jira.recorded.earlier.only", "Added comment to {issue} on the previous attempt.");

    /// <summary>The checks a summary counts when not all of them ran: so many of so many.</summary>
    public static readonly TextEntry StepChecksSome = new("step.jira.checks.some", "{ran} of {checks}");

    /// <summary>A record's summary when one check it records didn't succeed.</summary>
    public static readonly TextEntry StepNotSucceededOne = new("step.jira.not.succeeded.one", "{said} 1 check didn't succeed.");

    /// <summary>A record's summary when more than one check it records didn't succeed.</summary>
    public static readonly TextEntry StepNotSucceededMany = new("step.jira.not.succeeded.many", "{said} {count} checks didn't succeed.");

    /// <summary>The comment was not taken.</summary>
    public static readonly TextEntry StepRefused = new("step.jira.refused", "Couldn't add comment to {issue}: {problem}");

    /// <summary>The label of the project an issue is raised in.</summary>
    public static readonly TextEntry StepProject = new("step.jira.project", "project", kind: TextKind.Label);

    /// <summary>What raising an issue adds.</summary>
    public static readonly TextEntry StepAddsIssue = new("step.jira.adds.issue", "create {type} with results");

    /// <summary>What raising an issue adds when the check results are left out.</summary>
    public static readonly TextEntry StepAddsIssueOnly = new("step.jira.adds.issue.only", "create {type}");

    /// <summary>Label: a new issue's summary, as written.</summary>
    public static readonly TextEntry StepSummary = new("step.jira.summary", "summary", kind: TextKind.Label);

    /// <summary>Label: a new issue's priority.</summary>
    public static readonly TextEntry StepPriority = new("step.jira.priority", "priority", kind: TextKind.Label);

    /// <summary>Label: who a new issue is given to.</summary>
    public static readonly TextEntry StepAssignee = new("step.jira.assignee", "assignee", kind: TextKind.Label);

    /// <summary>A new issue given to the account the runbook runs as.</summary>
    public static readonly TextEntry StepAssigneeMe = new("step.jira.assignee.me", "signed-in account");

    /// <summary>A new issue left unassigned.</summary>
    public static readonly TextEntry StepAssigneeNobody = new("step.jira.assignee.nobody", "unassigned");

    /// <summary>Label: a new issue's labels.</summary>
    public static readonly TextEntry StepLabels = new("step.jira.labels", "labels", kind: TextKind.Label);

    /// <summary>Label: when a new issue is created.</summary>
    public static readonly TextEntry StepCreated = new("step.jira.created", "created", kind: TextKind.Label);

    /// <summary>A new issue created once a day.</summary>
    public static readonly TextEntry StepOncePerDay = new("step.jira.once.per.day", "once a day");

    /// <summary>A new issue created only while none is open.</summary>
    public static readonly TextEntry StepOnceWhileOpen = new("step.jira.once.while.open", "only if none is open");

    /// <summary>The issue was raised.</summary>
    public static readonly TextEntry StepRaised = new("step.jira.raised", "Created {issue} in {project}. Checks: {checks}. Findings: {findings}.");

    /// <summary>Jira took the issue, but its key couldn't be read from the answer.</summary>
    public static readonly TextEntry StepRaisedUnread = new("step.jira.raised.unread", "Created an issue in {project}, but couldn't read its key from Jira's answer. Find it in {project} before you run this step again. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue was raised today already.</summary>
    public static readonly TextEntry StepRaisedAlready = new("step.jira.raised.already", "{issue} was already created for this today, so no new issue was created. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue raised before is still open.</summary>
    public static readonly TextEntry StepRaisedOpen = new("step.jira.raised.open", "{issue} is still open, so no new issue was created. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue was raised, without the check results.</summary>
    public static readonly TextEntry StepRaisedOnly = new("step.jira.raised.only", "Created {issue} in {project}.");

    /// <summary>Jira took the issue, but its key couldn't be read from the answer, without the check results.</summary>
    public static readonly TextEntry StepRaisedUnreadOnly = new("step.jira.raised.unread.only", "Created an issue in {project}, but couldn't read its key from Jira's answer. Find it in {project} before you run this step again.");

    /// <summary>The issue was raised today already, without the check results.</summary>
    public static readonly TextEntry StepRaisedAlreadyOnly = new("step.jira.raised.already.only", "{issue} was already created for this today, so no new issue was created.");

    /// <summary>The issue raised before is still open, without the check results.</summary>
    public static readonly TextEntry StepRaisedOpenOnly = new("step.jira.raised.open.only", "{issue} is still open, so no new issue was created.");

    /// <summary>The issue was not taken.</summary>
    public static readonly TextEntry StepRaiseRefused = new("step.jira.raise.refused", "Couldn't create issue in {project}: {problem}");

    /// <summary>A record step in a preview, with the check results: what a run would add.</summary>
    public static readonly TextEntry StepPreviewComment = new("step.jira.preview.comment", "Would add a comment to {issue}. Checks: {checks}. Findings: {findings}.");

    /// <summary>A record step in a preview, with only the person's own text.</summary>
    public static readonly TextEntry StepPreviewCommentOnly = new("step.jira.preview.comment.only", "Would add a comment to {issue}.");

    /// <summary>An issue step in a preview, with the check results: what a run would create.</summary>
    public static readonly TextEntry StepPreviewRaise = new("step.jira.preview.raise", "Would create an issue in {project}. Checks: {checks}. Findings: {findings}.");

    /// <summary>An issue step in a preview, with only the person's own text.</summary>
    public static readonly TextEntry StepPreviewRaiseOnly = new("step.jira.preview.raise.only", "Would create an issue in {project}.");

    /// <summary>The kind of issue a preview says a run would create.</summary>
    public static readonly TextEntry StepIssueType = new("step.jira.issue.type", "issue type", kind: TextKind.Label);

    /// <summary>The description a preview shows as a run would send it.</summary>
    public static readonly TextEntry StepIssueDescription = new("step.jira.issue.description", "issue description", kind: TextKind.Label);

    /// <summary>A raised issue's summary.</summary>
    public static readonly TextEntry RaiseSummary = new("jira.raise.summary", "{title}, {date}");

    /// <summary>A raised issue's summary, for a runbook given something at Run.</summary>
    public static readonly TextEntry RaiseSummaryGiven = new("jira.raise.summary.given", "{title} ({given}), {date}");

    /// <summary>A raised issue's summary without the day, for a runbook given something at Run.</summary>
    public static readonly TextEntry RaiseSummaryWith = new("jira.raise.summary.with", "{title} ({given})");

    /// <summary>A summary that is empty once its placeholders are filled.</summary>
    public static readonly TextEntry RaiseSummaryEmpty = new("jira.raise.summary.empty", "The issue's summary is empty once its placeholders are filled.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseSummaryEmptyHint = new("jira.raise.summary.empty.hint", "Add text to the step's summary besides placeholders for optional inputs.");

    /// <summary>The type requires a field a runbook can't set.</summary>
    public static readonly TextEntry RaiseUnsettable = new("jira.raise.unsettable", "{type} in {project} requires {fields}, which a runbook can't set.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseUnsettableHint = new("jira.raise.unsettable.hint", "Select another issue type, or make {fields} optional in Jira.");

    /// <summary>The type takes no labels, by which the app finds its issues.</summary>
    public static readonly TextEntry RaiseNoLabels = new("jira.raise.no.labels", "{type} in {project} doesn't take labels, which the app uses to find the issues it created.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNoLabelsHint = new("jira.raise.no.labels.hint", "Select another issue type, or add Labels to its create screen in Jira.");

    /// <summary>The type takes no priority, and the step sets one.</summary>
    public static readonly TextEntry RaiseNoPriority = new("jira.raise.no.priority", "{type} in {project} doesn't take a priority.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNoPriorityHint = new("jira.raise.no.priority.hint", "Set the step's priority to Project default in the builder, or remove it from the runbook file.");

    /// <summary>The type has no priority of the name given.</summary>
    public static readonly TextEntry RaisePriorityMissing = new("jira.raise.priority.missing", "{type} in {project} has no priority {priority}. Available priorities: {priorities}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaisePriorityMissingHint = new("jira.raise.priority.missing.hint", "Set the step's priority to one of these in the builder or the runbook file.");

    /// <summary>The type takes no assignee, and the step sets one.</summary>
    public static readonly TextEntry RaiseNoAssignee = new("jira.raise.no.assignee", "{type} in {project} doesn't take an assignee.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNoAssigneeHint = new("jira.raise.no.assignee.hint", "Set the step's assignee to Automatic in the builder, or remove it from the runbook file.");

    /// <summary>The type takes no description, and the step has one.</summary>
    public static readonly TextEntry RaiseNoDescription = new("jira.raise.no.description", "{type} in {project} doesn't take a description.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNoDescriptionHint = new("jira.raise.no.description.hint", "Select another issue type, or add Description to its create screen in Jira.");

    /// <summary>The type requires a description, and the step has none.</summary>
    public static readonly TextEntry RaiseNeedsDescription = new("jira.raise.needs.description", "{type} in {project} requires a description.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNeedsDescriptionHint = new("jira.raise.needs.description.hint", "Write a description, or include the check results.");

    /// <summary>The type requires a priority or an assignee, and the step leaves it to the project.</summary>
    public static readonly TextEntry RaiseNeeds = new("jira.raise.needs", "{type} in {project} requires {field}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry RaiseNeedsHint = new("jira.raise.needs.hint", "Set the step's {field} in the builder or the runbook file.");

    /// <summary>An issue type's ID that isn't one.</summary>
    public static readonly TextEntry IssueTypeIdBad = new("jira.issue.type.id.bad", "{id} isn't a valid issue type ID.");

    /// <summary>The project has no kind of issue of the name given.</summary>
    public static readonly TextEntry RaiseNoType = new("jira.raise.no.type", "Project {project} has no issue type {type}. Available issue types: {types}.");

    /// <summary>What to do about a kind of issue the project does not have.</summary>
    public static readonly TextEntry RaiseNoTypeHint = new("jira.raise.no.type.hint", "Set the step's issue type to one of these in the builder or the runbook file.");

    /// <summary>A label Jira would not take.</summary>
    public static readonly TextEntry RaiseLabelBad = new("jira.raise.label.bad", "\"{label}\" isn't a valid Jira label: labels can't contain spaces.");

    /// <summary>An assignee that is none a step can ask for.</summary>
    public static readonly TextEntry RaiseAssigneeBad = new("jira.raise.assignee.bad", "The step's assignee isn't valid.");

    /// <summary>What an assignee may be.</summary>
    public static readonly TextEntry RaiseAssigneeBadHint = new("jira.raise.assignee.bad.hint", "Use me, unassigned or an Atlassian account ID, or select the assignee in the builder.");

    /// <summary>The Jira check, when the site takes the token.</summary>
    public static readonly TextEntry StepChecked = new("step.jira.checked", "Signed in to {site} as {person}.");

    /// <summary>The Jira check, when no token is kept.</summary>
    public static readonly TextEntry StepNoToken = new("step.jira.no.token", "No API token saved for {site}.");

    /// <summary>What to do with no token kept, or one refused.</summary>
    public static readonly TextEntry StepTokenHint = new("step.jira.token.hint", "Add an API token on the Jira page, then select Re-run failed steps.");

    /// <summary>The Jira check, when the site refused the token or could not be asked.</summary>
    public static readonly TextEntry StepNotChecked = new("step.jira.not.checked", "Couldn't sign in to {site}: {problem}");

    /// <summary>A fact of the Jira check: who the token signs in as.</summary>
    public static readonly TextEntry StepPerson = new("step.jira.person", "signed in as", kind: TextKind.Label);

    /// <summary>An ask with nothing in it.</summary>
    public static readonly TextEntry AskNothing = new("jira.ask.nothing", "No changes: choose an assignee, status, labels or a comment.");

    /// <summary>An ask for two assignees.</summary>
    public static readonly TextEntry AskTwoAssignees = new("jira.ask.two.assignees", "An issue can have only one assignee.");

    /// <summary>A person named with a control character.</summary>
    public static readonly TextEntry AskPerson = new("jira.ask.person", "Enter the assignee's name or email address on one line.");

    /// <summary>A transition named with no status.</summary>
    public static readonly TextEntry AskViaAlone = new("jira.ask.via.alone", "A transition needs a status: enter the status it leads to.");

    /// <summary>A status that is not a name.</summary>
    public static readonly TextEntry AskStatus = new("jira.ask.status", "Enter the status name on one line, for example Done.");

    /// <summary>A transition that is not a name.</summary>
    public static readonly TextEntry AskVia = new("jira.ask.via", "Enter the transition name on one line, for example Start work.");

    /// <summary>A label that is not one.</summary>
    public static readonly TextEntry AskLabel = new("jira.ask.label", "{label} isn't a valid label: labels can't contain spaces and can be at most 255 characters.");

    /// <summary>A label both added and taken away.</summary>
    public static readonly TextEntry AskLabelBoth = new("jira.ask.label.both", "Labels can't be both added and removed: {labels}.");

    /// <summary>A change row's name.</summary>
    public static readonly TextEntry ChangeName = new("jira.change.name", "{key} {summary}");

    /// <summary>Nobody found to give issues to.</summary>
    public static readonly TextEntry PersonNone = new("jira.person.none", "No assignable user in {project} matches {text}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PersonNoneHint = new("jira.person.none.hint", "Enter the start of their name or their email address as Jira shows it. Users who hide their email address can only be found by name.");

    /// <summary>Several people found.</summary>
    public static readonly TextEntry PersonSeveral = new("jira.person.several", "{count} assignable users in {project} match {text}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PersonSeveralHint = new("jira.person.several.hint", "Enter more of the name, or the email address: {names}.");

    /// <summary>How many more people than are named.</summary>
    public static readonly TextEntry PersonMore = new("jira.person.more", "and {count} more");

    /// <summary>No transition to the status.</summary>
    public static readonly TextEntry MoveNone = new("jira.move.none", "{issue} has no transition from {from} to {to}.");

    /// <summary>No transition to the status by the one named.</summary>
    public static readonly TextEntry MoveNoneBy = new("jira.move.none.by", "{issue} has no transition {via} from {from} to {to}.");

    /// <summary>Where it can go instead.</summary>
    public static readonly TextEntry MoveNoneHint = new("jira.move.none.hint", "Available transitions: {ways}.");

    /// <summary>A way it can go.</summary>
    public static readonly TextEntry MoveWay = new("jira.move.way", "{to} ({name})");

    /// <summary>Nowhere it can go.</summary>
    public static readonly TextEntry MoveNowhere = new("jira.move.nowhere", "No transitions are available from this status for this account. This needs the Transition Issues permission in the project and a workflow that allows it.");

    /// <summary>Several transitions to the status.</summary>
    public static readonly TextEntry MoveSeveral = new("jira.move.several", "{issue} has {count} transitions from {from} to {to}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry MoveSeveralHint = new("jira.move.several.hint", "Enter the transition to use: {names}.");

    /// <summary>A transition whose screen needs a field.</summary>
    public static readonly TextEntry MoveNeeds = new("jira.move.needs", "{issue}: transition {move} requires {fields}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry MoveNeedsHint = new("jira.move.needs.hint", "Make this transition in Jira, where its screen asks for those fields.");

    /// <summary>A change refused for want of the project's permission.</summary>
    public static readonly TextEntry HintWrite = new("jira.hint.write", "Updating an issue requires the matching project permission (Add Comments, Assign Issues, Transition Issues or Edit Issues). Ask a Jira project admin.");
}
