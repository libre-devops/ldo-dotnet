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
}
