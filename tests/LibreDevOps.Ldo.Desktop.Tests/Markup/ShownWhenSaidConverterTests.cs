using System.Globalization;
using System.Windows;
using LibreDevOps.Ldo.Desktop.Markup;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class ShownWhenSaidConverterTests
{
    private readonly ShownWhenSaidConverter converter = new();

    [TestMethod]
    [DataRow("Copied.", true)]
    [DataRow(" ", true)]
    [DataRow("", false)]
    [DataRow(null, false)]
    public void A_text_is_shown_only_while_it_says_something(string? text, bool shown) =>
        Assert.AreEqual(shown ? Visibility.Visible : Visibility.Collapsed, converter.Convert(text!, typeof(Visibility), null!, CultureInfo.InvariantCulture));

    [TestMethod]
    public void It_goes_one_way() =>
        _ = Assert.ThrowsExactly<NotSupportedException>(() => converter.ConvertBack(Visibility.Visible, typeof(string), null!, CultureInfo.InvariantCulture));
}
