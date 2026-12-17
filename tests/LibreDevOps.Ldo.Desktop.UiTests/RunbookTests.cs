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

    // How the run stands, as the line beside the run button says.
    private string Summary() =>
        App.FindAll(DemoApp.Of(ControlType.Text)).Select(text => text.Current.Name).FirstOrDefault(name => name.Contains(" steps done", StringComparison.Ordinal)) ?? string.Empty;

    // Each step in the diagram, as a screen reader hears it: its name, then how it stands.
    private List<string> Steps() =>
        [.. Diagram().FindAll(TreeScope.Children, DemoApp.Of(ControlType.ListItem)).Cast<AutomationElement>().Select(step => step.Current.Name)];

    private AutomationElement Diagram() => App.Find(DemoApp.All(DemoApp.Of(ControlType.List), DemoApp.Named("workflow")), "the diagram");
}
