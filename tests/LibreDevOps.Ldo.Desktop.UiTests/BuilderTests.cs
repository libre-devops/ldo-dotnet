using System.Windows;
using System.Windows.Automation;
using LibreDevOps.Ldo.Desktop.UiTests.Harness;

namespace LibreDevOps.Ldo.Desktop.UiTests;

[TestClass]
public sealed class BuilderTests : DemoTest
{
    // Every kind in Steps to add, as it lists them: a kind added later must be added here too.
    private static readonly string[] Blocks = ["Sign in", "Activate a PIM role", "Check incidents", "Devices gone quiet", "Hunt", "Tables gone quiet", "Defender for Cloud", "Read your PIM roles", "Check Jira", "Record in Jira"];

    [TestMethod]
    public void Each_step_clicked_in_steps_to_add_adds_one_step_and_a_second_sign_in_none()
    {
        OpenBuilder();
        CollectionAssert.AreEquivalent(Blocks, App.Names("BuilderBlock"), "Steps to add lists a kind this test does not click.");
        foreach (string block in Blocks)
        {
            int before = Steps();
            Click(block);
            App.WaitUntil(() => Steps() > before, $"a step added for {block}");
            Thread.Sleep(800);
            Assert.AreEqual(before + 1, Steps(), $"Clicking {block} added more than one step.");
            if (block == "Record in Jira")
            {
                Picture("jira-clicked");
            }
        }

        int now = Steps();
        Click("Sign in");
        Thread.Sleep(800);
        Assert.AreEqual(now, Steps(), "A runbook has one sign-in, first.");
    }

    [TestMethod]
    public void Record_in_jira_dragged_into_the_runbook_adds_one_step()
    {
        OpenBuilder();
        Click("Sign in");
        App.WaitUntil(() => Steps() == 1, "the sign-in step to drop under");
        int before = Steps();
        AutomationElement block = App.InSight(Block("Record in Jira"));
        block.SetFocus();
        Rect first = App.FindAll(DemoApp.Id("BuilderStepRemove"))[0].Current.BoundingRectangle;

        App.Drag(DemoApp.Centre(block), new Point(first.Left - 160, first.Top + (first.Height / 2)), "dragging Record in Jira under the sign-in");
        App.WaitUntil(() => Steps() > before, "the step dropped in");
        Thread.Sleep(1000);

        Picture("jira-dropped");
        Assert.AreEqual(before + 1, Steps(), "Dropping Record in Jira added more than one step.");
    }

    // A new runbook, with no steps.
    private void OpenBuilder()
    {
        App.Invoke(App.Line("RailPage", "My runbooks"), "opening My runbooks");
        _ = Block("Sign in");
        Assert.AreEqual(0, Steps(), "The builder opens on a new runbook.");
    }

    // Clicked with the mouse, as a person would: the drag that starts from the same press is what can go wrong.
    private void Click(string block)
    {
        AutomationElement button = App.InSight(Block(block));
        button.SetFocus();
        App.Click(DemoApp.Centre(button), $"clicking {block}");
    }

    // A kind of step in Steps to add.
    private AutomationElement Block(string name) => App.Find(DemoApp.All(DemoApp.Id("BuilderBlock"), DemoApp.Named(name)), $"the step '{name}' in Steps to add");

    private int Steps() => App.FindAll(DemoApp.Id("BuilderStepRemove")).Count;
}
