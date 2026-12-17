using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// Incidents changed together as a person changes them: ticked in the queue, a comment typed, the
// plan reviewed, then sent.
[TestClass]
public sealed class IncidentTests : DemoTest
{
    [TestMethod]
    public void Two_incidents_ticked_get_a_comment_each_once_the_plan_is_reviewed_and_sent()
    {
        App.Invoke(App.Line("RailPage", "Incidents"), "opening Incidents");
        App.Tick("Select Password spray against several accounts");
        App.Tick("Select Impossible travel activity");
        App.Press("Manage 2 incidents...");

        AutomationElement comment = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("Comment")), "the comment"));
        App.Click(DemoApp.Centre(comment), "clicking into the comment");
        App.Type("Looked at in the morning checks", "typing a comment");
        App.Press("Review");
        Picture("planned");

        App.Press("Apply 2 changes");
        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.Text), DemoApp.Named("Applied 2 changes.")), "the changes sent");
        Picture("sent");
    }
}
