using System.Globalization;
using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// Larger text is chosen on the Settings page with the mouse, and words grow on the screen at once.
[TestClass]
public sealed class TextSizeTests : DemoTest
{
    [TestMethod]
    public void Larger_text_grows_the_words_on_the_screen_at_once_and_as_windows_puts_them_back()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");
        AutomationElement size = App.InSight(App.Find(DemoApp.Id("TextSize"), "the text size"));
        int windows = Percent(size);
        double before = size.Current.BoundingRectangle.Height;

        App.Click(DemoApp.Centre(App.InSight(App.Find(DemoApp.Id("TextLarger"), "the larger text button"))), "making text larger");
        App.Click(DemoApp.Centre(App.InSight(App.Find(DemoApp.Id("TextLarger"), "the larger text button"))), "making text larger again");
        int expected = Math.Min(200, ((windows / 10) + 2) * 10);
        App.WaitUntil(() => Percent(size) == expected, $"the text size at {expected}%");
        App.WaitUntil(() => size.Current.BoundingRectangle.Height > before, "the words drawn larger");
        Picture("larger");

        App.Click(DemoApp.Centre(App.InSight(App.Find(DemoApp.Named($"Use system size ({windows}%)"), "the as Windows button"))), "following Windows again");
        App.WaitUntil(() => Percent(size) == windows, $"the text size back at {windows}%");
    }

    private static int Percent(AutomationElement size) =>
        int.Parse(size.Current.Name.TrimEnd('%'), CultureInfo.InvariantCulture);
}
