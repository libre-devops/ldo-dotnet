using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Words;

/// <summary>The Atlassian layer's sentences.</summary>
public static class AtlassianTexts
{
    /// <summary>A profile's name the app does not take.</summary>
    public static readonly TextEntry SettingsBadName = new("settings.atlassian.bad.name", "An Atlassian profile is named {name}, which the app does not take.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsBadNameHint = new("settings.atlassian.bad.name.hint", "Use letters, digits, dots, hyphens and underscores, starting with a letter or digit.");

    /// <summary>A default that is not a profile.</summary>
    public static readonly TextEntry SettingsNoDefault = new("settings.atlassian.no.default", "atlassian.default_profile names {name}, which is not a profile in the file.");

    /// <summary>No API token kept for a profile.</summary>
    public static readonly TextEntry TokenNone = new("atlassian.token.none", "There is no API token for Atlassian profile {profile}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry TokenNoneHint = new("atlassian.token.none.hint", "Make one at " + Jira.JiraApi.TokenPage + " and give it to the app. It is kept in your own credential store, never in the settings file.");

    /// <summary>What to do when the site does not take the email and token.</summary>
    public static readonly TextEntry HintNotAccepted = new("atlassian.hint.not.accepted", "The site did not take the email and API token together: check the profile's email, and that the token is current, and give the app a new one on the Jira page if it is not.");

    /// <summary>What to do when the account may not see something.</summary>
    public static readonly TextEntry HintNotAllowed = new("atlassian.hint.not.allowed", "The account can sign in but may not see this: ask for the project.");

    /// <summary>Something that is not an issue key.</summary>
    public static readonly TextEntry IssueKeyBad = new("jira.issue.key.bad", "{key} is not an issue key.");

    /// <summary>What an issue key looks like.</summary>
    public static readonly TextEntry IssueKeyBadHint = new("jira.issue.key.bad.hint", "An issue key is a project's key, a hyphen and a number, such as OPS-123.");

    /// <summary>A query holding a control character.</summary>
    public static readonly TextEntry QueryControl = new("jira.query.control", "A JQL query is text: it cannot hold control characters.");

    /// <summary>What a query looks like.</summary>
    public static readonly TextEntry QueryHint = new("jira.query.hint", "Write it on one line, such as project = OPS AND statusCategory != Done ORDER BY updated DESC.");

    /// <summary>Text that is not a project key.</summary>
    public static readonly TextEntry ProjectKeyBad = new("jira.project.key.bad", "{key} is not a project key.");

    /// <summary>What a project key looks like.</summary>
    public static readonly TextEntry ProjectKeyBadHint = new("jira.project.key.bad.hint", "A project key is letters, digits and underscores, starting with a letter, such as OPS.");

    /// <summary>A comment with nothing in it.</summary>
    public static readonly TextEntry CommentEmpty = new("jira.comment.empty", "A comment cannot be empty.");

    /// <summary>A comment holding a control character.</summary>
    public static readonly TextEntry CommentControl = new("jira.comment.control", "A comment is text: it cannot hold control characters.");

    /// <summary>A record's first line.</summary>
    public static readonly TextEntry RecordHeading = new("jira.record.heading", "{title}, {date}");

    /// <summary>A record's line for one check.</summary>
    public static readonly TextEntry RecordCheck = new("jira.record.check", "{name}: {summary}");

    /// <summary>A check's rows past those listed.</summary>
    public static readonly TextEntry RecordMore = new("jira.record.more", "and {count} more");

    /// <summary>A record's last line.</summary>
    public static readonly TextEntry RecordTotal = new("jira.record.total", "Checks: {checks}. Findings: {findings}.");

    /// <summary>Label: the Jira site.</summary>
    public static readonly TextEntry StepSite = new("step.jira.site", "site", kind: TextKind.Label);

    /// <summary>Label: the issue.</summary>
    public static readonly TextEntry StepIssue = new("step.jira.issue", "issue", kind: TextKind.Label);

    /// <summary>Label: what the step adds.</summary>
    public static readonly TextEntry StepAdds = new("step.jira.adds", "adds", kind: TextKind.Label);

    /// <summary>What the record step adds.</summary>
    public static readonly TextEntry StepAddsComment = new("step.jira.adds.comment", "a comment of what was found, once");

    /// <summary>Label: the issue's address.</summary>
    public static readonly TextEntry StepLink = new("step.jira.link", "link", kind: TextKind.Label);

    /// <summary>The record was added.</summary>
    public static readonly TextEntry StepRecorded = new("step.jira.recorded", "Added the record to {issue}. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue had the record already.</summary>
    public static readonly TextEntry StepAlready = new("step.jira.already", "{issue} has this record already, so nothing was sent. Checks: {checks}. Findings: {findings}.");

    /// <summary>The comment was not taken.</summary>
    public static readonly TextEntry StepRefused = new("step.jira.refused", "{issue} did not get the record: {problem}");

    /// <summary>The label of the project an issue is raised in.</summary>
    public static readonly TextEntry StepProject = new("step.jira.project", "project", kind: TextKind.Label);

    /// <summary>What raising an issue adds.</summary>
    public static readonly TextEntry StepAddsIssue = new("step.jira.adds.issue", "a new {type} of what was found, once a day");

    /// <summary>The issue was raised.</summary>
    public static readonly TextEntry StepRaised = new("step.jira.raised", "Raised {issue} in {project}. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue was raised today already.</summary>
    public static readonly TextEntry StepRaisedAlready = new("step.jira.raised.already", "{issue} was raised for this today already, so nothing was sent. Checks: {checks}. Findings: {findings}.");

    /// <summary>The issue was not taken.</summary>
    public static readonly TextEntry StepRaiseRefused = new("step.jira.raise.refused", "{project} did not take the issue: {problem}");

    /// <summary>A raised issue's summary.</summary>
    public static readonly TextEntry RaiseSummary = new("jira.raise.summary", "{title}, {date}");

    /// <summary>A raised issue's summary, for a runbook given something at Run.</summary>
    public static readonly TextEntry RaiseSummaryGiven = new("jira.raise.summary.given", "{title} ({given}), {date}");

    /// <summary>The project has no kind of issue of the name given.</summary>
    public static readonly TextEntry RaiseNoType = new("jira.raise.no.type", "{project} has no kind of issue called {type}. It has {types}.");

    /// <summary>What to do about a kind of issue the project does not have.</summary>
    public static readonly TextEntry RaiseNoTypeHint = new("jira.raise.no.type.hint", "Change the step's type, in the builder or the runbook's file, to one of those.");

    /// <summary>A label Jira would not take.</summary>
    public static readonly TextEntry RaiseLabelBad = new("jira.raise.label.bad", "\"{label}\" is not a label Jira takes: one word, with no spaces.");

    /// <summary>The Jira check, when the site takes the token.</summary>
    public static readonly TextEntry StepChecked = new("step.jira.checked", "{site} takes the token kept, as {person}.");

    /// <summary>The Jira check, when no token is kept.</summary>
    public static readonly TextEntry StepNoToken = new("step.jira.no.token", "No Jira token is kept for {site}.");

    /// <summary>What to do with no token kept, or one refused.</summary>
    public static readonly TextEntry StepTokenHint = new("step.jira.token.hint", "Give one on the Jira page, then run again from this step.");

    /// <summary>The Jira check, when the site refused the token or could not be asked.</summary>
    public static readonly TextEntry StepNotChecked = new("step.jira.not.checked", "{site} did not take the token kept: {problem}");

    /// <summary>A fact of the Jira check: who the token reads as.</summary>
    public static readonly TextEntry StepPerson = new("step.jira.person", "as", kind: TextKind.Label);

    /// <summary>An ask with nothing in it.</summary>
    public static readonly TextEntry AskNothing = new("jira.ask.nothing", "Nothing is asked: choose who gets them, a status, labels or a comment.");

    /// <summary>An ask for two assignees.</summary>
    public static readonly TextEntry AskTwoAssignees = new("jira.ask.two.assignees", "An issue goes to one person: you, or the one named.");

    /// <summary>A person named with a control character.</summary>
    public static readonly TextEntry AskPerson = new("jira.ask.person", "Name the person by the start of their name, or their email, on one line.");

    /// <summary>A transition named with no status.</summary>
    public static readonly TextEntry AskViaAlone = new("jira.ask.via.alone", "A transition is named only with the status it leads to.");

    /// <summary>A status that is not a name.</summary>
    public static readonly TextEntry AskStatus = new("jira.ask.status", "A status is a name on one line, such as Done.");

    /// <summary>A transition that is not a name.</summary>
    public static readonly TextEntry AskVia = new("jira.ask.via", "A transition is a name on one line, such as Start work.");

    /// <summary>A label that is not one.</summary>
    public static readonly TextEntry AskLabel = new("jira.ask.label", "{label} is not a label: a label is one word of at most 255 characters, with no spaces.");

    /// <summary>A label both added and taken away.</summary>
    public static readonly TextEntry AskLabelBoth = new("jira.ask.label.both", "A label cannot be both added and taken away: {labels}.");

    /// <summary>A change row's name.</summary>
    public static readonly TextEntry ChangeName = new("jira.change.name", "{key} {summary}");

    /// <summary>Nobody found to give issues to.</summary>
    public static readonly TextEntry PersonNone = new("jira.person.none", "Nobody who can be given issues in {project} matches {text}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PersonNoneHint = new("jira.person.none.hint", "Give the start of their name, or their email, as Jira shows it. An email its owner hides is not found by: use the name.");

    /// <summary>Several people found.</summary>
    public static readonly TextEntry PersonSeveral = new("jira.person.several", "{count} people who can be given issues in {project} match {text}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry PersonSeveralHint = new("jira.person.several.hint", "Give more of the name, or the email: {names}.");

    /// <summary>How many more people than are named.</summary>
    public static readonly TextEntry PersonMore = new("jira.person.more", "and {count} more");

    /// <summary>No transition to the status.</summary>
    public static readonly TextEntry MoveNone = new("jira.move.none", "{issue} cannot go from {from} to {to}.");

    /// <summary>No transition to the status by the one named.</summary>
    public static readonly TextEntry MoveNoneBy = new("jira.move.none.by", "{issue} cannot go from {from} to {to} by {via}.");

    /// <summary>Where it can go instead.</summary>
    public static readonly TextEntry MoveNoneHint = new("jira.move.none.hint", "From there it can go to: {ways}.");

    /// <summary>A way it can go.</summary>
    public static readonly TextEntry MoveWay = new("jira.move.way", "{to} (by {name})");

    /// <summary>Nowhere it can go.</summary>
    public static readonly TextEntry MoveNowhere = new("jira.move.nowhere", "Nothing moves it from there for this account: that takes Transition Issues in the project, and a workflow that allows it.");

    /// <summary>Several transitions to the status.</summary>
    public static readonly TextEntry MoveSeveral = new("jira.move.several", "{count} transitions take {issue} from {from} to {to}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry MoveSeveralHint = new("jira.move.several.hint", "Say which to take: {names}.");

    /// <summary>A transition whose screen needs a field.</summary>
    public static readonly TextEntry MoveNeeds = new("jira.move.needs", "{issue}: {move} will not go without {fields}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry MoveNeedsHint = new("jira.move.needs.hint", "Make that move in Jira, where its screen asks for them.");

    /// <summary>A change refused for want of the project's permission.</summary>
    public static readonly TextEntry HintWrite = new("jira.hint.write", "Changing an issue takes the project's own permission for it (Add Comments, Assign Issues, Transition Issues or Edit Issues): ask whoever administers the project.");
}
