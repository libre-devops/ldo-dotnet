using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// Jira issues changed together as a person changes them: searched, ticked, a comment typed, the
// plan reviewed, then sent.
[TestClass]
public sealed class JiraTests : DemoTest
{
    [TestMethod]
    public void Two_issues_found_and_ticked_get_a_comment_each_once_the_plan_is_reviewed_and_sent()
    {
        App.Invoke(App.Line("RailPage", "Jira"), "opening Jira");
        AutomationElement search = App.Find(DemoApp.Id("JiraSearch"), "Search");
        App.WaitUntil(() => search.Current.IsEnabled, "Jira signed in");
        App.Press("Search");
        App.Tick("Select SOC-1050: Renew the Defender API client secret before it ends");
        App.Tick("Select SOC-1049: Tune the impossible travel detection");
        App.Press("Edit 2 issues...");

        AutomationElement comment = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("Optional. Not added where the issue already has the same comment.")), "the comment"));
        App.Click(DemoApp.Centre(comment), "clicking into the comment");
        App.Type("Picked up in the morning checks", "typing a comment");
        App.Press("Review");
        Picture("planned");

        App.Press("Apply 2 changes");
        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.Text), DemoApp.Named("Applied 2 changes.")), "the changes sent");
        Picture("sent");
    }
}
