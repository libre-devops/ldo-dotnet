using System.Windows;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Parts;

[TestClass]
public sealed class ResultGridTests
{
    // With nothing to draw, the table was left in the window at no size, and Windows' accessibility
    // rules failed the Hunting page before a query had run: an element on screen with no bounds.
    [TestMethod]
    public void The_table_takes_no_place_in_the_window_until_it_has_a_table_to_draw() => UiThreadHost.Run(() =>
    {
        ResultGrid grid = new();
        Visibility before = grid.Visibility;

        grid.Table = new ResultGridViewModel(["DeviceName"], [["pc-01"]]);
        grid.Measure(new Size(600, 400));
        grid.Arrange(new Rect(0, 0, 600, 400));
        grid.UpdateLayout();
        (Visibility Shown, bool Sized) drawn = (grid.Visibility, grid.ActualHeight > 0);

        grid.Table = null;

        Assert.AreEqual((Visibility.Collapsed, (Visibility.Visible, true), Visibility.Collapsed), (before, drawn, grid.Visibility));
    });
}
