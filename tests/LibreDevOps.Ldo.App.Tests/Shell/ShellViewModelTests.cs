using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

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
    public void A_notes_open_button_shows_the_page_it_is_about_and_nothing_once_that_page_has_gone()
    {
        ShellViewModel shell = Shell(isDemo: false);
        StubPage one = (StubPage)shell.Pages[0];
        one.Say(new ToastEventArgs("Saved two.", opens: "two"));
        one.Say(new ToastEventArgs("Saved three.", opens: "three"));

        shell.Toasts.Items[0].OpenCommand.Execute(null);
        Assert.AreSame(shell.Pages[1], shell.CurrentPage);
        shell.Toasts.Items[0].OpenCommand.Execute(null);

        Assert.AreSame(shell.Pages[1], shell.CurrentPage);
        Assert.IsEmpty(shell.Toasts.Items);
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
        JiraPageViewModel jira = new(null, null, TimeProvider.System);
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

    [TestMethod]
    public void The_palette_offers_every_page_each_pages_commands_and_the_azure_sign_in()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        ProfileSession session = sessions.For(DemoTenant.Profile);
        AtlassianSession jira = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        using PimPageViewModel pim = new(session, clock);
        PageViewModel[] pages =
        [
            new RunbookPageViewModel(SavedDemoRunbookTests.DailyChecks(session, jira, clock), new RunbookRunner(clock), clock, new RunHistory(null)),
            new HuntPageViewModel(session.Hunts, HuntPageViewModel.Starter),
            pim,
            new JiraPageViewModel(jira, null, clock),
            new JiraPageViewModel(null, null, clock),
        ];
        ShellViewModel shell = new(pages, new SignInViewModel(session.SignIn, "contoso"), isDemo: true, "1.2.3");

        shell.Palette.OpenCommand.Execute(null);

        Assert.AreEqual(
            "Go to Windows 11 daily checks|Go to Hunting|Go to PIM|Go to Jira|Go to Jira|Run Windows 11 daily checks|Run hunting query|Open hunt from library or history|Refresh PIM roles|Check Jira API token|Search Jira issues|Sign in to Azure|Sign out of Azure",
            string.Join('|', shell.Palette.Matches.Select(item => item.Name)));
    }

    [TestMethod]
    public void A_palette_item_goes_to_its_page_and_runs_its_command_there_if_it_can()
    {
        ShellViewModel shell = Shell(isDemo: false);
        CommandPaletteViewModelTests.Counting allowed = new();
        CommandPaletteViewModelTests.Counting refused = new() { Allowed = false };

        shell.Palette.RunCommand.Execute(new PaletteItem("Go", "pages", shell.Pages[1], null));
        Assert.AreSame(shell.Pages[1], shell.CurrentPage);
        shell.Palette.RunCommand.Execute(new PaletteItem("Do", "here", null, allowed));
        shell.Palette.RunCommand.Execute(new PaletteItem("Do not", "there", shell.Pages[0], refused));

        Assert.AreEqual((1, 0), (allowed.Runs, refused.Runs));
        Assert.AreSame(shell.Pages[0], shell.CurrentPage);
    }

    [TestMethod]
    public void The_profile_button_looks_at_the_sign_in_and_opens_the_picker_and_the_palette_switches_to_each_other_profile()
    {
        using DemoNetwork network = new(TimeProvider.System, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(TimeProvider.System, network));
        List<string> switched = [];
        ProfilePickerViewModel picker = new([ProfileChoice.Of(DemoTenant.Profile, true), ProfileChoice.Of(DemoTenant.CliProfile, false)], name =>
        {
            switched.Add(name);
            return null;
        });
        SignInViewModel signIn = new(sessions.For(DemoTenant.Profile).SignIn, DemoTenant.ProfileName);
        ShellViewModel shell = new([new StubPage("one", "Page one")], signIn, isDemo: true, "1.2.3", picker);

        shell.OpenProfilesCommand.Execute(null);
        shell.Palette.OpenCommand.Execute(null);
        shell.Palette.Query = "switch";

        Assert.IsTrue(picker.IsOpen);
        Assert.AreSame(picker, shell.Profiles);
        Assert.AreEqual(AppTexts.PaletteSwitch.Format(new TextValue("name", DemoTenant.CliProfile.Name)), shell.Palette.Matches.Single().Name);
        shell.Palette.RunCommand.Execute(shell.Palette.Matches.Single());
        Assert.AreEqual(DemoTenant.CliProfile.Name, switched.Single());
        new ShellViewModel([new StubPage("one", "Page one")], null, isDemo: false, "1.2.3").OpenProfilesCommand.Execute(null);
    }

    [TestMethod]
    public void Reading_the_settings_again_says_only_why_it_was_refused_and_the_palette_offers_it()
    {
        string? answer = "A run is under way.";
        int asked = 0;
        ShellViewModel shell = new([new StubPage("one", "Page one")], null, isDemo: false, "1.2.3", reload: () =>
        {
            asked++;
            return answer;
        });

        shell.ReloadCommand.Execute(null);
        Assert.AreEqual((true, AppTexts.SettingsReloadBusy.Format(new TextValue("reason", "A run is under way."))), (shell.HasNotice, shell.NoticeText));

        answer = null;
        shell.Palette.OpenCommand.Execute(null);
        shell.Palette.Query = "reload settings";
        shell.Palette.RunCommand.Execute(shell.Palette.Matches.Single());

        Assert.AreEqual((2, false, true), (asked, shell.HasNotice, shell.CanReload));
        Assert.IsFalse(shell.OffersReload);
        shell.SettingsChanged = true;
        Assert.IsTrue(shell.OffersReload);
        ShellViewModel demo = Shell(isDemo: true);
        Assert.IsFalse(demo.CanReload);
        Assert.IsFalse(demo.ReloadCommand.CanExecute(null));
        Assert.IsFalse(demo.HasDiagnostics);
        demo.SettingsChanged = true;
        Assert.IsFalse(demo.OffersReload);
        demo.ShowDiagnosticsCommand.Execute(null);
        Assert.AreEqual("one", demo.CurrentPage.Id);
    }

    // The window asks the frame as it closes: a page with work not saved is shown, and closes the
    // window itself once the person has answered.
    [TestMethod]
    public void The_window_closes_at_once_unless_a_page_asks_first_and_that_page_is_shown()
    {
        AskingPage asking = new();
        ShellViewModel shell = new([new StubPage("one", "Page one"), asking], null, isDemo: false, "1.2.3");
        int closed = 0;

        Assert.IsTrue(shell.MayClose(() => closed++));
        Assert.AreEqual(("one", 0), (shell.CurrentPage.Id, closed));

        asking.Asks = true;
        Assert.IsFalse(shell.MayClose(() => closed++));
        Assert.AreSame(asking, shell.CurrentPage);
        asking.Answer();

        Assert.AreEqual(1, closed);
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => shell.MayClose(null!));
    }

    private static ShellViewModel Shell(bool isDemo)
    {
        using DemoNetwork network = new(TimeProvider.System, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(TimeProvider.System, network));
        SignInViewModel signIn = new(sessions.For(DemoTenant.Profile).SignIn, "contoso");
        return new([new StubPage("one", "Page one"), new StubPage("two", "Page two")], signIn, isDemo, "1.2.3");
    }

    private sealed class StubPage(string id, string name) : PageViewModel(id, name)
    {
        public void Say(ToastEventArgs note) => Toast(note);
    }

    private sealed class AskingPage() : PageViewModel("asking", "Asking"), IAsksBeforeClosing
    {
        private Action? close;

        public bool Asks { get; set; }

        public bool AsksBeforeClosing(Action close)
        {
            this.close = close;
            return Asks;
        }

        public void Answer() => close?.Invoke();
    }
}
