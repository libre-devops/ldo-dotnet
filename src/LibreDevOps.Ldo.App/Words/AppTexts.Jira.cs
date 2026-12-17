using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the Jira page.</summary>
public static partial class AppTexts
{
    /// <summary>The Jira page's name in the list of pages.</summary>
    public static readonly TextEntry JiraName = new("jira.name", "Jira");

    /// <summary>The Jira page's prompt line.</summary>
    public static readonly TextEntry JiraPrompt = new("jira.prompt", "$ ldo jira whoami; ldo jira issues", kind: TextKind.Decoration);

    /// <summary>The Jira page's title.</summary>
    public static readonly TextEntry JiraTitle = new("jira.title", "Jira");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry JiraIntro = new("jira.intro", "Search, view and edit Jira issues. Signs in as your Atlassian account with an API token stored in Windows Credential Manager, not the settings file.");

    /// <summary>The state with no Atlassian profile.</summary>
    public static readonly TextEntry JiraStateNoProfile = new("jira.state.no.profile", "no profile", kind: TextKind.Label);

    /// <summary>The state with no token kept.</summary>
    public static readonly TextEntry JiraStateNoToken = new("jira.state.no.token", "no API token", kind: TextKind.Label);

    /// <summary>The state when the site refused the token.</summary>
    public static readonly TextEntry JiraStateRefused = new("jira.state.refused", "token rejected", kind: TextKind.Label);

    /// <summary>The state when the site could not be asked.</summary>
    public static readonly TextEntry JiraStateFailed = new("jira.state.failed", "can't reach site", kind: TextKind.Label);

    /// <summary>Who the token reads as.</summary>
    public static readonly TextEntry JiraSignedInAs = new("jira.signed.in.as", "Signed in to {site} as {name}.");

    /// <summary>What to do with no profile.</summary>
    public static readonly TextEntry JiraNoProfile = new("jira.no.profile", "No Atlassian profile in the settings file. Add one as shown below, with your site and the email address for your API token, then restart the app.");

    /// <summary>The label of the site.</summary>
    public static readonly TextEntry JiraSite = new("jira.site", "site", kind: TextKind.Label);

    /// <summary>The label of the account.</summary>
    public static readonly TextEntry JiraAccount = new("jira.account", "account", kind: TextKind.Label);

    /// <summary>The label of the token box.</summary>
    public static readonly TextEntry JiraToken = new("jira.token", "API token", kind: TextKind.Label);

    /// <summary>Where a token comes from and where it goes.</summary>
    public static readonly TextEntry JiraTokenWhere = new("jira.token.where", "Create one at id.atlassian.com under Security > API tokens. Stored in Windows Credential Manager as {name}, and removed if Jira rejects it.");

    /// <summary>The button that keeps and checks a token.</summary>
    public static readonly TextEntry JiraTokenUse = new("jira.token.use", "Save token");

    /// <summary>The button that forgets the token.</summary>
    public static readonly TextEntry JiraTokenForget = new("jira.token.forget", "Remove token");

    /// <summary>The button that checks the sign-in again.</summary>
    public static readonly TextEntry JiraCheck = new("jira.check", "Test connection");

    /// <summary>The label of the issue box.</summary>
    public static readonly TextEntry JiraIssue = new("jira.issue", "issue key", kind: TextKind.Label);

    /// <summary>The button that looks an issue up.</summary>
    public static readonly TextEntry JiraLookUp = new("jira.look.up", "Look up");

    /// <summary>The label of an issue's status.</summary>
    public static readonly TextEntry JiraIssueStatus = new("jira.issue.status", "status", kind: TextKind.Label);

    /// <summary>The label of an issue's assignee.</summary>
    public static readonly TextEntry JiraIssueAssignee = new("jira.issue.assignee", "assignee", kind: TextKind.Label);

    /// <summary>The label of when an issue changed.</summary>
    public static readonly TextEntry JiraIssueUpdated = new("jira.issue.updated", "updated", kind: TextKind.Label);

    /// <summary>The search's label.</summary>
    public static readonly TextEntry JiraSearchLabel = new("jira.search.label", "search issues", kind: TextKind.Label);

    /// <summary>The query box's hint.</summary>
    public static readonly TextEntry JiraSearchHint = new("jira.search.hint", "JQL, for example project = OPS AND statusCategory != Done ORDER BY updated DESC");

    /// <summary>The search button.</summary>
    public static readonly TextEntry JiraSearch = new("jira.search", "Search");

    /// <summary>The palette's entry for a search.</summary>
    public static readonly TextEntry PaletteJiraSearch = new("palette.jira.search", "Search Jira issues");

    /// <summary>How many to read, on a chip.</summary>
    public static readonly TextEntry JiraFirst = new("jira.first", "First {count}");

    /// <summary>The projects' label.</summary>
    public static readonly TextEntry JiraProjects = new("jira.projects", "projects", kind: TextKind.Label);

    /// <summary>The button that reads the projects.</summary>
    public static readonly TextEntry JiraProjectsRead = new("jira.projects.read", "Load projects");

    /// <summary>How many a search found.</summary>
    public static readonly TextEntry JiraFound = new("jira.found", "{count} issue found.", "{count} issues found.");

    /// <summary>A search that found more than were read.</summary>
    public static readonly TextEntry JiraFoundMore = new("jira.found.more", "Showing the first {count} issues. Refine the query or raise the limit.");

    /// <summary>A search that found nothing.</summary>
    public static readonly TextEntry JiraFoundNone = new("jira.found.none", "No issues match the query.");

    /// <summary>An issue no one has.</summary>
    public static readonly TextEntry JiraUnassigned = new("jira.unassigned", "Unassigned");

    /// <summary>A column, and a fact.</summary>
    public static readonly TextEntry JiraIssueKey = new("jira.issue.key", "key", kind: TextKind.Label);

    /// <summary>A column.</summary>
    public static readonly TextEntry JiraIssueSummary = new("jira.issue.summary", "summary", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssueType = new("jira.issue.type", "type", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssuePriority = new("jira.issue.priority", "priority", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssueProject = new("jira.issue.project", "project", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssueReporter = new("jira.issue.reporter", "reporter", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssueLabels = new("jira.issue.labels", "labels", kind: TextKind.Label);

    /// <summary>A fact.</summary>
    public static readonly TextEntry JiraIssueCreated = new("jira.issue.created", "created", kind: TextKind.Label);

    /// <summary>The change panel's title for one issue.</summary>
    public static readonly TextEntry JiraChangeTitle = new("jira.change.title", "Edit {key}: {summary}");

    /// <summary>The change panel's title for several.</summary>
    public static readonly TextEntry JiraChangeTitleMany = new("jira.change.title.many", "Edit {count} issues");

    /// <summary>The button that changes the issue shown.</summary>
    public static readonly TextEntry JiraChange = new("jira.change", "Edit...");

    /// <summary>The button that changes the issues ticked.</summary>
    public static readonly TextEntry JiraChangeTicked = new("jira.change.ticked", "Edit {count} issue...", "Edit {count} issues...");

    /// <summary>The tick's name.</summary>
    public static readonly TextEntry JiraTick = new("jira.tick", "Select to edit with other issues");

    /// <summary>The button that unticks them all.</summary>
    public static readonly TextEntry JiraUntick = new("jira.untick", "Clear selection");

    /// <summary>A label on the form.</summary>
    public static readonly TextEntry JiraChangeAssignee = new("jira.change.assignee", "Assignee", kind: TextKind.Label);

    /// <summary>A label on the form.</summary>
    public static readonly TextEntry JiraChangeStatus = new("jira.change.status", "Status", kind: TextKind.Label);

    /// <summary>A label on the form.</summary>
    public static readonly TextEntry JiraChangeLabels = new("jira.change.labels", "Labels", kind: TextKind.Label);

    /// <summary>A label on the form.</summary>
    public static readonly TextEntry JiraChangeComment = new("jira.change.comment", "Comment", kind: TextKind.Label);

    /// <summary>The person box's hint.</summary>
    public static readonly TextEntry JiraChangePersonHint = new("jira.change.person.hint", "Name or email address");

    /// <summary>A person chosen but not named.</summary>
    public static readonly TextEntry JiraChangePersonMissing = new("jira.change.person.missing", "Enter the assignee's name or email address, or choose another option.");

    /// <summary>The status box's hint.</summary>
    public static readonly TextEntry JiraChangeStatusHint = new("jira.change.status.hint", "Optional, for example Done");

    /// <summary>The transition box's hint.</summary>
    public static readonly TextEntry JiraChangeViaHint = new("jira.change.via.hint", "Transition, if more than one leads there");

    /// <summary>The labels to add box's hint.</summary>
    public static readonly TextEntry JiraChangeAddHint = new("jira.change.add.hint", "Labels to add, comma or space separated");

    /// <summary>The labels to take away box's hint.</summary>
    public static readonly TextEntry JiraChangeRemoveHint = new("jira.change.remove.hint", "Labels to remove");

    /// <summary>The comment box's hint.</summary>
    public static readonly TextEntry JiraChangeCommentHint = new("jira.change.comment.hint", "Optional. Not added where the issue already has the same comment.");

    /// <summary>While each is read.</summary>
    public static readonly TextEntry JiraChangeBusy = new("jira.change.busy", "Checking issues...");

    /// <summary>A change: who gets it.</summary>
    public static readonly TextEntry JiraToAssignee = new("jira.to.assignee", "assign to {name}");

    /// <summary>A change: nobody has it.</summary>
    public static readonly TextEntry JiraToNobody = new("jira.to.nobody", "unassign");

    /// <summary>A change: its status, and by which transition.</summary>
    public static readonly TextEntry JiraToStatus = new("jira.to.status", "transition to {status} ({move})");

    /// <summary>A change: labels added.</summary>
    public static readonly TextEntry JiraToLabelsAdded = new("jira.to.labels.added", "add labels {labels}");

    /// <summary>A change: labels taken away.</summary>
    public static readonly TextEntry JiraToLabelsRemoved = new("jira.to.labels.removed", "remove labels {labels}");

    /// <summary>A change: a comment.</summary>
    public static readonly TextEntry JiraToComment = new("jira.to.comment", "add comment");

    /// <summary>What sending does.</summary>
    public static readonly TextEntry JiraChangeOnce = new("jira.change.once", "Each issue is updated in order, one request per change: assignee, labels, status, then comment. Requests aren't retried if no response arrives. Jira notifies the issue's watchers of each change.");

    /// <summary>Some cannot be changed as asked.</summary>
    public static readonly TextEntry JiraChangeProblems = new("jira.change.problems", "Some issues can't be updated as requested.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry JiraChangeProblemsHint = new("jira.change.problems.hint", "See each issue for the reason. Leave them out to send the rest, or go back and edit the changes.");

    /// <summary>Nothing to change.</summary>
    public static readonly TextEntry JiraChangeNothing = new("jira.change.nothing", "No changes to send: every issue already matches.");

    /// <summary>What to do after a refusal.</summary>
    public static readonly TextEntry JiraChangeRefusedHint = new("jira.change.refused.hint", "See the issue for the reason, fix it, and review again. Changes already sent aren't sent again.");
}
