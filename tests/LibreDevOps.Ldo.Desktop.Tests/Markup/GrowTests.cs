using System.Windows.Controls;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class GrowTests
{
    [TestMethod]
    public void A_width_at_100_percent_is_drawn_at_the_text_size_and_follows_a_change() => UiThreadHost.Run(() =>
    {
        TextBlock cell = new();
        Border page = new() { Child = cell };
        page.Resources["Text.Scale"] = 1.5;

        Grow.SetWidth(cell, 101);
        Assert.AreEqual(152, cell.Width);

        page.Resources["Text.Scale"] = 2.0;
        Assert.AreEqual(202, cell.Width);

        Grow.SetWidth(cell, 40);
        Assert.AreEqual((40.0, 80.0), (Grow.GetWidth(cell), cell.Width));
    });

    [TestMethod]
    public void Without_a_text_size_it_is_drawn_as_given_and_none_given_is_as_wide_as_it_needs() => UiThreadHost.Run(() =>
    {
        TextBlock cell = new();

        Grow.SetWidth(cell, 120);
        Assert.AreEqual(120, cell.Width);

        Grow.SetWidth(cell, double.NaN);
        Assert.IsTrue(double.IsNaN(cell.Width));
    });

    [TestMethod]
    public void It_needs_an_element()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Grow.GetWidth(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Grow.SetWidth(null!, 1));
    }
}
