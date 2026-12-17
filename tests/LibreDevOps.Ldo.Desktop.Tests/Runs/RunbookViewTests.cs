using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Desktop.Runs;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests.Runs;

[TestClass]
public sealed class RunbookViewTests
{
    // The menu is never opened: that would put a window on the desktop. It is given the step as its
    // target and laid out, as WPF does on a right-click, and its bindings are checked.
    [TestMethod]
    public void Each_step_offers_turning_it_off_on_a_right_click_and_says_turn_back_on_once_off() => UiThreadHost.Run(() =>
    {
        FakeTimeProvider clock = new();
        using RunHistory history = new(null);
        RunbookPageViewModel page = new(FakeStep.Book(FakeStep.Passing("pim"), FakeStep.Passing("hunt", "pim")), new RunbookRunner(clock), clock, history);
        RunbookView view = new() { DataContext = page };
        view.Measure(new Size(1200, 800));
        view.Arrange(new Rect(0, 0, 1200, 800));
        view.UpdateLayout();

        Grid card = Descendants<Grid>(view).First(grid => grid.ContextMenu is not null && grid.DataContext is RunbookStepViewModel { Id: "pim" });
        ContextMenu menu = card.ContextMenu!;
        menu.PlacementTarget = card;
        menu.Measure(new Size(400, 300));
        menu.Arrange(new Rect(0, 0, 400, 300));
        menu.UpdateLayout();
        MenuItem item = menu.Items.OfType<MenuItem>().Single();

        Assert.IsFalse(menu.IsOpen);
        Assert.AreSame(page, menu.DataContext);
        Assert.AreSame(page.TurnCommand, item.Command);
        Assert.AreSame(page.Steps[0], item.CommandParameter);
        Assert.AreEqual("Disable on this device", item.Header);

        page.TurnCommand.Execute(page.Steps[0]);
        menu.UpdateLayout();
        Assert.AreEqual("Enable", item.Header);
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
}
