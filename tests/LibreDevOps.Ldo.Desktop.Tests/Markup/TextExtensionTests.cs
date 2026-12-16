using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

[TestClass]
public sealed class TextExtensionTests
{
    [TestMethod]
    public void It_gives_the_text_that_has_the_id() => UiThreadHost.Run(() =>
    {
        TextExtension extension = new("hunt.title");

        Assert.AreEqual("hunt.title", extension.Id);
        Assert.AreEqual(AppTexts.HuntTitle.Format(), extension.ProvideValue(null!));
    });

    [TestMethod]
    public void An_id_no_text_has_is_an_error_that_names_it() => UiThreadHost.Run(() =>
    {
        KeyNotFoundException error = Assert.ThrowsExactly<KeyNotFoundException>(() => new TextExtension("hunt.nowhere").ProvideValue(null!));

        StringAssert.Contains(error.Message, "hunt.nowhere", StringComparison.Ordinal);
    });
}
