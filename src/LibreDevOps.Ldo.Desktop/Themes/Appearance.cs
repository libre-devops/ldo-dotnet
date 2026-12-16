using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.Desktop.Themes;

/// <summary>
/// Draws the app in the look chosen. It gives each colour's name its brush in the application's
/// resources, which every view takes by DynamicResource, so a change shows at once; and it follows
/// Windows (light or dark apps, a contrast theme) as that changes.
/// </summary>
public sealed class Appearance : IDisposable
{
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
        look = chosen;
        look.PropertyChanged += OnChosen;
        Paint();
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

        foreach (string name in (string[])["Bg.Base", "Bg.Raised", "Bg.Subtle", "Band.From", "Band.To"])
        {
            colours[name] = ground;
        }

        foreach (string name in (string[])["Glass.Fill", "Accent.Tint", "Success.Tint", "Warning.Tint", "Danger.Tint", "Info.Tint", "Neutral.Tint"])
        {
            colours[name] = Clear;
        }

        foreach (string name in (string[])["Accent", "Accent.Fill", "Accent.Fill.Hover", "Accent.Fill.Pressed"])
        {
            colours[name] = chosen;
        }

        colours["Text.Accent"] = Hex(SystemColors.HotTrackColor);
        colours["Text.OnAccent"] = Hex(SystemColors.HighlightTextColor);
        colours["Scrim"] = "#A0000000";
        colours["Scrim.Soft"] = "#60000000";
        return colours;
    }

    /// <summary>Draws the look followed, as Windows is set now.</summary>
    public void Paint()
    {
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
        Painted?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        windows.Changed -= OnWindowsChanged;
        look?.PropertyChanged -= OnChosen;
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
