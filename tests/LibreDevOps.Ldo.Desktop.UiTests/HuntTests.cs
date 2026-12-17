using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// A hunt as a person runs one: the query in the editor, the button, the rows that come back.
[TestClass]
public sealed class HuntTests : DemoTest
{
    [TestMethod]
    public void The_query_shown_runs_and_its_rows_come_back_then_one_with_a_string_left_open_cannot_be_run()
    {
        App.Invoke(App.Line("RailPage", "Hunting"), "opening Hunting");
        AutomationElement run = RunButton();
        run.SetFocus();
        App.Click(DemoApp.Centre(run), "running the query shown");

        // The demo's sample: who signed in to the most devices, a.fraser among them.
        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.DataItem), DemoApp.Named("a.fraser")), "a row with a.fraser");
        Picture("rows");

        AutomationElement editor = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("KQL query")), "the editor"));
        App.Click(DemoApp.Centre(editor), "clicking into the editor");
        App.Keys("^a", "choosing the whole query");
        App.Type("DeviceLogonEvents | where AccountName == \"a.fraser", "typing a query with a string left open");
        App.WaitUntil(() => !RunButton().Current.IsEnabled, "Run query to be turned off");
        Picture("broken");
    }

    private AutomationElement RunButton() => App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run query")), "Run query");
}
