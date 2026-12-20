using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Parts;

[TestClass]
public sealed class ListDetailsTests
{
    [TestMethod]
    [DataRow(1000, 300, 500, false, DisplayName = "Wide: the details beside the list")]
    [DataRow(816, 300, 500, false, DisplayName = "Just wide enough: beside")]
    [DataRow(815, 300, 500, true, DisplayName = "The list would be narrower than its least: under")]
    [DataRow(700, 0, 500, false, DisplayName = "Details of no width: beside")]
    public void The_details_go_under_the_list_only_where_beside_it_the_list_would_be_too_narrow(double width, double details, double list, bool under) =>
        Assert.AreEqual(under, ListDetails.IsUnderAt(width, details, list, gap: 16));

    // With room, the list keeps the rest of the width and the details are beside it, both as tall
    // as the room.
    [TestMethod]
    public void With_room_the_details_are_beside_the_list_at_their_width() => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150);

        panel.Measure(new Size(1000, 600));
        panel.Arrange(new Rect(0, 0, 1000, 600));

        Assert.IsFalse(panel.IsUnder);
        Assert.AreEqual(new Size(1000, 600), panel.DesiredSize);
        Assert.AreEqual(new Rect(0, 0, 684, 600), LayoutInformation.GetLayoutSlot(list));
        Assert.AreEqual(new Rect(700, 0, 300, 600), LayoutInformation.GetLayoutSlot(details));
        Assert.AreEqual(600, list.ActualHeight);
    });

    // Narrower, the details go under the list's rows at its whole width, with what they need up to
    // their most, and the list has the rest of the height.
    [TestMethod]
    public void Where_the_list_would_be_too_narrow_the_details_go_under_its_rows_at_the_whole_width() => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150);

        panel.Measure(new Size(700, 600));
        panel.Arrange(new Rect(0, 0, 700, 600));

        Assert.IsTrue(panel.IsUnder);
        Assert.AreEqual(new Rect(0, 0, 700, 450), LayoutInformation.GetLayoutSlot(list));
        Assert.AreEqual(new Rect(0, 450, 700, 150), LayoutInformation.GetLayoutSlot(details));

        (ListDetails tall, FrameworkElement few, FrameworkElement more) = Panel(details: 900, rows: 120);
        tall.Measure(new Size(700, 600));
        tall.Arrange(new Rect(0, 0, 700, 600));
        Assert.AreEqual(new Rect(0, 0, 700, 120), LayoutInformation.GetLayoutSlot(few));
        Assert.AreEqual(new Rect(0, 120, 700, 200), LayoutInformation.GetLayoutSlot(more));
    });

    // Given a share of the room in place of a width, the details keep their part of it as the panel
    // widens, as two columns of a grid would, and go under the list where its part would be less
    // than its least width.
    [TestMethod]
    public void With_a_share_the_details_take_that_part_of_the_room_beside_the_list() => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150);
        panel.DetailsShare = 0.45;

        panel.Measure(new Size(1016, 600));
        panel.Arrange(new Rect(0, 0, 1016, 600));
        Assert.IsFalse(panel.IsUnder);
        Assert.AreEqual(new Rect(0, 0, 550, 600), LayoutInformation.GetLayoutSlot(list));
        Assert.AreEqual(new Rect(566, 0, 450, 600), LayoutInformation.GetLayoutSlot(details));

        panel.Measure(new Size(900, 600));
        panel.Arrange(new Rect(0, 0, 900, 600));
        Assert.IsTrue(panel.IsUnder);
        Assert.AreEqual(new Rect(0, 0, 900, 450), LayoutInformation.GetLayoutSlot(list));
    });

    // In a page that scrolls it asks for the list's least height, and the details' share under it,
    // so the scrollers inside each still scroll.
    [TestMethod]
    public void Measured_with_no_limit_it_asks_for_the_lists_least_height_and_the_details_under_it() => UiThreadHost.Run(() =>
    {
        (ListDetails beside, _, _) = Panel(details: 900);
        beside.Measure(new Size(1000, double.PositiveInfinity));
        Assert.AreEqual(new Size(1000, 300), beside.DesiredSize);

        (ListDetails under, _, _) = Panel(details: 900);
        under.Measure(new Size(700, double.PositiveInfinity));
        Assert.AreEqual(new Size(700, 500), under.DesiredSize);

        (ListDetails few, _, _) = Panel(details: 40, rows: 120);
        few.Measure(new Size(700, double.PositiveInfinity));
        Assert.AreEqual(new Size(700, 160), few.DesiredSize);
    });

    // In a page that scrolls, as tall as the window (the run page's own way), the list fills what
    // the rest of the page leaves; with a few rows, it is only as tall as they are; in a short
    // window the page grows to the list's least height, and scrolls.
    [TestMethod]
    [DataRow(800, 900, 700, 800, DisplayName = "A tall window: the list fills the rest")]
    [DataRow(800, 120, 120, 800, DisplayName = "A few rows: only as tall as they are")]
    [DataRow(250, 900, 300, 400, DisplayName = "A short window: the page grows and scrolls")]
    public void In_a_page_that_scrolls_the_list_fills_the_rest_of_the_window_and_no_less_than_its_least(double window, double rows, double card, double page) => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150, rows: rows);
        details.Visibility = Visibility.Collapsed;
        ScrollViewer viewer = Page(panel, window);

        Assert.AreEqual(card, list.ActualHeight);
        Assert.AreEqual(page, viewer.ExtentHeight);
    });

    // A page that grows the list's rows, or opens the details under it, is measured again, as the
    // panel is measured with no limit in a page that scrolls; so the page grows to make room.
    [TestMethod]
    public void A_list_whose_rows_grow_or_whose_details_open_makes_the_page_grow() => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150, rows: 100);
        details.Visibility = Visibility.Collapsed;
        ScrollViewer viewer = Page(panel, 250, width: 700);
        Assert.AreEqual(250, viewer.ExtentHeight);

        ((Border)((ScrollViewer)((Border)list).Child).Content).Height = 250;
        viewer.UpdateLayout();
        Assert.AreEqual(350, viewer.ExtentHeight);

        details.Visibility = Visibility.Visible;
        viewer.UpdateLayout();
        Assert.IsTrue(panel.IsUnder);
        Assert.AreEqual(500, viewer.ExtentHeight);
        Assert.AreEqual(new Rect(0, 0, 700, 250), LayoutInformation.GetLayoutSlot(list));
        Assert.AreEqual(new Rect(0, 250, 700, 150), LayoutInformation.GetLayoutSlot(details));
    });

    // With nothing chosen the list has the whole width; with no rows either, it asks for nothing.
    [TestMethod]
    public void A_collapsed_part_takes_no_room() => UiThreadHost.Run(() =>
    {
        (ListDetails panel, FrameworkElement list, FrameworkElement details) = Panel(details: 150);
        details.Visibility = Visibility.Collapsed;

        panel.Measure(new Size(700, double.PositiveInfinity));
        panel.Arrange(new Rect(0, 0, 700, 300));

        Assert.IsFalse(panel.IsUnder);
        Assert.AreEqual(new Size(700, 300), panel.DesiredSize);
        Assert.AreEqual(new Rect(0, 0, 700, 300), LayoutInformation.GetLayoutSlot(list));

        list.Visibility = Visibility.Collapsed;
        panel.Measure(new Size(700, double.PositiveInfinity));
        Assert.AreEqual(new Size(700, 0), panel.DesiredSize);
    });

    // A page as the views lay one out: a scroller over all of it, its bar over the page as the
    // theme's is, at least as tall as the window, and in it a heading 100 high over the panel. Laid
    // out in a window of a height.
    private static ScrollViewer Page(ListDetails panel, double window, double width = 1000)
    {
        Grid rows = new() { RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition() } };
        Border heading = new() { Height = 100 };
        Grid.SetRow(panel, 1);
        _ = rows.Children.Add(heading);
        _ = rows.Children.Add(panel);
        ScrollViewer viewer = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = new Border { MinHeight = window, Child = rows } };
        viewer.Measure(new Size(width, window));
        viewer.Arrange(new Rect(0, 0, width, window));
        viewer.UpdateLayout();
        return viewer;
    }

    // A list of rows that scroll inside a card at its top, and details as tall as they say, at
    // most 200 under the list; the list's least width 500 and the details 300 wide.
    private static (ListDetails Panel, FrameworkElement List, FrameworkElement Details) Panel(double details, double rows = 900)
    {
        Border list = new() { VerticalAlignment = VerticalAlignment.Top, Child = new ScrollViewer { Content = new Border { Height = rows } } };
        Border shown = new() { VerticalAlignment = VerticalAlignment.Top, Child = new ScrollViewer { Content = new Border { Height = details } } };
        ListDetails panel = new() { DetailsWidth = 300, ListWidth = 500, ListHeight = 300, DetailsHeight = 200 };
        _ = panel.Children.Add(list);
        _ = panel.Children.Add(shown);
        return (panel, list, shown);
    }
}
