using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Desktop.Runs;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.Testing.Runbooks;

namespace LibreDevOps.Ldo.Desktop.Tests.Runs;

[TestClass]
public sealed class RunbookCanvasTests
{
    [TestMethod]
    public void Each_stage_is_a_column_and_a_lone_step_lines_up_with_the_middle_of_three() => UiThreadHost.Run(() =>
    {
        RunbookCanvas canvas = new();
        ContentControl first = Node(canvas, "first", stage: 0, lane: 0, lanes: 1);
        ContentControl top = Node(canvas, "top", stage: 1, lane: 0, lanes: 3);
        ContentControl middle = Node(canvas, "middle", stage: 1, lane: 1, lanes: 3);
        ContentControl bottom = Node(canvas, "bottom", stage: 1, lane: 2, lanes: 3);

        canvas.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        canvas.Arrange(new Rect(canvas.DesiredSize));

        Rect one = LayoutInformation.GetLayoutSlot(first);
        Rect two = LayoutInformation.GetLayoutSlot(middle);
        Assert.AreEqual(0, one.Left);
        Assert.IsGreaterThan(one.Right, two.Left);
        Assert.AreEqual(one.Top, two.Top);
        Assert.AreEqual(two.Left, LayoutInformation.GetLayoutSlot(top).Left);
        Assert.IsLessThan(two.Top, LayoutInformation.GetLayoutSlot(top).Top);
        Assert.IsGreaterThan(two.Top, LayoutInformation.GetLayoutSlot(bottom).Top);
        Assert.AreEqual(two.Right, canvas.DesiredSize.Width);
        Assert.AreEqual(LayoutInformation.GetLayoutSlot(bottom).Bottom, canvas.DesiredSize.Height);
    });

    [TestMethod]
    public void With_no_steps_it_takes_no_room() => UiThreadHost.Run(() =>
    {
        RunbookCanvas canvas = new() { Pulse = 3 };

        canvas.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.AreEqual(new Size(0, 0), canvas.DesiredSize);
        Assert.AreEqual(3, canvas.Pulse);
    });

    private static ContentControl Node(RunbookCanvas canvas, string id, int stage, int lane, int lanes)
    {
        ContentControl node = new() { DataContext = new RunbookStepViewModel(FakeStep.Passing(id), stage, lane, lanes) };
        canvas.Children.Add(node);
        return node;
    }
}
