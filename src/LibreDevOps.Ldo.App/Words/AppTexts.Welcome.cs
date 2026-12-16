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
    public static readonly TextEntry WelcomeTitle = new("welcome.title", "Add a profile to start");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry WelcomeIntro = new("welcome.intro", "The app opens a tenant from a profile in its settings file, and there is none yet. A profile holds the same keys as the CLI's, and never a secret.");

    /// <summary>The label of the settings file's path.</summary>
    public static readonly TextEntry WelcomeFile = new("welcome.file", "settings file", kind: TextKind.Label);

    /// <summary>The label of the example.</summary>
    public static readonly TextEntry WelcomeExample = new("welcome.example", "settings.json", kind: TextKind.Label);

    /// <summary>What to do with the example.</summary>
    public static readonly TextEntry WelcomeSteps = new("welcome.steps", "Write a file like this one there, with your tenant's id, then open the app again. A profile that signs in through a browser has \"auth\": \"interactive\" and the client_id of its app registration.");

    /// <summary>The demo's button.</summary>
    public static readonly TextEntry WelcomeDemo = new("welcome.demo", "Open the demo");

    /// <summary>What the demo is.</summary>
    public static readonly TextEntry WelcomeDemoNote = new("welcome.demo.note", "The demo opens a second window over a made-up tenant. Nothing in it is real, and nothing is sent.");

    /// <summary>The form's heading.</summary>
    public static readonly TextEntry StarterTitle = new("welcome.starter.title", "your first profile", kind: TextKind.Label);

    /// <summary>The profile name's label.</summary>
    public static readonly TextEntry StarterProfile = new("welcome.starter.profile", "Profile name");

    /// <summary>The tenant's label.</summary>
    public static readonly TextEntry StarterTenant = new("welcome.starter.tenant", "Tenant ID");

    /// <summary>Where to find the tenant's id.</summary>
    public static readonly TextEntry StarterTenantHint = new("welcome.starter.tenant.hint", "A GUID: the Entra admin centre's overview shows it, as does az account show.");

    /// <summary>The Azure CLI choice.</summary>
    public static readonly TextEntry StarterAzureCli = new("welcome.starter.azure.cli", "Sign in through the Azure CLI");

    /// <summary>The browser choice.</summary>
    public static readonly TextEntry StarterBrowser = new("welcome.starter.browser", "Sign in through a browser");

    /// <summary>The client id's label.</summary>
    public static readonly TextEntry StarterClient = new("welcome.starter.client", "App registration client ID");

    /// <summary>The description's label.</summary>
    public static readonly TextEntry StarterDescription = new("welcome.starter.description", "Description (optional)");

    /// <summary>The Jira part's heading.</summary>
    public static readonly TextEntry StarterJira = new("welcome.starter.jira", "jira (optional)", kind: TextKind.Label);

    /// <summary>The Jira site's label.</summary>
    public static readonly TextEntry StarterJiraSite = new("welcome.starter.jira.site", "Site, such as contoso");

    /// <summary>The Jira email's label.</summary>
    public static readonly TextEntry StarterJiraEmail = new("welcome.starter.jira.email", "Your Atlassian email");

    /// <summary>The preview's label.</summary>
    public static readonly TextEntry StarterPreview = new("welcome.starter.preview", "what will be written", kind: TextKind.Label);

    /// <summary>The write button.</summary>
    public static readonly TextEntry StarterWrite = new("welcome.starter.write", "Write it and open");

    /// <summary>What the form never writes.</summary>
    public static readonly TextEntry StarterNote = new("welcome.starter.note", "No secret goes in the file: the Jira token is asked for on the Jira page and kept by Windows.");

    /// <summary>A file appeared while the form was filled in.</summary>
    public static readonly TextEntry StarterThere = new("welcome.starter.there", "There is a settings file at {path} now, and the form never writes over one.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterThereHint = new("welcome.starter.there.hint", "Read the settings file again to open it, or move it away and write this one.");

    /// <summary>The file could not be written.</summary>
    public static readonly TextEntry StarterNotWritten = new("welcome.starter.not.written", "The settings file could not be written to {path}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterNotWrittenHint = new("welcome.starter.not.written.hint", "Check the folder can be written to, or write the file there yourself as shown.");

    /// <summary>The file was written but the app could not open it yet.</summary>
    public static readonly TextEntry StarterNotOpened = new("welcome.starter.not.opened", "The settings file is written, but was not read again yet: {reason}");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry StarterNotOpenedHint = new("welcome.starter.not.opened.hint", "Read the settings file again from the command palette (Ctrl+K), or open the app again.");
}
