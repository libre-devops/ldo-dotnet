using System.IO;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests;

/// <summary>
/// What the app opens on. None of these start the app: a real profile is put together and let go
/// of without a token asked for, the Azure CLI run, or a request sent.
/// </summary>
[TestClass]
public sealed class CompositionTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly string home = Path.Join(Path.GetTempPath(), $"ldo-composition-{Guid.NewGuid():N}");

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(home))
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [TestMethod]
    public void With_no_settings_file_the_app_opens_on_the_welcome_page_alone()
    {
        AppFolders folders = Folders();

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        WelcomePageViewModel welcome = (WelcomePageViewModel)app.Shell.Pages.Single();
        Assert.AreEqual((folders.SettingsFile, false), (welcome.SettingsFile, welcome.HasProblem));
        Assert.IsFalse(app.Shell.HasSignIn);
        Assert.IsNull(app.Pim);
        app.Start();
    }

    [TestMethod]
    public void A_settings_file_that_cannot_be_used_opens_the_welcome_page_saying_why()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"contoso":{"tenant_id":"TENANT","auth":"device-code"}}}}""");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        WelcomePageViewModel welcome = (WelcomePageViewModel)app.Shell.Pages.Single();
        Assert.Contains("device-code", welcome.ProblemText);
    }

    [TestMethod]
    public void The_welcome_pages_demo_button_is_the_one_given()
    {
        int opened = 0;
        using ComposedApp app = Composition.FromSettings(Folders(), clock, () => opened++);

        ((WelcomePageViewModel)app.Shell.Pages.Single()).OpenDemoCommand.Execute(null);

        Assert.AreEqual(1, opened);
    }

    [TestMethod]
    public void A_profile_opens_the_pages_that_run_on_the_engine_for_that_profile_and_is_not_the_demo()
    {
        AppFolders folders = Write("""{"microsoft":{"default_profile":"prod","profiles":{"dev":{"tenant_id":"TENANT"},"prod":{"tenant_id":"TENANT"}}}}""");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual("hunt pim jira", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        Assert.IsFalse(app.Shell.IsDemo);
        Assert.IsFalse(app.Jira?.HasProfile);
        Assert.AreEqual(("prod", SignInState.NotChecked), (app.Shell.SignIn?.ProfileName, app.Shell.SignIn?.State));
        Assert.AreEqual(HuntPageViewModel.Starter, app.Shell.Pages.OfType<HuntPageViewModel>().Single().Query);
        Assert.IsNotNull(app.Pim);
    }

    [TestMethod]
    public void An_atlassian_profile_gives_the_jira_page_its_site_and_asks_nothing_of_it_or_of_the_credential_store()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "atlassian":{"profiles":{"work":{"site":"contoso","email":"a.fraser@contoso.example"}}}}
            """);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual((true, "contoso.atlassian.net", AtlassianState.NotChecked, false), (app.Jira?.HasProfile, app.Jira?.Site, app.Jira?.State, app.Jira?.HasToken));
    }

    [TestMethod]
    public void A_broken_atlassian_table_shows_on_the_jira_page_and_the_microsoft_profile_still_opens()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "atlassian":{"profiles":{"work":{"site":"contoso"}}}}
            """);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual(("prod", false, true), (app.Shell.SignIn?.ProfileName, app.Jira?.HasProfile, app.Jira?.HasSettingsProblem));
    }

    [TestMethod]
    public void The_demo_opens_on_the_runbook_over_the_made_up_tenant()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);

        Assert.IsInstanceOfType<RunbookPageViewModel>(app.Shell.Pages[0]);
        Assert.AreEqual("runs hunt pim jira", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        Assert.IsTrue(app.Shell.IsDemo);
        Assert.IsInstanceOfType<PimPageViewModel>(app.Pim);
    }

    private AppFolders Folders() => new(Path.Join(home, "settings"), Path.Join(home, "local"));

    private AppFolders Write(string json)
    {
        AppFolders folders = Folders();
        Directory.CreateDirectory(folders.Settings);
        File.WriteAllText(folders.SettingsFile, json.Replace("TENANT", "aaaaaaaa-0000-0000-0000-000000000001", StringComparison.Ordinal));
        return folders;
    }
}
