using System.Text.Json;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunbookHelpPageViewModelTests
{
    [TestMethod]
    public void With_no_runbooks_it_says_where_the_file_is_and_has_no_problem()
    {
        RunbookHelpPageViewModel page = new(@"C:\Users\you\AppData\Roaming\ldo-dotnet\settings.json", null);

        Assert.AreEqual(("runs", "runs", AppTexts.RunsName.Format()), (page.Id, page.Kind, page.Name));
        Assert.AreEqual((false, string.Empty, string.Empty), (page.HasProblem, page.ProblemText, page.ProblemHint));
        Assert.EndsWith("settings.json", page.SettingsFile);
    }

    [TestMethod]
    public void A_problem_with_the_runbooks_is_shown_with_what_to_do()
    {
        Problem problem = Problem.From(new ConfigException(new Phrase(new TextEntry("t.what", "It is wrong."), []), new Phrase(new TextEntry("t.hint", "Fix it."), [])));

        RunbookHelpPageViewModel page = new("settings.json", problem);

        Assert.AreEqual((true, "It is wrong.", "Fix it."), (page.HasProblem, page.ProblemText, page.ProblemHint));
    }

    [TestMethod]
    public void The_example_is_a_runbook_the_app_reads()
    {
        using JsonDocument example = JsonDocument.Parse(RunbookHelpPageViewModel.Example);

        RunbookSettings runbook = RunbookSettings.AllFrom(SettingsFile.Parse(RunbookHelpPageViewModel.Example, "settings.json")).Single();

        Assert.AreEqual(("windows-11-daily-checks", 4), (runbook.Id, runbook.Steps.Count));
        Assert.AreEqual(JsonValueKind.Object, example.RootElement.GetProperty("runbooks").ValueKind);
    }
}
