using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.Desktop.Tests.Hunt;

[TestClass]
public sealed class HuntViewTests
{
    // The menu is never opened: that would put a window on the desktop. It is given the cell as its
    // target and laid out, as WPF does on a right-click, and its bindings are checked.
    [TestMethod]
    public void Each_result_cell_offers_the_pages_filter_and_copy_commands_on_a_right_click() => UiThreadHost.Run(() =>
    {
        HuntPageViewModel page = new(new OneTable(), "Devices");
        page.RunCommand.Execute(null);
        HuntView view = new() { DataContext = page };
        view.Measure(new Size(1100, 800));
        view.Arrange(new Rect(0, 0, 1100, 800));
        view.UpdateLayout();

        TextBlock cell = Descendants<TextBlock>(view).First(block => block.DataContext is ResultCell { Text: "web01" });
        ContextMenu menu = cell.ContextMenu!;
        menu.PlacementTarget = cell;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        List<MenuItem> items = [.. menu.Items.OfType<MenuItem>()];

        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(page, menu.DataContext);
        Assert.AreEqual("Show only rows with this value|Exclude rows with this value|Copy value", string.Join('|', items.Select(item => item.Header)));
        Assert.AreSame(page.ShowOnlyCommand, items[0].Command);
        Assert.AreSame(page.LeaveOutValueCommand, items[1].Command);
        Assert.AreSame(page.CopyValueCommand, items[2].Command);
        Assert.IsTrue(items.All(item => item.CommandParameter is ResultCell { Text: "web01", Column: 0 }));
        Assert.IsTrue(items[0].IsEnabled);
    });

    // Hunting's rows lead to no page, so a press on a cell leaves the focus where it was, as before
    // the table was shared: the query editor keeps Ctrl+Enter. The keyboard still reaches the cells.
    // Off screen a press that asked for the focus would be given the logical focus, which is checked.
    [TestMethod]
    public void A_press_on_a_result_cell_leaves_the_focus_where_it_was_and_the_keyboard_can_still_reach_it() => UiThreadHost.Run(() =>
    {
        HuntPageViewModel page = new(new OneTable(), "Devices");
        page.RunCommand.Execute(null);
        HuntView view = new() { DataContext = page };
        view.Measure(new Size(1100, 800));
        view.Arrange(new Rect(0, 0, 1100, 800));
        view.UpdateLayout();
        TextBlock cell = Descendants<TextBlock>(view).First(block => block.DataContext is ResultCell { Text: "web01" });
        DependencyObject scope = FocusManager.GetFocusScope(cell);
        FocusManager.SetFocusedElement(scope, null);

        cell.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseDownEvent });

        Assert.IsNull(FocusManager.GetFocusedElement(scope));
        Assert.IsTrue(cell.Focusable);
        Assert.IsNull(page.Table!.Chosen);
    });

    // Where the window is short for the page, as at a larger text size, the page scrolls: a turn of
    // the wheel over results that are all in sight scrolls it, rather than being kept by the table,
    // which has nothing to scroll.
    [TestMethod]
    public void A_turn_of_the_wheel_over_results_all_in_sight_scrolls_the_page() => UiThreadHost.Run(() =>
    {
        HuntPageViewModel page = new(new OneTable(), "Devices");
        page.RunCommand.Execute(null);
        HuntView view = new() { DataContext = page };
        view.Measure(new Size(1100, 500));
        view.Arrange(new Rect(0, 0, 1100, 500));
        view.UpdateLayout();
        ScrollViewer scroller = (ScrollViewer)view.FindName("Page");
        TextBlock cell = Descendants<TextBlock>(view).First(block => block.DataContext is ResultCell { Text: "web01" });
        MouseWheelEventArgs turn = new(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };

        cell.RaiseEvent(turn);
        view.UpdateLayout();

        Assert.IsGreaterThan(0.0, scroller.ScrollableHeight);
        Assert.IsTrue(turn.Handled);
        Assert.IsGreaterThan(0.0, scroller.VerticalOffset);
    });

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is T found)
            {
                yield return found;
            }

            foreach (T deeper in Descendants<T>(child))
            {
                yield return deeper;
            }
        }
    }

    private sealed class OneTable : IHuntRunner
    {
        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken) =>
            Task.FromResult(new HuntResult(["DeviceName"], [["web01"], ["web02"]], TimeSpan.Zero) { ColumnTypes = ["String"] });
    }
}
