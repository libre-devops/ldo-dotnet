using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Screens;

/// <summary>
/// Draws the MSIX package's logos: the header's prompt and cursor on its band. They are copied
/// into packaging/msix/Assets by just logos, as the docs pictures are.
/// </summary>
[TestClass]
public sealed class PackageLogoTests
{
    // The header's colours (Themes/Theme.xaml): Bg.Band, Text.Accent, Accent and Text.Primary.
    private static readonly Color BandFrom = Color.FromRgb(0x2b, 0x0a, 0x3d);
    private static readonly Color BandTo = Color.FromRgb(0x18, 0x04, 0x22);
    private static readonly Color Prompt = Color.FromRgb(0xa7, 0x8b, 0xfa);
    private static readonly Color Cursor = Color.FromRgb(0x8b, 0x5c, 0xf6);
    private static readonly Color Name = Color.FromRgb(0xf0, 0xf6, 0xfc);

    // The sizes Windows asks the 44 logo for, and its two forms: on a plate, and unplated.
    private static readonly int[] TargetSizes = [16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256];
    private static readonly string[] Forms = [string.Empty, "_altform-unplated"];

    [TestMethod]
    [DataRow("Square44x44Logo", 44)]
    [DataRow("StoreLogo", 50)]
    [DataRow("Square150x150Logo", 150)]
    public void A_square_logo_is_the_prompt_and_cursor_on_the_band(string name, int size) => UiThreadHost.Run(() =>
    {
        Picture drawn = Picture.Of(Square(size), size, size, "msix-" + name);

        Assert.IsGreaterThan(8, drawn.Colours);
        Assert.AreEqual("#000000", drawn.ColourAt(0, 0), "The corners are left clear, outside the band's rounding.");
    });

    // The taskbar, Start and a desktop shortcut take the 44 logo drawn for the size they show it
    // at, and the taskbar shows an unplated one as it is. Given only the 44 logo, Windows scales it
    // and draws it on a square of the person's accent colour, which shows at the band's corners.
    [TestMethod]
    public void The_taskbar_logo_is_drawn_at_each_size_windows_asks_for_and_unplated_too() => UiThreadHost.Run(() =>
    {
        foreach (int size in TargetSizes)
        {
            foreach (string form in Forms)
            {
                Picture drawn = Picture.Of(Square(size), size, size, $"msix-Square44x44Logo.targetsize-{size}{form}");

                Assert.IsGreaterThan(4, drawn.Colours, $"{size}{form}");
                Assert.IsTrue(size < 24 || drawn.ColourAt(0, 0) == "#000000", $"{size}{form}: the corners are left clear.");
            }
        }
    });

    [TestMethod]
    public void The_wide_logo_is_the_headers_name_prompt_and_cursor() => UiThreadHost.Run(() =>
    {
        Picture drawn = Picture.Of(Wide(), 310, 150, "msix-Wide310x150Logo");

        Assert.IsGreaterThan(8, drawn.Colours);
    });

    private static Border Square(int size)
    {
        double s = size;
        StackPanel mark = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        mark.Children.Add(Text(">", s * 0.5, Prompt));
        mark.Children.Add(new Border { Width = Math.Max(3, Math.Round(s * 0.13)), Height = Math.Round(s * 0.42), Margin = new Thickness(Math.Round(s * 0.05), 0, 0, 0), Background = new SolidColorBrush(Cursor) });
        return Band(mark, Math.Round(s * 0.2));
    }

    private static Border Wide()
    {
        StackPanel mark = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        mark.Children.Add(Text("ldo", 52, Name));
        TextBlock prompt = Text(">", 52, Prompt);
        prompt.Margin = new Thickness(18, 0, 0, 0);
        mark.Children.Add(prompt);
        mark.Children.Add(new Border { Width = 18, Height = 54, Margin = new Thickness(10, 0, 0, 0), Background = new SolidColorBrush(Cursor) });
        return Band(mark, 24);
    }

    private static Border Band(UIElement mark, double corner) => new()
    {
        CornerRadius = new CornerRadius(corner),
        Background = new LinearGradientBrush(BandFrom, BandTo, new Point(0, 0), new Point(1, 1)),
        Child = mark,
    };

    private static TextBlock Text(string text, double size, Color colour) => new()
    {
        Text = text,
        FontFamily = new FontFamily("Cascadia Mono, Cascadia Code, Consolas"),
        FontWeight = FontWeights.Bold,
        FontSize = size,
        Foreground = new SolidColorBrush(colour),
        VerticalAlignment = VerticalAlignment.Center,
    };
}
