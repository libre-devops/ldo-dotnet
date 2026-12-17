using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// The time zone times are shown in is chosen on the Settings page with the mouse: UTC, then
// Windows' own again.
[TestClass]
public sealed class TimesTests : DemoTest
{
    [TestMethod]
    public void Choosing_utc_then_as_windows_chooses_each_in_turn()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");

        App.Click(DemoApp.Centre(App.InSight(Choice("UTC"))), "choosing UTC");
        App.WaitUntil(() => Chosen(Choice("UTC")) && !Chosen(Choice("Local time")), "UTC chosen");
        Picture("utc");

        App.Click(DemoApp.Centre(App.InSight(Choice("Local time"))), "choosing Windows' own time zone");
        App.WaitUntil(() => Chosen(Choice("Local time")) && !Chosen(Choice("UTC")), "Windows' own chosen");
        StringAssert.StartsWith(App.Find(DemoApp.Id("TimesAbout"), "what the choice does").Current.Name, "Local time uses this device's time zone", StringComparison.Ordinal);
    }

    private AutomationElement Choice(string name) =>
        App.Find(DemoApp.All(DemoApp.Id("Times"), DemoApp.Named(name)), $"the time zone '{name}'");

    private static bool Chosen(AutomationElement choice) =>
        choice.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object pattern) && ((SelectionItemPattern)pattern).Current.IsSelected;
}
