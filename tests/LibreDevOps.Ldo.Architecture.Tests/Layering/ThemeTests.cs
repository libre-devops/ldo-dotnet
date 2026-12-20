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
            string name = Path.GetFileName(file);
            fixedOnce.AddRange(StaticReference().Matches(text).Where(match => colours.Contains(match.Groups[1].Value)).Select(match => $"{name}: {match.Value}"));
            fixedOnce.AddRange(Literal().Matches(text).Select(match => $"{name}: {match.Value}"));
        }

        Assert.IsEmpty(fixedOnce, $"Take these by DynamicResource, from the palettes:{Environment.NewLine}{string.Join(Environment.NewLine, fixedOnce)}");
    }

    // A ToggleButton flips its own look on every press before its command runs, so the chip already
    // chosen in a row looked unchosen while the choice still stood. A chip with a command is the
    // app's own Chip, whose look follows the view model; one without a command flips itself, as it should.
    [TestMethod]
    public void A_chip_that_runs_a_command_is_the_apps_own_chip_so_its_look_follows_what_is_chosen()
    {
        List<string> wrong = [];
        foreach (string file in Directory.EnumerateFiles(views, "*.xaml", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(file);
            foreach (Match chip in ChipElement().Matches(File.ReadAllText(file)))
            {
                bool own = chip.Groups[1].Value == "parts:Chip";
                bool commands = chip.Value.Contains(" Command=", StringComparison.Ordinal);
                bool oneWay = chip.Value.Contains("Mode=OneWay}", StringComparison.Ordinal);
                if (own != commands || own != oneWay)
                {
                    wrong.Add($"{name}: {chip.Value[..Math.Min(chip.Value.Length, 120)]}");
                }
            }
        }

        Assert.IsEmpty(wrong, $"A chip with a Command is a parts:Chip with a one-way IsChecked; one without is a ToggleButton:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }

    [TestMethod]
    public void Code_takes_its_colours_by_name_too()
    {
        List<string> looked = [.. Directory.EnumerateFiles(views, "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("FindResource(", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .OfType<string>()];

        Assert.IsEmpty(looked, "A colour looked up once keeps the old theme's: use SetResourceReference.");
    }

    [GeneratedRegex(@"\{StaticResource ([A-Za-z.]+)\}")]
    private static partial Regex StaticReference();

    [GeneratedRegex("\"#[0-9A-Fa-f]{6,8}\"")]
    private static partial Regex Literal();

    // The opening tag of a toggle button or of the app's own chip that takes the Chip style.
    [GeneratedRegex(@"<(ToggleButton|parts:Chip)\b[^>]*Style=""\{StaticResource Chip\}""[^>]*>")]
    private static partial Regex ChipElement();
}
