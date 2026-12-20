using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Desktop.Markup;

namespace LibreDevOps.Ldo.Desktop.Themes;

/// <summary>
/// Draws the app in the look chosen. It gives each colour's name its brush, each font's name its
/// font and each size its size in the application's resources, which every view takes by
/// DynamicResource, so a change shows at once; and it follows Windows (light or dark apps, a
/// contrast theme, its text size, whether things may move) as that changes.
/// </summary>
public sealed class Appearance : IDisposable
{
    /// <summary>The app's own fonts: for words, for headings, and for code.</summary>
    public const string TextFont = "Segoe UI Variable Text, Segoe UI";

    /// <summary>The app's own font for headings.</summary>
    public const string DisplayFont = "Segoe UI Variable Display, Segoe UI";

    /// <summary>The app's own font for code.</summary>
    public const string CodeFont = "Cascadia Mono, Cascadia Code, Consolas";

    // In a contrast theme: what is drawn in Windows' window colour, what is left clear, and what
    // takes its highlight.
    private static readonly string[] Grounds = ["Bg.Base", "Bg.Raised", "Bg.Subtle", "Band.From", "Band.To"];
    private static readonly string[] Clears = ["Glass.Fill", "Accent.Tint", "Success.Tint", "Warning.Tint", "Danger.Tint", "Info.Tint", "Neutral.Tint"];
    private static readonly string[] Accents = ["Accent", "Accent.Fill", "Accent.Fill.Hover", "Accent.Fill.Pressed"];

    private readonly ResourceDictionary resources;
    private readonly IWindowsLook windows;
    private AppearanceViewModel? look;

    /// <summary>Draws into a set of resources, as Windows is set.</summary>
    /// <param name="resources">The application's resources.</param>
    /// <param name="windows">What Windows is set to.</param>
    public Appearance(ResourceDictionary resources, IWindowsLook windows)
    {
        this.resources = resources ?? throw new ArgumentNullException(nameof(resources));
        this.windows = windows ?? throw new ArgumentNullException(nameof(windows));
        windows.Changed += OnWindowsChanged;
    }

    /// <summary>Raised once the colours have changed, for what is drawn outside the views: the title bar.</summary>
    public event EventHandler? Painted;

    /// <summary>How the title bar should be drawn to match.</summary>
    public TitleBarLook TitleBar { get; private set; } = TitleBarLook.WindowsOwn;

    /// <summary>Follows a look: draws it now, and again whenever it changes.</summary>
    /// <param name="chosen">The look chosen on the Settings page.</param>
    public void Follow(AppearanceViewModel chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        look?.PropertyChanged -= OnChosen;
        look?.Text.PropertyChanged -= OnText;
        look = chosen;
        look.PropertyChanged += OnChosen;
        look.Text.PropertyChanged += OnText;
        Paint();
    }

    /// <summary>
    /// Gives each font's name its font, and each size and width its own at a text size: Size.13 is
    /// 13 points at 100%, Line.20 a line of 20, Width.300 an element 300 wide and Column.112 a
    /// column 112 wide.
    /// </summary>
    /// <param name="resources">Where they go.</param>
    /// <param name="textFont">The words' font, or null for the app's own.</param>
    /// <param name="codeFont">The code's font, or null for the app's own.</param>
    /// <param name="size">The text size, in percent.</param>
    public static void PaintText(ResourceDictionary resources, string? textFont, string? codeFont, int size)
    {
        ArgumentNullException.ThrowIfNull(resources);
        resources["Font.Text"] = new FontFamily(textFont ?? TextFont);
        resources["Font.Display"] = new FontFamily(textFont ?? DisplayFont);
        resources["Font.Mono"] = new FontFamily(codeFont ?? CodeFont);
        double scale = size / 100.0;
        foreach (double points in TextViewModel.Sizes)
        {
            string name = points.ToString(CultureInfo.InvariantCulture);
            resources[$"Size.{name}"] = points * scale;
            resources[$"Line.{name}"] = Math.Round(points * scale);
        }

        resources["Text.Scale"] = scale;
        foreach (int height in TextViewModel.Heights)
        {
            resources[$"Height.{height}"] = Math.Round(height * scale);
        }

        foreach (int width in TextViewModel.Widths)
        {
            resources[$"Width.{width}"] = Math.Round(width * scale);
            resources[$"Column.{width}"] = new GridLength(Math.Round(width * scale));
        }
    }

    /// <summary>Gives every colour's name its brush, the header's band made from its two.</summary>
    /// <param name="resources">Where the brushes go.</param>
    /// <param name="colours">A colour for each name, as #RRGGBB or #AARRGGBB.</param>
    public static void Paint(ResourceDictionary resources, IReadOnlyDictionary<string, string> colours)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(colours);
        foreach ((string name, string colour) in colours)
        {
            resources[name] = BrushOf(colour);
        }

        LinearGradientBrush band = new(ColourOf(colours["Band.From"]), ColourOf(colours["Band.To"]), new Point(0, 0), new Point(1, 1));
        band.Freeze();
        resources["Bg.Band"] = band;
    }

    /// <summary>A frozen brush of a colour.</summary>
    /// <param name="colour">#RRGGBB or #AARRGGBB.</param>
    /// <returns>The brush.</returns>
    public static SolidColorBrush BrushOf(string colour)
    {
        SolidColorBrush brush = new(ColourOf(colour));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Windows' contrast theme: everything in its few colours, nothing tinted, as Windows asks of
    /// an app while one is on.
    /// </summary>
    /// <returns>A colour for every name.</returns>
    public static IReadOnlyDictionary<string, string> ContrastColours()
    {
        string ground = Hex(SystemColors.WindowColor);
        string words = Hex(SystemColors.WindowTextColor);
        string chosen = Hex(SystemColors.HighlightColor);
        const string Clear = "#00000000";
        Dictionary<string, string> colours = new(StringComparer.Ordinal);
        foreach (string name in Palettes.Names)
        {
            colours[name] = words;
        }

        foreach (string name in Grounds)
        {
            colours[name] = ground;
        }

        foreach (string name in Clears)
        {
            colours[name] = Clear;
        }

        foreach (string name in Accents)
        {
            colours[name] = chosen;
        }

        colours["Text.Accent"] = Hex(SystemColors.HotTrackColor);
        colours["Text.OnAccent"] = Hex(SystemColors.HighlightTextColor);
        colours["Scrim"] = "#A0000000";
        colours["Scrim.Soft"] = "#60000000";
        return colours;
    }

    /// <summary>Draws the look followed, as Windows is set now, and moves things only as Windows allows.</summary>
    public void Paint()
    {
        Motion.IsOn = windows.Animates;
        if (look is null)
        {
            return;
        }

        bool contrast = windows.HighContrast;
        Theme drawn = look.Theme switch
        {
            ThemeChoice.Light => Theme.Light,
            ThemeChoice.Dark => Theme.Dark,
            ThemeChoice.System => windows.AppsUseLight ? Theme.Light : Theme.Dark,
            _ => Theme.Dark,
        };
        IReadOnlyDictionary<string, string> colours = contrast ? ContrastColours() : Palettes.For(drawn, look.Code);
        Paint(resources, colours);
        TitleBar = contrast
            ? TitleBarLook.WindowsOwn
            : new TitleBarLook(drawn == Theme.Dark, ColourOf(colours["Band.From"]), ColourOf(colours["Text.Primary"]));
        look.Drawn = drawn;
        look.WindowsContrast = contrast;
        look.Text.WindowsSize = windows.TextSize;
        PaintText(resources, look.Text.TextFont.Family, look.Text.CodeFont.Family, look.Text.Size);
        Painted?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        windows.Changed -= OnWindowsChanged;
        look?.PropertyChanged -= OnChosen;
        look?.Text.PropertyChanged -= OnText;
    }

    private void OnText(object? sender, PropertyChangedEventArgs e)
    {
        if (look is not null && e.PropertyName is nameof(TextViewModel.TextFont) or nameof(TextViewModel.CodeFont) or nameof(TextViewModel.Size))
        {
            PaintText(resources, look.Text.TextFont.Family, look.Text.CodeFont.Family, look.Text.Size);
        }
    }

    private void OnChosen(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppearanceViewModel.Theme) or nameof(AppearanceViewModel.Code))
        {
            Paint();
        }
    }

    private void OnWindowsChanged(object? sender, EventArgs e) => Paint();

    private static Color ColourOf(string colour) => (Color)ColorConverter.ConvertFromString(colour);

    private static string Hex(Color colour) =>
        string.Create(CultureInfo.InvariantCulture, $"#{colour.R:x2}{colour.G:x2}{colour.B:x2}");
}
