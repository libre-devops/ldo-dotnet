using System.Windows;
using System.Windows.Controls;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class NarrowTests
{
    [TestMethod]
    [DataRow(999, 1000, 1.0, true)]
    [DataRow(1000, 1000, 1.0, false)]
    [DataRow(1064, 1000, 1.25, true)]
    [DataRow(1250, 1000, 1.25, false)]
    [DataRow(0, 1000, 1.0, false)]
    [DataRow(500, 0, 1.0, false)]
    public void A_view_is_narrow_below_a_width_that_grows_with_the_text_and_not_before_it_is_laid_out(double width, double below, double scale, bool narrow) =>
        Assert.AreEqual(narrow, Narrow.IsNarrowAt(width, below, scale));

    [TestMethod]
    public void A_view_laid_out_narrower_than_its_width_is_narrow_and_wider_is_not() => UiThreadHost.Run(() =>
    {
        Border view = new();
        Narrow.SetBelow(view, 500);
        Assert.IsFalse(Narrow.GetIs(view));

        Lay(view, 400);
        Assert.IsTrue(Narrow.GetIs(view));

        Lay(view, 600);
        Assert.IsFalse(Narrow.GetIs(view));
        Assert.AreEqual(500, Narrow.GetBelow(view));
    });

    [TestMethod]
    public void Larger_text_makes_the_same_width_narrow() => UiThreadHost.Run(() =>
    {
        Border view = new();
        view.Resources["Text.Scale"] = 1.0;
        Narrow.SetBelow(view, 500);
        Lay(view, 600);
        Assert.IsFalse(Narrow.GetIs(view));

        view.Resources["Text.Scale"] = 1.5;
        Assert.IsTrue(Narrow.GetIs(view));
    });

    [TestMethod]
    public void It_needs_a_view() => UiThreadHost.Run(() =>
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Narrow.GetBelow(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Narrow.SetBelow(null!, 1));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Narrow.GetIs(null!));
    });

    // A view laid out at a width, as a window lays out its page.
    private static void Lay(FrameworkElement view, double width)
    {
        view.Measure(new Size(width, 300));
        view.Arrange(new Rect(0, 0, width, 300));
        view.UpdateLayout();
    }
}
