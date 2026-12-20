using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// A runbook is scheduled on the Settings page with the mouse: Add schedule opens the form, a chip
// chooses the runbook and the form says what will happen; Add puts it in the list, and Remove
// takes it out again.
[TestClass]
public sealed class SchedulesTests : DemoTest
{
    [TestMethod]
    public void A_schedule_added_says_what_will_happen_and_remove_takes_it_out()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");

        Click("ScheduleAdd", "opening the form for a new schedule");
        App.Click(DemoApp.Centre(App.InSight(Choice("Windows 11 daily checks"))), "choosing the daily checks");
        App.WaitUntil(() => Explained().StartsWith("Windows 11 daily checks makes changes", StringComparison.Ordinal), "the form saying the daily checks will be offered");
        Picture("schedule-form");

        Click("ScheduleSave", "adding the schedule");
        AutomationElement remove = App.Find(DemoApp.All(DemoApp.Id("ScheduleRemove"), DemoApp.Named("Remove schedule: Windows 11 daily checks, 08:00, Mon to Fri")), "the schedule's Remove button");
        Picture("schedules");

        App.Click(DemoApp.Centre(App.InSight(remove)), "removing the schedule");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("ScheduleRemove")).Count == 0, "the schedule gone from the list");
    }

    private void Click(string id, string step) => App.Click(DemoApp.Centre(App.InSight(App.Find(DemoApp.Id(id), step))), step);

    private AutomationElement Choice(string name) =>
        App.Find(DemoApp.All(DemoApp.Id("ShiftRunbook"), DemoApp.Named(name)), $"the runbook '{name}' for the schedule");

    private string Explained() => App.Find(DemoApp.Id("ShiftExplained"), "what the schedule will do").Current.Name;
}
