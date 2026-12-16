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
}
