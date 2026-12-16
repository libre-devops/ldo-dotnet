using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.Architecture.Tests.Layering;

/// <summary>Keeps every view following the theme: a colour taken once would stay as it was.</summary>
[TestClass]
public sealed partial class ThemeTests
{
    private readonly string views = Path.Join(RepositoryRoot.Find(), "src", "LibreDevOps.Ldo.Desktop");

    [TestMethod]
    public void Every_view_takes_its_colours_by_name_so_a_change_of_theme_shows_at_once()
    {
        HashSet<string> colours = [.. Palettes.Names, "Bg.Band"];
        List<string> fixedOnce = [];
        foreach (string file in Directory.EnumerateFiles(views, "*.xaml", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            foreach (Match match in StaticReference().Matches(text))
            {
                if (colours.Contains(match.Groups[1].Value))
                {
                    fixedOnce.Add($"{Path.GetFileName(file)}: {match.Value}");
                }
            }

            foreach (Match match in Literal().Matches(text))
            {
                fixedOnce.Add($"{Path.GetFileName(file)}: {match.Value}");
            }
        }

        Assert.IsEmpty(fixedOnce, $"Take these by DynamicResource, from the palettes:{Environment.NewLine}{string.Join(Environment.NewLine, fixedOnce)}");
    }

    [TestMethod]
    public void Code_takes_its_colours_by_name_too()
    {
        List<string> looked = [];
        foreach (string file in Directory.EnumerateFiles(views, "*.cs", SearchOption.AllDirectories))
        {
            if (File.ReadAllText(file).Contains("FindResource(", StringComparison.Ordinal))
            {
                looked.Add(Path.GetFileName(file));
            }
        }

        Assert.IsEmpty(looked, "A colour looked up once keeps the old theme's: use SetResourceReference.");
    }

    [GeneratedRegex(@"\{StaticResource ([A-Za-z.]+)\}")]
    private static partial Regex StaticReference();

    [GeneratedRegex("\"#[0-9A-Fa-f]{6,8}\"")]
    private static partial Regex Literal();
}
