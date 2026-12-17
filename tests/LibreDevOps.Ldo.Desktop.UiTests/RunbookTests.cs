using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// A runbook run as a person runs one: the button, the diagram, a step opened with a click.
[TestClass]
public sealed class RunbookTests : DemoTest
{
    // The demo's Jira token counts as expired at first, as a real one does after a while.
    [TestMethod]
    public void A_run_keeps_what_passed_when_jira_fails_and_runs_again_from_that_step_to_the_end()
    {
        App.Invoke(App.Line("RailPage", "Windows 11 daily checks"), "opening the daily checks");
        AutomationElement run = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run Windows 11 daily checks")), "the run button"));
        run.SetFocus();
        App.Click(DemoApp.Centre(run), "running the daily checks");
        App.WaitUntil(() => Summary().StartsWith("6 of 7 steps done", StringComparison.Ordinal), "the run to stop at Jira with the rest done");

        List<string> steps = Steps();
        Assert.HasCount(7, steps, string.Join(Environment.NewLine, steps));
        Assert.IsTrue(steps[6].StartsWith("Record in Jira, Failed", StringComparison.Ordinal), steps[6]);
        Assert.IsTrue(steps.Take(6).All(step => step.Contains(", Done in", StringComparison.Ordinal) || step.Contains(", Needs a look", StringComparison.Ordinal)), string.Join(Environment.NewLine, steps));
        Picture("jira-failed");

        // The step that failed is opened under the diagram by itself.
        AutomationElement again = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run again from this step")), "Run again from this step"));
        App.Click(DemoApp.Centre(again), "running again from the Jira step");
        App.WaitUntil(() => Summary().StartsWith("All 7 steps done", StringComparison.Ordinal), "every step done");

        Assert.IsTrue(Steps()[6].StartsWith("Record in Jira, Done", StringComparison.Ordinal), Steps()[6]);
        Picture("all-done");
    }

    // What a hunt step found goes on: its rows to the clipboard, its query to Hunting as the step ran it.
    [TestMethod]
    public void A_hunt_steps_rows_and_the_runs_report_are_copied_and_its_query_opens_in_hunting_from_the_run()
    {
        App.Invoke(App.Line("RailPage", "Windows 11 daily checks"), "opening the daily checks");
        AutomationElement run = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run Windows 11 daily checks")), "the run button"));
        run.SetFocus();
        App.Click(DemoApp.Centre(run), "running the daily checks");
        App.WaitUntil(() => Summary().StartsWith("6 of 7 steps done", StringComparison.Ordinal), "the run to stop at Jira with the rest done");

        AutomationElement admins = Diagram().FindAll(TreeScope.Children, DemoApp.Of(ControlType.ListItem)).Cast<AutomationElement>()
            .First(step => step.Current.Name.StartsWith("New local administrators", StringComparison.Ordinal));
        App.Click(DemoApp.Centre(App.InSight(admins)), "opening the new local administrators step");

        AutomationElement copy = App.InSight(App.Find(DemoApp.Id("RunCopyTable"), "Copy table"));
        App.Click(DemoApp.Centre(copy), "copying the step's table");
        _ = App.Find(DemoApp.Named("Copied 1 row, with its column names."), "the note that the row was copied");
        Picture("table-copied");

        AutomationElement report = App.InSight(App.Find(DemoApp.Id("RunCopyReport"), "Copy report"));
        App.Click(DemoApp.Centre(report), "copying the run's report");
        _ = App.Find(DemoApp.Named("Copied the run's report as Markdown, to paste into a ticket, a chat or a handover note."), "the note that the report was copied");

        AutomationElement open = App.InSight(App.Find(DemoApp.Id("RunOpenInHunting"), "Open in Hunting"));
        App.Click(DemoApp.Centre(open), "opening the step's query in Hunting");
        AutomationElement editor = App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("KQL query")), "the editor");
        App.WaitUntil(() => Text(editor).Contains("UserAccountAddedToLocalGroup", StringComparison.Ordinal), "the step's query in the editor");
        Picture("opened-in-hunting");
    }

    // A runbook that asks for a device runs only once it is typed in as a device name.
    [TestMethod]
    public void A_runbook_that_asks_for_a_device_runs_once_one_is_typed_in()
    {
        App.Invoke(App.Line("RailPage", "Look into a device"), "opening the device runbook");
        AutomationElement run = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run Look into a device")), "the run button"));
        Assert.IsFalse(run.Current.IsEnabled, "Nothing typed yet.");

        AutomationElement device = App.InSight(App.Find(DemoApp.Id("RunInput_device"), "the device field"));
        App.Click(DemoApp.Centre(device), "clicking into the device field");
        _ = App.WaitForKeyboard("RunInput_device");
        App.Type("lt-con-0142", "typing the device");
        App.WaitUntil(() => run.Current.IsEnabled, "Run to wait no longer");
        App.Click(DemoApp.Centre(App.InSight(run)), "running for the device");
        App.WaitUntil(() => Summary().StartsWith("All 4 steps done", StringComparison.Ordinal), "every step done");
        Picture("device-run");
    }

    // A check's results lead to the page that shows what it read: the incidents step to Incidents.
    [TestMethod]
    public void An_incidents_steps_open_incidents_shows_the_incidents_page()
    {
        App.Invoke(App.Line("RailPage", "Windows 11 daily checks"), "opening the daily checks");
        AutomationElement incidents = Diagram().FindAll(TreeScope.Children, DemoApp.Of(ControlType.ListItem)).Cast<AutomationElement>()
            .First(step => step.Current.Name.StartsWith("Open high incidents", StringComparison.Ordinal));
        App.Click(DemoApp.Centre(App.InSight(incidents)), "opening the incidents step");

        AutomationElement open = App.InSight(App.Find(DemoApp.All(DemoApp.Id("RunOpenPage"), DemoApp.Named("Open Incidents")), "Open Incidents"));
        App.Click(DemoApp.Centre(open), "opening the Incidents page from the step");

        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.Text), DemoApp.Named("The incident queue")), "the Incidents page's title");
        App.WaitUntil(() => App.FindAll(DemoApp.Id("RunOpenPage")).Count == 0, "the runbook page to give way to Incidents");
        Picture("opened-incidents");
    }

    private static string Text(AutomationElement element) =>
        element.TryGetCurrentPattern(ValuePattern.Pattern, out object pattern) ? ((ValuePattern)pattern).Current.Value : string.Empty;

    // How the run stands, as the line beside the run button says.
    private string Summary() =>
        App.FindAll(DemoApp.Of(ControlType.Text)).Select(text => text.Current.Name).FirstOrDefault(name => name.Contains(" steps done", StringComparison.Ordinal)) ?? string.Empty;

    // Each step in the diagram, as a screen reader hears it: its name, then how it stands.
    private List<string> Steps() =>
        [.. Diagram().FindAll(TreeScope.Children, DemoApp.Of(ControlType.ListItem)).Cast<AutomationElement>().Select(step => step.Current.Name)];

    private AutomationElement Diagram() => App.Find(DemoApp.All(DemoApp.Of(ControlType.List), DemoApp.Named("workflow")), "the diagram");
}
