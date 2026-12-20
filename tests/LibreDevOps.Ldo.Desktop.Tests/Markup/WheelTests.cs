using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class WheelTests
{
    [TestMethod]
    public void A_scroller_that_only_goes_sideways_passes_the_wheel_to_the_page() => UiThreadHost.Run(() =>
    {
        (Border page, ScrollViewer viewer) = Laid(wide: 600);
        int passed = 0;
        page.AddHandler(UIElement.MouseWheelEvent, new MouseWheelEventHandler((_, e) => passed += e.Delta));

        Assert.IsTrue(Wheel.Turn(viewer, -120, sideways: false));

        Assert.AreEqual(-120, passed);
        Assert.AreEqual(0, viewer.HorizontalOffset);
    });

    [TestMethod]
    public void Shift_with_the_wheel_scrolls_it_sideways() => UiThreadHost.Run(() =>
    {
        (_, ScrollViewer viewer) = Laid(wide: 600);

        Assert.IsTrue(Wheel.Turn(viewer, -120, sideways: true));
        viewer.UpdateLayout();

        Assert.AreEqual(120, viewer.HorizontalOffset);
    });

    [TestMethod]
    public void One_that_scrolls_down_itself_keeps_the_wheel_and_one_with_nothing_to_show_sideways_passes_it_on() => UiThreadHost.Run(() =>
    {
        (_, ScrollViewer tall) = Laid(wide: 100, high: 900);
        Assert.IsFalse(Wheel.Turn(tall, -120, sideways: false));

        (_, ScrollViewer narrow) = Laid(wide: 100);
        Assert.IsTrue(Wheel.Turn(narrow, -120, sideways: true));
    });

    [TestMethod]
    public void A_list_inside_it_that_scrolls_down_keeps_a_turn_over_it_and_the_rest_passes_it_on() => UiThreadHost.Run(() =>
    {
        Border heading = new() { Height = 30 };
        Border rows = new() { Height = 900 };
        ScrollViewer list = new() { Height = 150, Content = rows };
        ScrollViewer viewer = new()
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new StackPanel { Width = 600, Children = { heading, list } },
        };
        Wheel.SetPassOn(viewer, true);
        Border page = new() { Width = 300, Height = 200, Child = viewer };
        page.Measure(new Size(300, 200));
        page.Arrange(new Rect(0, 0, 300, 200));
        page.UpdateLayout();
        int passed = 0;
        page.AddHandler(UIElement.MouseWheelEvent, new MouseWheelEventHandler((_, e) => passed += e.Delta));

        Assert.IsFalse(TurnOver(rows).Handled);
        Assert.AreEqual(0, passed);
        Assert.IsTrue(TurnOver(heading).Handled);
        Assert.AreEqual(-120, passed);
    });

    [TestMethod]
    public void A_pane_that_goes_down_passes_the_wheel_to_the_page_while_all_it_holds_is_in_sight() => UiThreadHost.Run(() =>
    {
        Border details = new() { Height = 120 };
        ScrollViewer pane = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = details };
        Wheel.SetPassOn(pane, true);
        Border page = new() { Width = 300, Height = 200, Child = pane };
        page.Measure(new Size(300, 200));
        page.Arrange(new Rect(0, 0, 300, 200));
        page.UpdateLayout();
        int passed = 0;
        page.AddHandler(UIElement.MouseWheelEvent, new MouseWheelEventHandler((_, e) => passed += e.Delta));

        Assert.IsTrue(TurnOver(details).Handled);
        Assert.AreEqual(-120, passed);
    });

    [TestMethod]
    public void It_is_turned_on_and_off_and_needs_a_scroller() => UiThreadHost.Run(() =>
    {
        ScrollViewer viewer = new();

        Wheel.SetPassOn(viewer, true);
        Assert.IsTrue(Wheel.GetPassOn(viewer));
        Wheel.SetPassOn(viewer, false);
        Assert.IsFalse(Wheel.GetPassOn(viewer));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Wheel.Turn(null!, 1, sideways: false));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Wheel.GetPassOn(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Wheel.SetPassOn(null!, true));
    });

    // A turn of the wheel towards the person over an element, as the mouse sends it first.
    private static MouseWheelEventArgs TurnOver(UIElement element)
    {
        MouseWheelEventArgs turn = new(Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
        element.RaiseEvent(turn);
        return turn;
    }

    // A page 300 by 200 with a scroller over all of it, holding something of the size given.
    private static (Border Page, ScrollViewer Viewer) Laid(double wide, double high = 100)
    {
        ScrollViewer viewer = new()
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = high > 200 ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            Content = new Border { Width = wide, Height = high },
        };
        Wheel.SetPassOn(viewer, true);
        Border page = new() { Width = 300, Height = 200, Child = viewer };
        page.Measure(new Size(300, 200));
        page.Arrange(new Rect(0, 0, 300, 200));
        page.UpdateLayout();
        return (page, viewer);
    }
}
