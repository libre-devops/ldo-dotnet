using System.Xml.Linq;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps every view's long text readable at any width.</summary>
[TestClass]
public sealed class LayoutTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private readonly string views = Path.Join(RepositoryRoot.Find(), "src", "LibreDevOps.Ldo.Desktop");

    // A horizontal StackPanel gives its children all the width they ask for, so text inside one
    // never wraps: a page's warning ran off its edge, cut off before the hint saying what to do.
    // Text is free to wrap below an element that sets a Width or MaxWidth.
    [TestMethod]
    public void Text_that_wraps_never_sits_in_a_horizontal_stack_where_it_cannot()
    {
        List<string> unwrapped = [];
        foreach (string file in Directory.EnumerateFiles(views, "*.xaml", SearchOption.AllDirectories))
        {
            XDocument view = XDocument.Load(file);
            foreach (XElement text in view.Descendants(Wpf + "TextBlock").Where(Wraps))
            {
                XElement? stack = HorizontalStackAbove(text);
                if (stack is not null)
                {
                    unwrapped.Add($"{Path.GetFileName(file)}: {(string?)text.Attribute("Text") ?? "(text from its content)"}");
                }
            }
        }

        Assert.IsEmpty(unwrapped, $"Put the text in a DockPanel or a Grid, as the warnings are, so it can wrap:{Environment.NewLine}{string.Join(Environment.NewLine, unwrapped)}");
    }

    private static bool Wraps(XElement text) =>
        (string?)text.Attribute("TextWrapping") is "Wrap" or "WrapWithOverflow";

    // The nearest horizontal StackPanel above the text, unless an element between sets its width.
    private static XElement? HorizontalStackAbove(XElement text)
    {
        foreach (XElement above in text.Ancestors())
        {
            if (above.Attribute("Width") is not null || above.Attribute("MaxWidth") is not null)
            {
                return null;
            }

            if (above.Name == Wpf + "StackPanel" && (string?)above.Attribute("Orientation") == "Horizontal")
            {
                return above;
            }
        }

        return null;
    }
}
