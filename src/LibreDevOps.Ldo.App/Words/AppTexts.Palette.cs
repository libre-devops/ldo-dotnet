using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the command palette.</summary>
public static partial class AppTexts
{
    /// <summary>The palette's box, before anything is typed.</summary>
    public static readonly TextEntry PaletteHint = new("palette.hint", "Search pages and commands");

    /// <summary>How to use it.</summary>
    public static readonly TextEntry PaletteKeys = new("palette.keys", "Enter to run, arrow keys to select, Esc to close.");

    /// <summary>Nothing matches.</summary>
    public static readonly TextEntry PaletteNone = new("palette.none", "No results for {query}.");

    /// <summary>Going to a page.</summary>
    public static readonly TextEntry PaletteGo = new("palette.go", "Go to {name}");

    /// <summary>Where a page is: the list of pages.</summary>
    public static readonly TextEntry PalettePages = new("palette.pages", "pages", kind: TextKind.Label);

    /// <summary>Where the sign-in is: the header.</summary>
    public static readonly TextEntry PaletteAzure = new("palette.azure", "Azure", kind: TextKind.Label);

    /// <summary>Signing in.</summary>
    public static readonly TextEntry PaletteSignIn = new("palette.sign.in", "Sign in to Azure");

    /// <summary>Signing out.</summary>
    public static readonly TextEntry PaletteSignOut = new("palette.sign.out", "Sign out of Azure");

    /// <summary>Running a runbook.</summary>
    public static readonly TextEntry PaletteRun = new("palette.run", "Run {name}");

    /// <summary>Running the hunting query.</summary>
    public static readonly TextEntry PaletteHunt = new("palette.hunt", "Run hunting query");

    /// <summary>The palette's entry that opens the hunt picker.</summary>
    public static readonly TextEntry PaletteHuntPick = new("palette.hunt.pick", "Open hunt from library or history");

    /// <summary>The palette's entry for one of the team's hunts.</summary>
    public static readonly TextEntry PaletteHuntOpen = new("palette.hunt.open", "Open hunt: {name}");

    /// <summary>Reading the roles again.</summary>
    public static readonly TextEntry PalettePim = new("palette.pim", "Refresh PIM roles");

    /// <summary>Checking the Jira sign-in.</summary>
    public static readonly TextEntry PaletteJira = new("palette.jira", "Check Jira API token");
}
