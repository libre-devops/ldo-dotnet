using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LibreDevOps.Ldo.Desktop.Shell;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Shell;

[TestClass]
public sealed class CentredBarTests
{
    [TestMethod]
    [DataRow(2560, 200, 420, 1090, 380, DisplayName = "Wide: centred on the window, not between the sides")]
    [DataRow(1280, 100, 600, 276, 380, DisplayName = "One side wide: pushed over, clear of it")]
    [DataRow(960, 200, 420, 224, 292, DisplayName = "Narrow: shrunk to the room between")]
    [DataRow(500, 200, 420, 224, 0, DisplayName = "Too narrow: nothing drawn over the sides")]
    public void The_middle_is_centred_on_the_bar_while_there_is_room_and_never_over_a_side(double bar, double left, double right, double x, double width) =>
        Assert.AreEqual((x, width), CentredBar.Middle(bar, left, right, wanted: 380, gap: 24));

    [TestMethod]
    public void The_parts_are_laid_out_left_centred_and_right() => UiThreadHost.Run(() =>
    {
        Border left = new() { Width = 200 };
        Border middle = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
        Border right = new() { Width = 420 };
        CentredBar bar = new() { MiddleWidth = 380, Gap = 24, Height = 40 };
        _ = bar.Children.Add(left);
        _ = bar.Children.Add(middle);
        _ = bar.Children.Add(right);

        bar.Measure(new Size(2560, 40));
        bar.Arrange(new Rect(0, 0, 2560, 40));

        Assert.AreEqual(new Rect(0, 0, 200, 40), LayoutInformation.GetLayoutSlot(left));
        Assert.AreEqual(new Rect(1090, 0, 380, 40), LayoutInformation.GetLayoutSlot(middle));
        Assert.AreEqual(new Rect(2140, 0, 420, 40), LayoutInformation.GetLayoutSlot(right));
    });

    [TestMethod]
    public void Measured_without_a_limit_it_asks_for_all_three_and_the_gaps() => UiThreadHost.Run(() =>
    {
        CentredBar bar = new() { MiddleWidth = 300, Gap = 10 };
        _ = bar.Children.Add(new Border { Width = 50, Height = 20 });
        _ = bar.Children.Add(new Border());
        _ = bar.Children.Add(new Border { Width = 70, Height = 30 });

        bar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.AreEqual(new Size(440, 30), bar.DesiredSize);
    });

    [TestMethod]
    public void An_empty_bar_takes_no_room() => UiThreadHost.Run(() =>
    {
        CentredBar bar = new();

        bar.Measure(new Size(400, 40));
        bar.Arrange(new Rect(0, 0, 400, 40));

        Assert.AreEqual(new Size(400, 0), bar.DesiredSize);
    });
}
