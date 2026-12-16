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
    public static readonly TextEntry HintNotAccepted = new("atlassian.hint.not.accepted", "The site did not take the email and API token together: check the profile's email, and that the token is current. A refused token is forgotten, so give the app a new one.");

    /// <summary>What to do when the account may not see something.</summary>
    public static readonly TextEntry HintNotAllowed = new("atlassian.hint.not.allowed", "The account can sign in but may not see this: ask for the project.");

    /// <summary>Something that is not an issue key.</summary>
    public static readonly TextEntry IssueKeyBad = new("jira.issue.key.bad", "{key} is not an issue key.");

    /// <summary>What an issue key looks like.</summary>
    public static readonly TextEntry IssueKeyBadHint = new("jira.issue.key.bad.hint", "An issue key is a project's key, a hyphen and a number, such as OPS-123.");
}
