using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class ShellViewModelTests
{
    [TestMethod]
    public void It_opens_on_its_first_page()
    {
        ShellViewModel shell = Shell(isDemo: false);

        Assert.AreSame(shell.Pages[0], shell.CurrentPage);
        Assert.AreEqual("one", shell.CurrentPage.Id);
        Assert.AreEqual("Page one", shell.CurrentPage.Name);
        Assert.AreEqual("contoso", shell.SignIn?.ProfileName);
        Assert.IsTrue(shell.HasSignIn);
    }

    [TestMethod]
    public void Showing_a_page_makes_it_the_current_one_and_says_so()
    {
        ShellViewModel shell = Shell(isDemo: false);
        List<string?> changed = [];
        shell.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

        shell.ShowCommand.Execute(shell.Pages[1]);

        Assert.AreSame(shell.Pages[1], shell.CurrentPage);
        Assert.Contains(nameof(ShellViewModel.CurrentPage), changed);
    }

    [TestMethod]
    public void Demo_mode_says_that_the_data_is_made_up()
    {
        ShellViewModel shell = Shell(isDemo: true);

        Assert.IsTrue(shell.IsDemo);
        Assert.AreEqual(AppTexts.ShellDemo.Format(), shell.StatusText);
    }

    [TestMethod]
    public void Outside_demo_mode_the_status_bar_has_no_standing_note()
    {
        ShellViewModel shell = Shell(isDemo: false);

        Assert.IsFalse(shell.IsDemo);
        Assert.AreEqual(string.Empty, shell.StatusText);
    }

    [TestMethod]
    public void The_header_shows_the_jira_page_when_there_is_one_and_opens_it()
    {
        StubPage first = new("hunt", "Hunting");
        JiraPageViewModel jira = new(null, null);
        ShellViewModel with = new([first, jira], null, isDemo: false, "1.2.3");
        ShellViewModel without = new([first], null, isDemo: false, "1.2.3");

        with.ShowJiraCommand.Execute(null);
        without.ShowJiraCommand.Execute(null);

        Assert.AreEqual((true, jira), (with.HasJira, with.CurrentPage));
        Assert.AreEqual((false, first), (without.HasJira, without.CurrentPage));
    }

    [TestMethod]
    public void With_no_profile_open_there_is_no_sign_in_to_show()
    {
        ShellViewModel shell = new([new StubPage("welcome", "Welcome")], null, isDemo: false, "1.2.3");

        Assert.IsFalse(shell.HasSignIn);
        Assert.IsNull(shell.SignIn);
    }

    [TestMethod]
    public void The_version_is_shown_with_the_apps_name() =>
        Assert.AreEqual(AppTexts.ShellVersion.Format(new TextValue("version", "1.2.3")), Shell(isDemo: false).VersionText);

    private static ShellViewModel Shell(bool isDemo)
    {
        using DemoNetwork network = new(TimeProvider.System, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(TimeProvider.System, network));
        SignInViewModel signIn = new(sessions.For(DemoTenant.Profile).SignIn, "contoso");
        return new([new StubPage("one", "Page one"), new StubPage("two", "Page two")], signIn, isDemo, "1.2.3");
    }

    private sealed class StubPage(string id, string name) : PageViewModel(id, name);
}
