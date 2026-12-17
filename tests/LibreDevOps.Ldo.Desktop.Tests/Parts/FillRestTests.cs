using System.Windows;
using System.Windows.Controls;
using LibreDevOps.Ldo.Desktop.Parts;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Parts;

[TestClass]
public sealed class FillRestTests
{
    // In a page that scrolls, it asks for its least height and no more, however much it holds.
    [TestMethod]
    public void Measured_with_no_limit_it_asks_for_its_least_height_and_its_content_is_given_that() => UiThreadHost.Run(() =>
    {
        Border content = new() { Height = 900 };
        FillRest rest = new() { MinHeight = 300, Child = content };

        rest.Measure(new Size(400, double.PositiveInfinity));

        Assert.AreEqual(new Size(0, 300), rest.DesiredSize);
        Assert.AreEqual(300, content.DesiredSize.Height);
    });

    // Given a limit, as a tall window gives the rest of the page, it fills that: no more than its
    // content needs when that is less, but never less than its least height.
    [TestMethod]
    public void Measured_with_a_limit_it_takes_what_its_content_needs_up_to_the_limit() => UiThreadHost.Run(() =>
    {
        FillRest rest = new() { MinHeight = 300, Child = new Border { Height = 900 } };
        rest.Measure(new Size(400, 500));
        Assert.AreEqual(500, rest.DesiredSize.Height);

        FillRest small = new() { MinHeight = 300, Child = new Border { Height = 120 } };
        small.Measure(new Size(400, 500));
        Assert.AreEqual(300, small.DesiredSize.Height);

        FillRest empty = new() { MinHeight = 300 };
        empty.Measure(new Size(400, double.PositiveInfinity));
        Assert.AreEqual(300, empty.DesiredSize.Height);
    });

    // Laid out taller than it asked, it gives its content all of it.
    [TestMethod]
    public void Arranged_taller_than_it_asked_its_content_fills_it() => UiThreadHost.Run(() =>
    {
        Border content = new();
        FillRest rest = new() { MinHeight = 300, Child = content };
        rest.Measure(new Size(400, double.PositiveInfinity));

        rest.Arrange(new Rect(0, 0, 400, 640));

        Assert.AreEqual(640, content.ActualHeight);
    });
}
