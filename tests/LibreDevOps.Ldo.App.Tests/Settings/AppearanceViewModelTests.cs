using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class AppearanceViewModelTests
{
    [TestMethod]
    public void It_starts_as_windows_is_set_with_the_apps_own_code_colours()
    {
        AppearanceViewModel look = new();

        Assert.AreEqual((ThemeChoice.System, CodeColours.App), (look.Theme, look.Code));
        Assert.AreEqual("Use system setting", look.Themes.Single(option => option.IsChosen).Name);
        Assert.AreEqual("Default", look.Codes.Single(option => option.IsChosen).Name);
        Assert.IsTrue(look.Codes.All(option => option.About.Length > 0), "Each set of code colours says what it is.");
        Assert.IsTrue(look.Text.FollowsWindows);
        Assert.HasCount(1, look.Text.TextFonts, "No fonts were given: the app's own alone.");
        SpokenLines.AssertEachSaysWhatItIs(look);
    }

    [TestMethod]
    public void Choosing_an_option_changes_the_look_keeps_it_and_moves_the_radio_buttons()
    {
        List<(ThemeChoice, CodeColours)> kept = [];
        AppearanceViewModel look = new(ThemeChoice.Dark, keep: (theme, code) => kept.Add((theme, code)));
        List<string> told = [];
        look.Themes[0].PropertyChanged += (_, e) => told.Add(e.PropertyName!);

        look.Themes[1].IsChosen = true;
        look.Codes[2].IsChosen = true;

        Assert.AreEqual((ThemeChoice.Light, CodeColours.ColourSafe), (look.Theme, look.Code));
        CollectionAssert.AreEqual(new[] { (ThemeChoice.Light, CodeColours.App), (ThemeChoice.Light, CodeColours.ColourSafe) }, kept);
        CollectionAssert.Contains(told, nameof(LookOption<>.IsChosen));
        Assert.IsTrue(look.Themes[1].IsChosen);
        Assert.IsFalse(look.Themes[2].IsChosen);
    }

    [TestMethod]
    public void Clearing_a_radio_button_or_choosing_the_same_again_changes_nothing()
    {
        int kept = 0;
        AppearanceViewModel look = new(ThemeChoice.Light, keep: (_, _) => kept++);

        look.Themes[1].IsChosen = false;
        look.Theme = ThemeChoice.Light;
        look.Code = CodeColours.App;

        Assert.AreEqual(0, kept);
        Assert.AreEqual(ThemeChoice.Light, look.Theme);
    }

    [TestMethod]
    public void While_windows_contrast_theme_is_on_the_choices_make_no_difference()
    {
        AppearanceViewModel look = new();
        List<string> told = [];
        look.PropertyChanged += (_, e) => told.Add(e.PropertyName!);

        look.WindowsContrast = true;
        look.Drawn = Theme.Light;

        Assert.IsFalse(look.CanChoose);
        CollectionAssert.IsSubsetOf(new[] { nameof(AppearanceViewModel.WindowsContrast), nameof(AppearanceViewModel.CanChoose), nameof(AppearanceViewModel.Drawn) }, told);
    }

    [TestMethod]
    public void An_option_needs_to_know_what_is_chosen_and_how_to_choose()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new LookOption<Theme>(Theme.Dark, "Dark", null!, _ => { }));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new LookOption<Theme>(Theme.Dark, "Dark", () => Theme.Dark, null!));
    }
}
