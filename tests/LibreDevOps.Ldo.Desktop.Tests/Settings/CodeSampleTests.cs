using System.Windows.Documents;
using System.Windows.Media;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Settings;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Settings;

[TestClass]
public sealed class CodeSampleTests
{
    [TestMethod]
    public void It_shows_the_line_in_the_colours_it_is_given_whatever_the_apps_are() => UiThreadHost.Run(() =>
    {
        CodeSample sample = new();
        KqlTextBlock line = (KqlTextBlock)sample.Child;
        Run where = line.Inlines.OfType<Run>().First(run => run.Text == "where");
        Run comment = line.Inlines.OfType<Run>().Single(run => run.Text.StartsWith("//", StringComparison.Ordinal));

        sample.Colours = CodeColours.ColourSafe;
        sample.Drawn = Theme.Light;

        Assert.AreEqual(CodeSample.Query, line.Query);
        Assert.AreEqual(Palettes.For(Theme.Light, CodeColours.ColourSafe)["Syntax.Keyword"], Hex(where.Foreground));
        Assert.AreEqual(System.Windows.FontStyles.Italic, comment.FontStyle, "A comment is set apart by its shape, not its colour alone.");

        sample.Colours = CodeColours.Plain;
        Assert.AreEqual(Palettes.For(Theme.Light, CodeColours.Plain)["Syntax.Keyword"], Hex(where.Foreground));
    });

    private static string Hex(Brush brush)
    {
        Color colour = ((SolidColorBrush)brush).Color;
        return $"#{colour.R:x2}{colour.G:x2}{colour.B:x2}";
    }
}
