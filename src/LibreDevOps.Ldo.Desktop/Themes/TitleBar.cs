using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace LibreDevOps.Ldo.Desktop.Themes;

/// <summary>
/// Colours a window's title bar to match the app, through the desktop window manager. Windows 10
/// knows only dark or light, Windows 11 the colours too; an older Windows that knows none of it
/// says so, and keeps its own.
/// </summary>
public static partial class TitleBar
{
    // DWMWA_USE_IMMERSIVE_DARK_MODE, DWMWA_CAPTION_COLOR, DWMWA_TEXT_COLOR and DWMWA_COLOR_DEFAULT.
    private const int DarkMode = 20;
    private const int CaptionColour = 35;
    private const int WordsColour = 36;
    private const int WindowsOwn = unchecked((int)0xFFFFFFFF);

    /// <summary>Draws a window's title bar. A window not yet shown has none, and is left alone.</summary>
    /// <param name="window">The window.</param>
    /// <param name="look">How to draw it.</param>
    public static void Paint(Window window, TitleBarLook look)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(look);
        nint handle = new WindowInteropHelper(window).Handle;
        if (handle == 0)
        {
            return;
        }

        Set(handle, DarkMode, look.Dark ? 1 : 0);
        Set(handle, CaptionColour, look.Caption is { } caption ? Reference(caption) : WindowsOwn);
        Set(handle, WordsColour, look.Words is { } words ? Reference(words) : WindowsOwn);
    }

    // A COLORREF: red in the low byte, then green, then blue.
    private static int Reference(Color colour) => colour.R | (colour.G << 8) | (colour.B << 16);

    // What it answers is not looked at: a Windows that does not know an attribute keeps its own.
    private static void Set(nint window, int attribute, int value) => _ = DwmSetWindowAttribute(window, attribute, in value, sizeof(int));

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);
}
