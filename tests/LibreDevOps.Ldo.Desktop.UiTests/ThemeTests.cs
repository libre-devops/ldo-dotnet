using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// The theme and the code's colours are chosen on the Settings page with the mouse, and the whole
// window is drawn again at once: the rail is measured on the screen, light and then dark.
[TestClass]
public sealed class ThemeTests : DemoTest
{
    [TestMethod]
    public void Choosing_light_then_dark_draws_the_window_again_at_once()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");
        AutomationElement rail = App.Find(DemoApp.Id("Rail"), "the rail");

        App.Click(DemoApp.Centre(App.InSight(Choice("Theme", "Light"))), "choosing the light theme");
        App.WaitUntil(() => App.Lightness(rail) > 0.75, "the rail drawn light");
        Picture("light");

        App.Click(DemoApp.Centre(App.InSight(Choice("CodeColours", "Colour-blind safe"))), "choosing colour-blind safe code colours");
        App.WaitUntil(() => Chosen(Choice("CodeColours", "Colour-blind safe")), "colour-blind safe chosen");
        Picture("light-colour-safe");

        App.Click(DemoApp.Centre(App.InSight(Choice("Theme", "Dark"))), "choosing the dark theme");
        App.WaitUntil(() => App.Lightness(rail) < 0.25, "the rail drawn dark");
        Assert.IsTrue(Chosen(Choice("Theme", "Dark")));
        Assert.IsFalse(Chosen(Choice("Theme", "Light")));
        Picture("dark");
    }

    private AutomationElement Choice(string group, string name) =>
        App.Find(DemoApp.All(DemoApp.Id(group), DemoApp.Named(name)), $"the choice '{name}'");

    private static bool Chosen(AutomationElement choice) =>
        choice.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object pattern) && ((SelectionItemPattern)pattern).Current.IsSelected;
}
