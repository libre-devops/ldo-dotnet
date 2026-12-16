using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Demo.Words;

/// <summary>The sentences of the made-up tenant's runbook.</summary>
public static class DemoTexts
{
    /// <summary>The runbook's name.</summary>
    public static readonly TextEntry DailyName = new("demo.daily.name", "Windows 11 daily checks");

    /// <summary>What the runbook is for.</summary>
    public static readonly TextEntry DailyPurpose = new("demo.daily.purpose", "Signs in, activates the role the checks need, runs the three hunts side by side, and records what they found in Jira.");

    /// <summary>Step: the sign-in.</summary>
    public static readonly TextEntry SignInName = new("demo.signin.name", "Sign in to Azure");

    /// <summary>What the sign-in step is for.</summary>
    public static readonly TextEntry SignInPurpose = new("demo.signin.purpose", "Checks that the Azure sign-in is still good before anything else starts, so that no later step stops to ask for a password.");

    /// <summary>The sign-in is good.</summary>
    public static readonly TextEntry SignInDone = new("demo.signin.done", "Signed in as {account}.");

    /// <summary>Step: the role.</summary>
    public static readonly TextEntry PimName = new("demo.pim.name", "Activate Security Reader");

    /// <summary>What the role step is for.</summary>
    public static readonly TextEntry PimPurpose = new("demo.pim.purpose", "Activates the one role the hunts need, for as long as they take and no longer. A role that is already active is left alone.");

    /// <summary>The role is active.</summary>
    public static readonly TextEntry PimDone = new("demo.pim.done", "Security Reader is active for 1 hour.");

    /// <summary>Step: devices that are behind on fixes.</summary>
    public static readonly TextEntry UpdatesName = new("demo.updates.name", "Devices behind on fixes");

    /// <summary>What the fixes hunt is for.</summary>
    public static readonly TextEntry UpdatesPurpose = new("demo.updates.purpose", "Finds Windows 11 devices that are missing more than 25 security fixes.");

    /// <summary>Step: protection that is switched off.</summary>
    public static readonly TextEntry ProtectionName = new("demo.protection.name", "Protection switched off");

    /// <summary>What the protection hunt is for.</summary>
    public static readonly TextEntry ProtectionPurpose = new("demo.protection.purpose", "Finds Windows 11 devices where real-time protection is not on.");

    /// <summary>Step: new local administrators.</summary>
    public static readonly TextEntry AdminsName = new("demo.admins.name", "New local administrators");

    /// <summary>What the administrators hunt is for.</summary>
    public static readonly TextEntry AdminsPurpose = new("demo.admins.purpose", "Finds accounts added to a local Administrators group in the last day.");

    /// <summary>Step: the record.</summary>
    public static readonly TextEntry JiraName = new("demo.jira.name", "Record in Jira");

    /// <summary>What the record step is for.</summary>
    public static readonly TextEntry JiraPurpose = new("demo.jira.purpose", "Raises one issue that holds what the three hunts found, so that the day's checks are on record in the same place and the same shape every day.");

    /// <summary>The issue was raised.</summary>
    public static readonly TextEntry JiraDone = new("demo.jira.done", "Raised {issue} with {findings} findings from {checks} checks.");

    /// <summary>The Jira sign-in has run out.</summary>
    public static readonly TextEntry JiraExpired = new("demo.jira.expired", "The Jira sign-in has expired, so the issue was not raised.");

    /// <summary>What to do about the Jira sign-in.</summary>
    public static readonly TextEntry JiraExpiredHint = new("demo.jira.expired.hint", "Sign in to Jira again, then run again from this step. What the hunts found is kept. (In the demo the second try works.)");

    /// <summary>Label: the tenant.</summary>
    public static readonly TextEntry LabelTenant = new("demo.label.tenant", "tenant", kind: TextKind.Label);

    /// <summary>Label: the account.</summary>
    public static readonly TextEntry LabelAccount = new("demo.label.account", "account", kind: TextKind.Label);

    /// <summary>Label: the role.</summary>
    public static readonly TextEntry LabelRole = new("demo.label.role", "role", kind: TextKind.Label);

    /// <summary>Label: what the role covers.</summary>
    public static readonly TextEntry LabelScope = new("demo.label.scope", "scope", kind: TextKind.Label);

    /// <summary>Label: how long the role lasts.</summary>
    public static readonly TextEntry LabelLasts = new("demo.label.lasts", "lasts", kind: TextKind.Label);

    /// <summary>Label: the reason given.</summary>
    public static readonly TextEntry LabelReason = new("demo.label.reason", "reason", kind: TextKind.Label);

    /// <summary>Label: when the role ends.</summary>
    public static readonly TextEntry LabelEnds = new("demo.label.ends", "ends", kind: TextKind.Label);

    /// <summary>Label: the Jira site.</summary>
    public static readonly TextEntry LabelSite = new("demo.label.site", "site", kind: TextKind.Label);

    /// <summary>Label: the Jira project.</summary>
    public static readonly TextEntry LabelProject = new("demo.label.project", "project", kind: TextKind.Label);

    /// <summary>Label: the issue's summary line.</summary>
    public static readonly TextEntry LabelSummary = new("demo.label.summary", "summary", kind: TextKind.Label);

    /// <summary>Label: the issue raised.</summary>
    public static readonly TextEntry LabelIssue = new("demo.label.issue", "issue", kind: TextKind.Label);

    /// <summary>Label: the issue's address.</summary>
    public static readonly TextEntry LabelLink = new("demo.label.link", "link", kind: TextKind.Label);
}
