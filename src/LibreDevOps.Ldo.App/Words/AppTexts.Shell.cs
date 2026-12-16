using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's own sentences. This part: the frame round every page.</summary>
public static partial class AppTexts
{
    /// <summary>The app's short name, as the prompt in the header band shows it.</summary>
    public static readonly TextEntry ShellName = new("shell.name", "ldo", kind: TextKind.Label);

    /// <summary>The maker's name, beside the prompt.</summary>
    public static readonly TextEntry ShellBrand = new("shell.brand", "Libre DevOps");

    /// <summary>The heading above the list of pages.</summary>
    public static readonly TextEntry ShellPages = new("shell.pages", "workspace", kind: TextKind.Label);

    /// <summary>What the search pill in the header band offers.</summary>
    public static readonly TextEntry ShellPalette = new("shell.palette", "Search commands");

    /// <summary>The keys that open the search.</summary>
    public static readonly TextEntry ShellPaletteKeys = new("shell.palette.keys", "Ctrl+K", kind: TextKind.Label);

    /// <summary>The badge in the header band in demo mode.</summary>
    public static readonly TextEntry ShellDemoBadge = new("shell.demo.badge", "demo", kind: TextKind.Label);

    /// <summary>The status bar's standing note in demo mode.</summary>
    public static readonly TextEntry ShellDemo = new("shell.demo", "Demo data: a made-up tenant. Nothing here is real, and nothing is sent.");

    /// <summary>The app's name and version, at the end of the status bar.</summary>
    public static readonly TextEntry ShellVersion = new("shell.version", "ldo-dotnet {version}", kind: TextKind.Label);
}
