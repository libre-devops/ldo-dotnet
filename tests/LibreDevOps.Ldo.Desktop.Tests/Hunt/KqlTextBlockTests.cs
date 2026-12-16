using System.Windows;
using System.Windows.Documents;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.Desktop.Hunt;
using LibreDevOps.Ldo.Desktop.Tests.Harness;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;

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

    [TestMethod]
    public void Changing_the_query_draws_it_again() => UiThreadHost.Run(() =>
    {
        KqlTextBlock block = new() { Query = "Devices" };

        block.Query = "Users | take 1";

        Assert.AreEqual("Users | take 1", string.Concat(block.Inlines.OfType<Run>().Select(run => run.Text)));
    });

    private static object Colour(string key) => Application.Current.FindResource(key);
}
