using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Welcome;

[TestClass]
public sealed class WelcomePageViewModelTests
{
    [TestMethod]
    public void With_no_profile_it_says_where_the_file_goes_and_nothing_is_wrong()
    {
        WelcomePageViewModel page = new("C:/settings.json", null, () => { });

        Assert.AreEqual(("welcome", AppTexts.WelcomeName.Format(), "C:/settings.json"), (page.Id, page.Name, page.SettingsFile));
        Assert.IsFalse(page.HasProblem);
        Assert.AreEqual(string.Empty, page.ProblemHint);
    }

    [TestMethod]
    public void A_file_that_could_not_be_used_says_why_and_what_to_do()
    {
        Problem problem = Problem.From(new ConfigException(new Phrase(new TextEntry("t.what", "It is wrong."), []), new Phrase(new TextEntry("t.hint", "Fix it."), [])));

        WelcomePageViewModel page = new("s", problem, () => { });

        Assert.IsTrue(page.HasProblem);
        Assert.AreEqual(("It is wrong.", "Fix it."), (page.ProblemText, page.ProblemHint));
    }

    [TestMethod]
    public void The_form_is_offered_only_when_given_and_the_example_shows_otherwise()
    {
        WelcomePageViewModel without = new("s", null, () => { });
        WelcomePageViewModel with = new("s", null, () => { }, new StarterFormViewModel("s", () => null));

        Assert.AreEqual((false, true), (without.HasStarter, without.ShowsExample));
        Assert.AreEqual((true, false), (with.HasStarter, with.ShowsExample));
        Assert.IsNotNull(with.Starter);
    }

    [TestMethod]
    public void The_demo_button_opens_the_demo()
    {
        int opened = 0;
        WelcomePageViewModel page = new("s", null, () => opened++);

        page.OpenDemoCommand.Execute(null);

        Assert.AreEqual(1, opened);
    }

    [TestMethod]
    public void The_example_is_settings_the_app_reads() =>
        Assert.AreEqual("contoso", AppSettings.From(SettingsFile.Parse(WelcomePageViewModel.Example, "example")).Microsoft.Default?.Name);
}
