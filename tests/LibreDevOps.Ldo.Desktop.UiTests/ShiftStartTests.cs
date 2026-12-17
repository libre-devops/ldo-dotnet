using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// The runbook run, or offered, at the start of a shift is chosen on the Settings page with the
// mouse, and the page says what will happen.
[TestClass]
public sealed class ShiftStartTests : DemoTest
{
    [TestMethod]
    public void Choosing_a_runbook_for_the_shift_start_says_what_will_happen_and_off_turns_it_off()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");

        App.Click(DemoApp.Centre(App.InSight(Choice("Windows 11 daily checks"))), "choosing the daily checks");
        App.WaitUntil(() => Explained().StartsWith("Windows 11 daily checks changes something", StringComparison.Ordinal), "the page saying the daily checks will be offered");
        Picture("shift-start");

        App.Click(DemoApp.Centre(App.InSight(Choice("Off"))), "turning it off");
        App.WaitUntil(() => Explained().StartsWith("Off.", StringComparison.Ordinal), "the page saying it is off");
    }

    private AutomationElement Choice(string name) =>
        App.Find(DemoApp.All(DemoApp.Id("ShiftRunbook"), DemoApp.Named(name)), $"the runbook '{name}' for the shift start");

    private string Explained() => App.Find(DemoApp.Id("ShiftExplained"), "what the shift start will do").Current.Name;
}
