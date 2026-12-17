using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

// A role activated as a person activates one: the row's button, a reason typed, the plan
// reviewed, then sent.
[TestClass]
public sealed class PimTests : DemoTest
{
    [TestMethod]
    public void A_role_is_activated_from_its_row_with_a_reason_reviewed_then_sent()
    {
        App.Invoke(App.Line("RailPage", "PIM"), "opening PIM");
        App.Press("Activate Global Reader, Directory");

        AutomationElement reason = App.InSight(App.Find(DemoApp.All(DemoApp.Of(ControlType.Edit), DemoApp.Named("Reason")), "the reason"));
        App.Click(DemoApp.Centre(reason), "clicking into the reason");
        App.Type("Checking the sign-in logs", "typing a reason");
        App.Press("Review");
        Picture("planned");

        App.Press("Activate 1 role");
        _ = App.Find(DemoApp.All(DemoApp.Of(ControlType.Button), DemoApp.Named("Deactivate Global Reader, Directory")), "Global Reader active, to deactivate");
        Picture("active");
    }
}
