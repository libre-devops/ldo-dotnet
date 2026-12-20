using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.Desktop.Themes;

namespace LibreDevOps.Ldo.Desktop.Tests.Themes;

[TestClass]
public sealed class AppearanceTests
{
    [TestMethod]
    public void A_view_already_drawn_takes_the_new_colours_when_the_theme_changes() => UiThreadHost.Run(() =>
    {
        (Border page, Border card) = Drawn();
        FakeWindows windows = new();
        using Appearance appearance = new(page.Resources, windows);
        AppearanceViewModel look = new(ThemeChoice.Dark);

        appearance.Follow(look);
        Assert.AreEqual(Palettes.For(Theme.Dark, CodeColours.App)["Bg.Raised"], Hex(card.Background));

        look.Theme = ThemeChoice.Light;
        Assert.AreEqual(Palettes.For(Theme.Light, CodeColours.App)["Bg.Raised"], Hex(card.Background));
        Assert.AreEqual(Theme.Light, look.Drawn);
        Assert.IsInstanceOfType<LinearGradientBrush>(page.Resources["Bg.Band"]);

        look.Code = CodeColours.ColourSafe;
        Assert.AreEqual(Palettes.For(Theme.Light, CodeColours.ColourSafe)["Syntax.Keyword"], Hex((Brush)page.Resources["Syntax.Keyword"]));
    });

    [TestMethod]
    public void As_windows_follows_windows_as_the_person_changes_it() => UiThreadHost.Run(() =>
    {
        (Border page, Border card) = Drawn();
        FakeWindows windows = new() { AppsUseLight = true };
        using Appearance appearance = new(page.Resources, windows);
        AppearanceViewModel look = new();
        int painted = 0;
        appearance.Painted += (_, _) => painted++;

        appearance.Follow(look);
        Assert.AreEqual((Theme.Light, false), (look.Drawn, appearance.TitleBar.Dark));

        windows.AppsUseLight = false;
        windows.Change();
        Assert.AreEqual((Theme.Dark, true), (look.Drawn, appearance.TitleBar.Dark));
        Assert.AreEqual(Palettes.For(Theme.Dark, CodeColours.App)["Bg.Raised"], Hex(card.Background));
        Assert.AreEqual(2, painted);
    });

    [TestMethod]
    public void Things_move_only_while_windows_lets_them_and_stop_when_it_no_longer_does() => UiThreadHost.Run(() =>
    {
        (Border page, _) = Drawn();
        FakeWindows windows = new() { Animates = true };
        using Appearance appearance = new(page.Resources, windows);
        try
        {
            appearance.Follow(new AppearanceViewModel());
            Assert.IsTrue(Motion.IsOn);

            windows.Animates = false;
            windows.Change();
            Assert.IsFalse(Motion.IsOn);
        }
        finally
        {
            Motion.IsOn = false;
        }
    });

    [TestMethod]
    public void A_contrast_theme_draws_in_windows_colours_and_leaves_the_title_bar_to_it() => UiThreadHost.Run(() =>
    {
        (Border page, Border card) = Drawn();
        FakeWindows windows = new() { HighContrast = true };
        using Appearance appearance = new(page.Resources, windows);
        AppearanceViewModel look = new(ThemeChoice.Light);

        appearance.Follow(look);

        Assert.IsTrue(look.WindowsContrast);
        Assert.AreEqual(SystemColors.WindowColor, ((SolidColorBrush)card.Background).Color);
        Assert.AreEqual(SystemColors.WindowTextColor, ((SolidColorBrush)page.Resources["Text.Primary"]).Color);
        Assert.AreEqual(0, ((SolidColorBrush)page.Resources["Accent.Tint"]).Color.A, "Nothing is tinted.");
        Assert.AreSame(TitleBarLook.WindowsOwn, appearance.TitleBar);
        CollectionAssert.AreEquivalent(Palettes.Names.ToArray(), Appearance.ContrastColours().Keys.ToArray());
    });

    [TestMethod]
    public void The_title_bar_takes_the_headers_colour_and_the_words_colour() => UiThreadHost.Run(() =>
    {
        (Border page, _) = Drawn();
        using Appearance appearance = new(page.Resources, new FakeWindows());

        appearance.Follow(new AppearanceViewModel(ThemeChoice.Dark));

        IReadOnlyDictionary<string, string> dark = Palettes.For(Theme.Dark, CodeColours.App);
        Assert.AreEqual(new TitleBarLook(true, (Color)ColorConverter.ConvertFromString(dark["Band.From"]), (Color)ColorConverter.ConvertFromString(dark["Text.Primary"])), appearance.TitleBar);
    });

    [TestMethod]
    public void Following_another_look_lets_the_first_go() => UiThreadHost.Run(() =>
    {
        (Border page, Border card) = Drawn();
        using Appearance appearance = new(page.Resources, new FakeWindows());
        AppearanceViewModel first = new(ThemeChoice.Dark);
        AppearanceViewModel second = new(ThemeChoice.Dark);

        appearance.Follow(first);
        appearance.Follow(second);
        first.Theme = ThemeChoice.Light;

        Assert.AreEqual(Palettes.For(Theme.Dark, CodeColours.App)["Bg.Raised"], Hex(card.Background));
    });

    [TestMethod]
    public void Once_let_go_neither_the_look_nor_windows_changes_anything() => UiThreadHost.Run(() =>
    {
        (Border page, Border card) = Drawn();
        FakeWindows windows = new();
        AppearanceViewModel look = new(ThemeChoice.System);
        using Appearance appearance = new(page.Resources, windows);
        appearance.Follow(look);

        appearance.Dispose();
        windows.AppsUseLight = true;
        windows.Change();
        look.Code = CodeColours.Plain;

        Assert.AreEqual(Palettes.For(Theme.Dark, CodeColours.App)["Bg.Raised"], Hex(card.Background));
    });

    [TestMethod]
    public void Nothing_is_drawn_before_a_look_is_followed_and_each_part_is_needed() => UiThreadHost.Run(() =>
    {
        ResourceDictionary resources = [];
        using Appearance appearance = new(resources, new FakeWindows());

        appearance.Paint();

        Assert.IsEmpty(resources.Keys.Cast<object>().ToArray());
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new Appearance(null!, new FakeWindows()));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new Appearance(resources, null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => appearance.Follow(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Appearance.Paint(null!, Palettes.For(Theme.Dark, CodeColours.App)));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Appearance.Paint(resources, null!));
    });

    [TestMethod]
    public void A_window_not_yet_shown_has_no_title_bar_to_draw() => UiThreadHost.Run(() =>
    {
        Window window = new();

        TitleBar.Paint(window, new TitleBarLook(true, Colors.Purple, Colors.White));

        _ = Assert.ThrowsExactly<ArgumentNullException>(() => TitleBar.Paint(null!, TitleBarLook.WindowsOwn));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => TitleBar.Paint(window, null!));
        window.Close();
    });

    [TestMethod]
    public void Windows_own_look_is_read_and_let_go() => UiThreadHost.Run(() =>
    {
        using WindowsLook windows = new(System.Windows.Threading.Dispatcher.CurrentDispatcher);

        // What this machine is set to is its own: only that reading it does not fail.
        _ = windows.AppsUseLight;
        Assert.AreEqual(SystemParameters.HighContrast, windows.HighContrast);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsLook(null!));
    });

    [TestMethod]
    public void Words_take_windows_text_size_and_the_fonts_chosen_and_follow_a_change() => UiThreadHost.Run(() =>
    {
        (Border page, _) = Drawn();
        TextBlock words = new();
        words.SetResourceReference(TextBlock.FontSizeProperty, "Size.13");
        words.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Text");
        ((Border)page.Child).Child = words;
        FakeWindows windows = new() { TextSize = 150 };
        using Appearance appearance = new(page.Resources, windows);
        TextViewModel text = new(() => ["Verdana", "Consolas"]);
        AppearanceViewModel look = new(text: text);

        appearance.Follow(look);
        Assert.AreEqual(19.5, words.FontSize);
        Assert.AreEqual(Appearance.TextFont, words.FontFamily.Source);

        text.TextFont = text.TextFonts.Single(font => font.Family == "Verdana");
        text.CodeFont = text.CodeFonts.Single(font => font.Family == "Consolas");
        text.LargerCommand.Execute(null);

        Assert.AreEqual(("Verdana", 20.8), (words.FontFamily.Source, Math.Round(words.FontSize, 1)));
        Assert.AreEqual("Consolas", ((FontFamily)page.Resources["Font.Mono"]).Source);
        Assert.AreEqual(Math.Round(20 * 1.6), (double)page.Resources["Line.20"]);
    });

    [TestMethod]
    public void The_apps_own_fonts_and_sizes_are_there_before_anything_is_chosen() => UiThreadHost.Run(() =>
    {
        ResourceDictionary resources = [];

        Appearance.PaintText(resources, textFont: null, codeFont: null, size: 100);

        Assert.AreEqual(Appearance.DisplayFont, ((FontFamily)resources["Font.Display"]).Source);
        Assert.AreEqual(Appearance.CodeFont, ((FontFamily)resources["Font.Mono"]).Source);
        Assert.IsTrue(TextViewModel.Sizes.All(size => Math.Abs((double)resources[$"Size.{size.ToString(System.Globalization.CultureInfo.InvariantCulture)}"] - size) < 1e-9));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Appearance.PaintText(null!, null, null, 100));
    });

    // A page with a card on it, the card taking its colour by name as the views do.
    private static (Border Page, Border Card) Drawn()
    {
        Border card = new();
        card.SetResourceReference(Border.BackgroundProperty, "Bg.Raised");
        Border page = new() { Child = card };
        return (page, card);
    }

    private static string Hex(Brush brush)
    {
        Color colour = ((SolidColorBrush)brush).Color;
        return $"#{colour.R:x2}{colour.G:x2}{colour.B:x2}";
    }

    private sealed class FakeWindows : IWindowsLook
    {
        public event EventHandler? Changed;

        public bool AppsUseLight { get; set; }

        public bool HighContrast { get; set; }

        public int TextSize { get; set; } = 100;

        public bool Animates { get; set; }

        public void Change() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
