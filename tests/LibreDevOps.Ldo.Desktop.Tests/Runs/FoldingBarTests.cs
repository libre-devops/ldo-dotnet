using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LibreDevOps.Ldo.Desktop.Runs;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Runs;

[TestClass]
public sealed class FoldingBarTests
{
    [TestMethod]
    [DataRow(1000, 250, 600, 210, false, false, DisplayName = "Wide: the middle wraps in the room left")]
    [DataRow(760, 250, 80, 210, false, false, DisplayName = "Short middle: on one line in less than its least room")]
    [DataRow(760, 250, 600, 210, false, true, DisplayName = "Long middle, little room: on a line of its own")]
    [DataRow(400, 250, 600, 210, true, true, DisplayName = "First and last too wide together: the last under the first, the middle under both")]
    [DataRow(400, 250, 0, 210, true, false, DisplayName = "Two parts too wide together: the last under the first")]
    [DataRow(300, 250, 0, 0, false, false, DisplayName = "One part: nothing to fold")]
    [DataRow(500, 250, 600, 0, false, true, DisplayName = "No last part: the middle has the rest of the line, or a line of its own")]
    public void A_bar_folds_only_where_its_parts_have_no_room_side_by_side(double bar, double first, double middle, double last, bool lastUnder, bool middleUnder) =>
        Assert.AreEqual((lastUnder, middleUnder), FoldingBar.Fold(bar, first, middle, last, gap: 16, middleWidth: 300));

    // With no least width asked, the middle part stays beside the others while there is any room
    // for it, and goes under rather than be drawn in none.
    [TestMethod]
    public void With_no_room_beside_the_others_the_middle_goes_under_whatever_its_least_width()
    {
        Assert.AreEqual((false, false), FoldingBar.Fold(600, 250, 100, 200, gap: 16, middleWidth: 0));
        Assert.AreEqual((false, true), FoldingBar.Fold(482, 250, 100, 200, gap: 16, middleWidth: 0));
    }

    [TestMethod]
    public void With_room_the_first_is_at_the_left_the_last_at_the_right_and_the_middle_between() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, Border first, Border middle, Border last) = Bar(new Border { Width = 600, Height = 20 });

        bar.Measure(new Size(1000, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));

        Assert.AreEqual((false, false), (bar.IsLastUnder, bar.IsMiddleUnder));
        Assert.AreEqual(new Size(1000, 36), bar.DesiredSize);
        Assert.AreEqual(new Rect(0, 0, 250, 36), LayoutInformation.GetLayoutSlot(first));
        Assert.AreEqual(new Rect(266, 0, 508, 36), LayoutInformation.GetLayoutSlot(middle));
        Assert.AreEqual(new Rect(790, 0, 210, 36), LayoutInformation.GetLayoutSlot(last));
    });

    // Given more height than it asked for, as a header of a least height gives it, the parts of one
    // line share all of it, so each is centred in the bar as a grid's row would have it.
    [TestMethod]
    public void On_one_line_the_parts_share_the_bars_whole_height() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, Border first, Border middle, Border last) = Bar(new Border { Width = 600, Height = 20 });

        bar.Measure(new Size(1000, double.PositiveInfinity));
        bar.Arrange(new Rect(0, 0, 1000, 50));

        Assert.AreEqual(new Rect(0, 0, 250, 50), LayoutInformation.GetLayoutSlot(first));
        Assert.AreEqual(new Rect(266, 0, 508, 50), LayoutInformation.GetLayoutSlot(middle));
        Assert.AreEqual(new Rect(790, 0, 210, 50), LayoutInformation.GetLayoutSlot(last));
    });

    [TestMethod]
    public void A_long_middle_with_little_room_goes_on_a_line_of_its_own_across_the_bar() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, Border first, Border middle, Border last) = Bar(new Border { MinWidth = 600, Height = 40 });

        bar.Measure(new Size(760, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));

        Assert.AreEqual((false, true), (bar.IsLastUnder, bar.IsMiddleUnder));
        Assert.AreEqual(new Size(760, 36 + 10 + 40), bar.DesiredSize);
        Assert.AreEqual(new Rect(0, 0, 250, 36), LayoutInformation.GetLayoutSlot(first));
        Assert.AreEqual(new Rect(550, 0, 210, 36), LayoutInformation.GetLayoutSlot(last));
        Assert.AreEqual(new Rect(0, 46, 760, 40), LayoutInformation.GetLayoutSlot(middle));
    });

    // Each part on a line of its own is given the bar's width: words wrap there, buttons in a wrap
    // panel go onto more lines, and nothing is drawn past the bar's edge.
    [TestMethod]
    public void Where_the_first_and_last_dont_fit_side_by_side_each_part_has_a_line_of_its_own() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, Border first, Border middle, Border last) = Bar(new Border { MinWidth = 600, Height = 40 });

        bar.Measure(new Size(400, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));

        Assert.AreEqual((true, true), (bar.IsLastUnder, bar.IsMiddleUnder));
        Assert.AreEqual(new Size(400, 36 + 10 + 30 + 10 + 40), bar.DesiredSize);
        Assert.AreEqual(new Rect(0, 0, 400, 36), LayoutInformation.GetLayoutSlot(first));
        Assert.AreEqual(new Rect(0, 46, 400, 30), LayoutInformation.GetLayoutSlot(last));
        Assert.AreEqual(new Rect(0, 86, 400, 40), LayoutInformation.GetLayoutSlot(middle));
    });

    // Before a run there is no report to copy: the summary has the rest of the line, to the edge.
    [TestMethod]
    public void A_collapsed_part_takes_no_room_and_no_gap() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, Border first, Border middle, Border last) = Bar(new Border { Width = 600, Height = 20 });
        last.Visibility = Visibility.Collapsed;

        bar.Measure(new Size(760, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));

        Assert.AreEqual((false, false), (bar.IsLastUnder, bar.IsMiddleUnder));
        Assert.AreEqual(new Rect(0, 0, 250, 36), LayoutInformation.GetLayoutSlot(first));
        Assert.AreEqual(new Rect(266, 0, 494, 36), LayoutInformation.GetLayoutSlot(middle));
    });

    [TestMethod]
    public void Words_in_the_middle_wrap_in_the_room_beside_the_others_and_across_the_bar_once_under_them() => UiThreadHost.Run(() =>
    {
        TextBlock words = new() { Text = string.Join(' ', Enumerable.Repeat("Fix the failed step, then select Re-run failed steps.", 4)), TextWrapping = TextWrapping.Wrap };
        (FoldingBar bar, _, _, _) = Bar(words);

        bar.Measure(new Size(1000, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));
        Assert.IsFalse(bar.IsMiddleUnder);
        Assert.IsLessThanOrEqualTo(508, words.ActualWidth);
        Assert.IsGreaterThan(36, words.ActualHeight, "Wrapped onto more than one line.");

        bar.Measure(new Size(700, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));
        Assert.IsTrue(bar.IsMiddleUnder);
        Assert.IsGreaterThan(508, words.ActualWidth);
        Assert.IsLessThanOrEqualTo(700, words.ActualWidth);
    });

    [TestMethod]
    public void Measured_without_a_limit_it_asks_for_one_line_of_all_its_parts_and_the_gaps() => UiThreadHost.Run(() =>
    {
        (FoldingBar bar, _, _, _) = Bar(new Border { Width = 600, Height = 20 });

        bar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.AreEqual(new Size(250 + 16 + 600 + 16 + 210, 36), bar.DesiredSize);
        Assert.AreEqual((false, false), (bar.IsLastUnder, bar.IsMiddleUnder));
    });

    // A fourth child is not one of its parts: it is given no room, rather than drawn over them.
    [TestMethod]
    public void A_child_past_the_three_parts_is_given_no_room() => UiThreadHost.Run(() =>
    {
        Border first = new() { Width = 100, Height = 20 };
        Border extra = new() { Width = 100, Height = 20 };
        Border last = new() { Width = 100, Height = 20 };
        FoldingBar bar = new() { Gap = 10 };
        _ = bar.Children.Add(first);
        _ = bar.Children.Add(new Border { Width = 100, Height = 20 });
        _ = bar.Children.Add(extra);
        _ = bar.Children.Add(last);

        bar.Measure(new Size(500, double.PositiveInfinity));
        bar.Arrange(new Rect(bar.DesiredSize));

        Assert.AreEqual(new Rect(), LayoutInformation.GetLayoutSlot(extra));
        Assert.AreEqual(new Rect(400, 0, 100, 20), LayoutInformation.GetLayoutSlot(last));
    });

    [TestMethod]
    public void An_empty_bar_takes_no_room() => UiThreadHost.Run(() =>
    {
        FoldingBar bar = new();

        bar.Measure(new Size(400, double.PositiveInfinity));
        bar.Arrange(new Rect(0, 0, 400, 0));

        Assert.AreEqual(new Size(400, 0), bar.DesiredSize);
    });

    // A bar as the run page has it: the run button, the summary, and the report's two buttons.
    private static (FoldingBar Bar, Border First, T Middle, Border Last) Bar<T>(T middle)
        where T : UIElement
    {
        Border first = new() { Width = 250, Height = 36 };
        Border last = new() { Width = 210, Height = 30 };
        FoldingBar bar = new() { Gap = 16, LineGap = 10, MiddleWidth = 300 };
        _ = bar.Children.Add(first);
        _ = bar.Children.Add(middle);
        _ = bar.Children.Add(last);
        return (bar, first, middle, last);
    }
}
