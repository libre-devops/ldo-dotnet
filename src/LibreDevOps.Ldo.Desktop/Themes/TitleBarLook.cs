using System.Windows.Media;

namespace LibreDevOps.Ldo.Desktop.Themes;

/// <summary>How the window's title bar is drawn, so that it matches the app.</summary>
/// <param name="Dark">Whether Windows draws it dark.</param>
/// <param name="Caption">Its colour, or Windows' own when null.</param>
/// <param name="Words">Its title's colour, or Windows' own when null.</param>
public sealed record TitleBarLook(bool Dark, Color? Caption, Color? Words)
{
    /// <summary>Windows' own: while its contrast theme is on, the app leaves the title bar to it.</summary>
    public static TitleBarLook WindowsOwn { get; } = new(Dark: false, Caption: null, Words: null);
}
