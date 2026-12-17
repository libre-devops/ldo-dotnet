using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the welcome page.</summary>
public static partial class AppTexts
{
    /// <summary>The welcome page's name in the list of pages.</summary>
    public static readonly TextEntry WelcomeName = new("welcome.name", "Welcome");

    /// <summary>The welcome page's prompt line.</summary>
    public static readonly TextEntry WelcomePrompt = new("welcome.prompt", "$ ldo profiles", kind: TextKind.Decoration);

    /// <summary>The welcome page's title.</summary>
    public static readonly TextEntry WelcomeTitle = new("welcome.title", "Add a profile to get started");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry WelcomeIntro = new("welcome.intro", "No profile found in the settings file. A profile uses the same keys as the ldo CLI and never contains secrets.");

    /// <summary>The label of the settings file's path.</summary>
    public static readonly TextEntry WelcomeFile = new("welcome.file", "settings file", kind: TextKind.Label);

    /// <summary>The label of the example.</summary>
    public static readonly TextEntry WelcomeExample = new("welcome.example", "settings.json", kind: TextKind.Label);

    /// <summary>What to do with the example.</summary>
    public static readonly TextEntry WelcomeSteps = new("welcome.steps", "Create this file at that path with your tenant ID, then restart the app. For browser sign-in, set \"auth\": \"interactive\" and the client_id of your app registration.");

    /// <summary>The demo's button.</summary>
    public static readonly TextEntry WelcomeDemo = new("welcome.demo", "Open the demo");

    /// <summary>What the demo is.</summary>
    public static readonly TextEntry WelcomeDemoNote = new("welcome.demo.note", "Opens a second window with sample tenant data. No requests are sent.");

    /// <summary>The form's heading.</summary>
    public static readonly TextEntry StarterTitle = new("welcome.starter.title", "new profile", kind: TextKind.Label);

    /// <summary>The profile name's label.</summary>
    public static readonly TextEntry StarterProfile = new("welcome.starter.profile", "Profile name");

    /// <summary>The tenant's label.</summary>
    public static readonly TextEntry StarterTenant = new("welcome.starter.tenant", "Tenant ID");

    /// <summary>Where to find the tenant's id.</summary>
    public static readonly TextEntry StarterTenantHint = new("welcome.starter.tenant.hint", "A GUID, shown on the Entra admin centre overview or by az account show.");

    /// <summary>The Azure CLI choice.</summary>
    public static readonly TextEntry StarterAzureCli = new("welcome.starter.azure.cli", "Sign in with Azure CLI");

    /// <summary>The browser choice.</summary>
    public static readonly TextEntry StarterBrowser = new("welcome.starter.browser", "Sign in with a browser");

    /// <summary>The client id's label.</summary>
    public static readonly TextEntry StarterClient = new("welcome.starter.client", "App registration client ID");

    /// <summary>The description's label.</summary>
    public static readonly TextEntry StarterDescription = new("welcome.starter.description", "Description (optional)");

    /// <summary>The Jira part's heading.</summary>
    public static readonly TextEntry StarterJira = new("welcome.starter.jira", "jira (optional)", kind: TextKind.Label);

    /// <summary>The Jira site's label.</summary>
    public static readonly TextEntry StarterJiraSite = new("welcome.starter.jira.site", "Site, such as contoso");

    /// <summary>The Jira email's label.</summary>
    public static readonly TextEntry StarterJiraEmail = new("welcome.starter.jira.email", "Atlassian account email");

    /// <summary>The preview's label.</summary>
    public static readonly TextEntry StarterPreview = new("welcome.starter.preview", "preview", kind: TextKind.Label);

    /// <summary>The write button.</summary>
    public static readonly TextEntry StarterWrite = new("welcome.starter.write", "Save and open");

    /// <summary>What the form never writes.</summary>
    public static readonly TextEntry StarterNote = new("welcome.starter.note", "The file contains no secrets. You enter the Jira API token on the Jira page, and Windows Credential Manager stores it.");

    /// <summary>A file appeared while the form was filled in.</summary>
    public static readonly TextEntry StarterThere = new("welcome.starter.there", "A settings file already exists at {path}. This form doesn't overwrite it.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterThereHint = new("welcome.starter.there.hint", "Reload settings to use it, or move it and try again.");

    /// <summary>The file could not be written.</summary>
    public static readonly TextEntry StarterNotWritten = new("welcome.starter.not.written", "Couldn't write the settings file to {path}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterNotWrittenHint = new("welcome.starter.not.written.hint", "Check you have write access to the folder, or create the file yourself as shown.");

    /// <summary>The file was written but the app could not open it yet.</summary>
    public static readonly TextEntry StarterNotOpened = new("welcome.starter.not.opened", "Saved the settings file, but couldn't reload settings: {reason}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterNotOpenedHint = new("welcome.starter.not.opened.hint", "Reload settings from the command palette (Ctrl+K), or restart the app.");
}
