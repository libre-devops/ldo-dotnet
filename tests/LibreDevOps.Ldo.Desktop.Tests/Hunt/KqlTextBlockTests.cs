using System.Windows;
using System.Windows.Documents;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.Desktop.Tests.Hunt;

[TestClass]
public sealed class KqlTextBlockTests
{
    [TestMethod]
    public void It_shows_the_whole_query_with_each_part_in_its_colour() => UiThreadHost.Run(() =>
    {
        KqlTextBlock block = new() { Query = "Devices\n| where Count > 5 and Name == \"web01\" // why" };

        List<Run> runs = [.. block.Inlines.OfType<Run>()];

        Assert.AreEqual(block.Query, string.Concat(runs.Select(run => run.Text)));
        Assert.AreSame(Colour("Syntax.Keyword"), runs.Single(run => run.Text == "where").Foreground);
        Assert.AreSame(Colour("Syntax.Number"), runs.Single(run => run.Text == "5").Foreground);
        Assert.AreSame(Colour("Syntax.Literal"), runs.Single(run => run.Text == "\"web01\"").Foreground);
        Assert.AreSame(Colour("Syntax.Comment"), runs.Single(run => run.Text == "// why").Foreground);
    });

    [TestMethod]
    public void It_draws_a_line_under_what_the_checks_found_and_nowhere_else() => UiThreadHost.Run(() =>
    {
        const string Query = "Devices | where Name == \"web01";
        KqlTextBlock block = new() { Query = Query, Findings = [new HuntFindingViewModel(KqlLinter.Check(Query)[0])] };

        List<Run> runs = [.. block.Inlines.OfType<Run>()];

        Assert.AreEqual(1, runs.Single(run => run.Text == "\"web01").TextDecorations?.Count ?? 0);
        Assert.AreEqual(0, runs.Single(run => run.Text == "where").TextDecorations?.Count ?? 0);
    });

    // A warning (Microsoft's parser on Defender's tables) does not stop a run, so its line is not an error's colour.
    [TestMethod]
    public void A_warning_is_underlined_in_its_own_colour_and_an_error_over_it_wins() => UiThreadHost.Run(() =>
    {
        const string Query = "DeviceInfo | where Colour == \"red\"";
        KqlFinding warning = KqlFinding.At(Query, KqlSeverity.Warning, 19, 6, CloudTexts.KqlEmpty.With());
        KqlFinding error = KqlFinding.At(Query, KqlSeverity.Error, 29, 5, warning.What);
        KqlTextBlock block = new() { Query = Query, Findings = [new HuntFindingViewModel(warning)] };

        Assert.AreSame(block.WarningColour, Underline(block, "Colour"));

        block.Findings = [new HuntFindingViewModel(warning), new HuntFindingViewModel(error), new HuntFindingViewModel(KqlFinding.At(Query, KqlSeverity.Warning, 29, 5, warning.What))];

        Assert.AreSame(block.WarningColour, Underline(block, "Colour"));
        Assert.AreSame(block.MarkColour, Underline(block, "\"red\""));
        Assert.AreSame(Colour("Warning.Text"), block.WarningColour);
    });

    [TestMethod]
    public void Changing_the_query_draws_it_again() => UiThreadHost.Run(() =>
    {
        KqlTextBlock block = new() { Query = "Devices" };

        block.Query = "Users | take 1";

        Assert.AreEqual("Users | take 1", string.Concat(block.Inlines.OfType<Run>().Select(run => run.Text)));
    });

    private static object Colour(string key) => Application.Current.FindResource(key);

    private static System.Windows.Media.Brush Underline(KqlTextBlock block, string text) =>
        block.Inlines.OfType<Run>().Single(run => run.Text == text).TextDecorations.Single().Pen.Brush;
}
