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

    // Off until the person turns it on in Settings; then an operator with nothing after it stops the run,
    // and a column Defender's tables do not have is a warning that does not.
    [TestMethod]
    public void Microsofts_parser_turned_on_in_settings_checks_the_query_as_it_is_typed()
    {
        App.Invoke(App.Line("RailPage", "Settings"), "showing Settings");
        App.Tick("Check queries with Microsoft's KQL parser");
        Picture("parser-on");

        App.Invoke(App.Line("RailPage", "Hunting"), "opening Hunting");
        AutomationElement editor = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("KQL query")), "the editor"));
        App.Click(DemoApp.Centre(editor), "clicking into the editor");
        App.Keys("^a", "choosing the whole query");
        App.Type("DeviceLogonEvents | where", "typing an operator with nothing after it");
        App.WaitUntil(() => !RunButton().Current.IsEnabled, "Run query to be turned off");

        App.Type(" Colour == 1", "typing a column the table does not have");
        App.WaitUntil(() => RunButton().Current.IsEnabled, "Run query to be turned on again");
        _ = App.Find(DemoApp.Named("1 problem"), "the count of what the parser found");
        Picture("parser-warning");
    }

    // The query worked on here goes into the builder as a hunt step, ready to name and save.
    [TestMethod]
    public void A_query_used_in_a_runbook_opens_the_builder_with_it_as_a_hunt_step()
    {
        App.Invoke(App.Line("RailPage", "Hunting"), "opening Hunting");
        AutomationElement use = App.InSight(App.Find(DemoApp.Id("HuntUseInRunbook"), "Use in a runbook"));
        App.Click(DemoApp.Centre(use), "using the query in a runbook");

        AutomationElement query = App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("Query")), "the hunt step's query");
        App.WaitUntil(() => Text(query).Contains("DeviceLogonEvents", StringComparison.Ordinal), "the query in the builder");
        Picture("used-in-runbook");
    }

    private static string Text(AutomationElement element) =>
        element.TryGetCurrentPattern(ValuePattern.Pattern, out object pattern) ? ((ValuePattern)pattern).Current.Value : string.Empty;

    private AutomationElement RunButton() => App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Run query")), "Run query");
}
