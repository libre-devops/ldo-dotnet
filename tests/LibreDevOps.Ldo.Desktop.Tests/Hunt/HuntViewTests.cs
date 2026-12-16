using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Hunt;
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

        TextBlock cell = Descendants<TextBlock>(view).First(block => block.DataContext is HuntCell { Text: "web01" });
        ContextMenu menu = cell.ContextMenu!;
        menu.PlacementTarget = cell;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        List<MenuItem> items = [.. menu.Items.OfType<MenuItem>()];

        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(page, menu.DataContext);
        Assert.AreEqual("Show only rows with this value|Leave out rows with this value|Copy value", string.Join('|', items.Select(item => item.Header)));
        Assert.AreSame(page.ShowOnlyCommand, items[0].Command);
        Assert.AreSame(page.LeaveOutValueCommand, items[1].Command);
        Assert.AreSame(page.CopyValueCommand, items[2].Command);
        Assert.IsTrue(items.All(item => item.CommandParameter is HuntCell { Text: "web01", Column: 0 }));
        Assert.IsTrue(items[0].IsEnabled);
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
