using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the Jira page.</summary>
public static partial class AppTexts
{
    /// <summary>The Jira page's name in the list of pages.</summary>
    public static readonly TextEntry JiraName = new("jira.name", "Jira");

    /// <summary>The Jira page's prompt line.</summary>
    public static readonly TextEntry JiraPrompt = new("jira.prompt", "$ ldo jira whoami", kind: TextKind.Decoration);

    /// <summary>The Jira page's title.</summary>
    public static readonly TextEntry JiraTitle = new("jira.title", "Jira");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry JiraIntro = new("jira.intro", "Where the runbooks record what they found. The app reads and writes Jira as your own account, with an API token kept in your credential store, never in the settings file.");

    /// <summary>The state with no Atlassian profile.</summary>
    public static readonly TextEntry JiraStateNoProfile = new("jira.state.no.profile", "no profile", kind: TextKind.Label);

    /// <summary>The state with no token kept.</summary>
    public static readonly TextEntry JiraStateNoToken = new("jira.state.no.token", "needs an API token", kind: TextKind.Label);

    /// <summary>The state when the site refused the token.</summary>
    public static readonly TextEntry JiraStateRefused = new("jira.state.refused", "token refused", kind: TextKind.Label);

    /// <summary>The state when the site could not be asked.</summary>
    public static readonly TextEntry JiraStateFailed = new("jira.state.failed", "cannot reach the site", kind: TextKind.Label);

    /// <summary>Who the token reads as.</summary>
    public static readonly TextEntry JiraSignedInAs = new("jira.signed.in.as", "Signed in to {site} as {name}.");

    /// <summary>What to do with no profile.</summary>
    public static readonly TextEntry JiraNoProfile = new("jira.no.profile", "There is no Atlassian profile in the settings file. Add one like this, with your site and the email your API token belongs to, then open the app again.");

    /// <summary>The label of the site.</summary>
    public static readonly TextEntry JiraSite = new("jira.site", "site", kind: TextKind.Label);

    /// <summary>The label of the account.</summary>
    public static readonly TextEntry JiraAccount = new("jira.account", "account", kind: TextKind.Label);

    /// <summary>The label of the token box.</summary>
    public static readonly TextEntry JiraToken = new("jira.token", "API token", kind: TextKind.Label);

    /// <summary>Where a token comes from and where it goes.</summary>
    public static readonly TextEntry JiraTokenWhere = new("jira.token.where", "Make one at id.atlassian.com, under Security, API tokens. It is kept in your credential store as {name}, and forgotten if the site refuses it.");

    /// <summary>The button that keeps and checks a token.</summary>
    public static readonly TextEntry JiraTokenUse = new("jira.token.use", "Use this token");

    /// <summary>The button that forgets the token.</summary>
    public static readonly TextEntry JiraTokenForget = new("jira.token.forget", "Forget the token");

    /// <summary>The button that checks the sign-in again.</summary>
    public static readonly TextEntry JiraCheck = new("jira.check", "Check again");

    /// <summary>The label of the issue box.</summary>
    public static readonly TextEntry JiraIssue = new("jira.issue", "look up an issue", kind: TextKind.Label);

    /// <summary>The button that looks an issue up.</summary>
    public static readonly TextEntry JiraLookUp = new("jira.look.up", "Look up");

    /// <summary>The label of an issue's status.</summary>
    public static readonly TextEntry JiraIssueStatus = new("jira.issue.status", "status", kind: TextKind.Label);

    /// <summary>The label of an issue's assignee.</summary>
    public static readonly TextEntry JiraIssueAssignee = new("jira.issue.assignee", "assignee", kind: TextKind.Label);

    /// <summary>The label of when an issue changed.</summary>
    public static readonly TextEntry JiraIssueUpdated = new("jira.issue.updated", "updated", kind: TextKind.Label);
}
