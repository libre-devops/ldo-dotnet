using System.Globalization;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps every word in the views following the text size and the fonts chosen.</summary>
[TestClass]
public sealed partial class TextTests
{
    private static readonly string[] Folders = ["src", "tests"];
    private static readonly string[] Shapes = ["Ellipse", "Path", "Rectangle", "Image", "Window"];
    private readonly string root = RepositoryRoot.Find();

    [TestMethod]
    public void Every_size_and_font_in_the_views_is_taken_by_name_from_the_sizes_the_app_scales()
    {
        HashSet<string> sizes = [.. TextViewModel.Sizes.Select(size => size.ToString(CultureInfo.InvariantCulture))];
        HashSet<string> widths = [.. TextViewModel.Widths.Select(width => width.ToString(CultureInfo.InvariantCulture))];
        List<string> fixedOnce = [];
        foreach (string file in Directory.EnumerateFiles(Path.Join(root, "src", "LibreDevOps.Ldo.Desktop"), "*.xaml", SearchOption.AllDirectories))
        {
            // The window's own size is where it opens, whatever the text.
            string text = WindowTag().Replace(File.ReadAllText(file), string.Empty);
            string name = Path.GetFileName(file);
            fixedOnce.AddRange(Literal().Matches(text).Select(match => $"{name}: {match.Value}"));
            fixedOnce.AddRange(StaticFont().Matches(text).Select(match => $"{name}: {match.Value}"));
            fixedOnce.AddRange(Named().Matches(text).Where(match => !sizes.Contains(match.Groups[1].Value)).Select(match => $"{name}: {match.Value} is not one of TextViewModel.Sizes"));
            fixedOnce.AddRange(FixedWidth().Matches(text).Where(match => int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture) >= 40).Select(match => $"{name}: {match.Value}"));
            fixedOnce.AddRange(BoundWidth().Matches(text).Select(match => $"{name}: {match.Value} (a width worked out at 100% is drawn larger with m:Grow.Width)"));
            fixedOnce.AddRange(NamedWidth().Matches(text).Where(match => !widths.Contains(match.Groups[1].Value)).Select(match => $"{name}: {match.Value} is not one of TextViewModel.Widths"));
        }

        Assert.IsEmpty(fixedOnce, $"Take sizes, fonts and widths of 40 or more by DynamicResource (Size.13, Line.20, Font.Text, Width.300, Column.112):{Environment.NewLine}{string.Join(Environment.NewLine, fixedOnce)}");
    }

    [TestMethod]
    public void Nothing_that_holds_words_has_a_fixed_height_larger_text_would_not_fit()
    {
        HashSet<string> heights = [.. TextViewModel.Heights.Select(height => height.ToString(CultureInfo.InvariantCulture))];
        List<string> fixedOnce = [];
        foreach (string file in Directory.EnumerateFiles(Path.Join(root, "src", "LibreDevOps.Ldo.Desktop"), "*.xaml", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(file);
            string text = File.ReadAllText(file);
            fixedOnce.AddRange(Tag().Matches(text).Where(Fixed).Select(match => $"{name}: {match.Value[..Math.Min(match.Value.Length, 90)]}"));
            fixedOnce.AddRange(NamedHeight().Matches(text).Where(match => !heights.Contains(match.Groups[1].Value)).Select(match => $"{name}: {match.Value} is not one of TextViewModel.Heights"));
        }

        Assert.IsEmpty(fixedOnce, $"Give these a MinHeight (a row: Height=\"Auto\" and a MinHeight), so they grow with the text:{Environment.NewLine}{string.Join(Environment.NewLine, fixedOnce)}");
    }

    // A height of 28 or more on something other than a shape, or a small square icon, holds words.
    private static bool Fixed(Match tag)
    {
        Match height = OwnLength().Match(tag.Groups["attributes"].Value);
        if (!height.Success || height.Groups["of"].Value != "Height" || Shapes.Contains(tag.Groups["tag"].Value))
        {
            return false;
        }

        Match width = OwnWidth().Match(tag.Groups["attributes"].Value);
        bool icon = width.Success && int.Parse(width.Groups["n"].Value, CultureInfo.InvariantCulture) <= 40;
        return !icon && int.Parse(height.Groups["n"].Value, CultureInfo.InvariantCulture) >= 28;
    }

    [TestMethod]
    public void Nothing_is_left_to_be_written_later()
    {
        // dotnet format fills in a missing interface member with one that throws this.
        string built = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
        List<string> unwritten = [.. Folders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Join(root, folder), "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains(built, StringComparison.Ordinal) && File.ReadAllText(file).Contains("NotImplemented" + "Exception", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file))];

        Assert.IsEmpty(unwritten, string.Join(Environment.NewLine, unwritten));
    }

    [GeneratedRegex(@"(?:FontSize|LineHeight)=""[0-9.]+""|Property=""(?:FontSize|LineHeight)"" Value=""[0-9.]+""|FontFamily=""(?!\{)[^""]+""|Property=""FontFamily"" Value=""(?!\{)[^""]+""")]
    private static partial Regex Literal();

    [GeneratedRegex(@"<(?<tag>[A-Za-z:.]+)\s(?<attributes>[^>]*?)/?>", RegexOptions.Singleline)]
    private static partial Regex Tag();

    [GeneratedRegex(@"(?<![A-Za-z])(?<of>Height)=""(?<n>[0-9]+)""")]
    private static partial Regex OwnLength();

    [GeneratedRegex(@"(?<![A-Za-z])Width=""(?<n>[0-9]+)""")]
    private static partial Regex OwnWidth();

    [GeneratedRegex(@"\{DynamicResource Height\.([0-9]+)\}")]
    private static partial Regex NamedHeight();

    [GeneratedRegex(@"<Window\s[^>]*>")]
    private static partial Regex WindowTag();

    // An element's or a column's own width: MinWidth and MaxWidth are bounds, not what words are set in.
    [GeneratedRegex(@"(?<![A-Za-z])Width=""(?<n>[0-9]+)""|Property=""Width"" Value=""(?<n>[0-9]+)""")]
    private static partial Regex FixedWidth();

    [GeneratedRegex(@"(?<![A-Za-z.])Width=""\{Binding [A-Za-z.]*Width\}""")]
    private static partial Regex BoundWidth();

    [GeneratedRegex(@"\{DynamicResource (?:Width|Column)\.([0-9]+)\}")]
    private static partial Regex NamedWidth();

    [GeneratedRegex(@"\{StaticResource Font\.[A-Za-z]+\}")]
    private static partial Regex StaticFont();

    [GeneratedRegex(@"\{DynamicResource (?:Size|Line)\.([0-9.]+)\}")]
    private static partial Regex Named();
}
