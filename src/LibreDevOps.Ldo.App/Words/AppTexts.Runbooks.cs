using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: runbooks in the settings file.</summary>
public static partial class AppTexts
{
    /// <summary>A runbook's id the app does not take.</summary>
    public static readonly TextEntry SettingsRunbookBadId = new("settings.runbook.bad.id", "A runbook is named {name}, which the app does not take.");

    /// <summary>What a runbook's id looks like.</summary>
    public static readonly TextEntry SettingsRunbookBadIdHint = new("settings.runbook.bad.id.hint", "Use lower-case letters, digits and hyphens, starting with a letter or digit, such as windows-11-daily-checks.");

    /// <summary>Two steps with one id.</summary>
    public static readonly TextEntry SettingsStepTwice = new("settings.step.twice", "{key} is {id}, which an earlier step is already.");

    /// <summary>A step waiting for one that is not before it.</summary>
    public static readonly TextEntry SettingsStepAfter = new("settings.step.after", "{key} names {id}, which is not a step before it.");

    /// <summary>A Jira step with no Atlassian profile.</summary>
    public static readonly TextEntry SettingsStepNoJira = new("settings.step.no.jira", "{key} records in Jira, but there is no Atlassian profile to record with.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry SettingsStepNoJiraHint = new("settings.step.no.jira.hint", "Add an atlassian table to the settings file, as the Jira page shows, or take the step out.");

    /// <summary>A sign-in step's own name.</summary>
    public static readonly TextEntry StepSignInName = new("runbook.step.sign.in.name", "Sign in to Azure");

    /// <summary>A sign-in step's own purpose.</summary>
    public static readonly TextEntry StepSignInPurpose = new("runbook.step.sign.in.purpose", "Signs in as you, so that every step after it acts as you.");

    /// <summary>A PIM step's own name.</summary>
    public static readonly TextEntry StepPimName = new("runbook.step.pim.name", "Activate {role}");

    /// <summary>A PIM step's own purpose.</summary>
    public static readonly TextEntry StepPimPurpose = new("runbook.step.pim.purpose", "Activates the role the steps after it need, unless it is active already.");

    /// <summary>A hunt step's own purpose.</summary>
    public static readonly TextEntry StepHuntPurpose = new("runbook.step.hunt.purpose", "Runs a hunting query in Defender XDR.");

    /// <summary>A Jira step's own name.</summary>
    public static readonly TextEntry StepJiraName = new("runbook.step.jira.name", "Record in Jira");

    /// <summary>A Jira step's own purpose.</summary>
    public static readonly TextEntry StepJiraPurpose = new("runbook.step.jira.purpose", "Adds what the steps before it found to {issue} as a comment, unless one says the same already.");
}
