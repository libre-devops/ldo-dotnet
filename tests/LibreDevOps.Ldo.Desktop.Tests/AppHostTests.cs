using System.IO;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Desktop.Tests;

[TestClass]
public sealed class AppHostTests : IDisposable
{
    private const string TwoProfiles = """
        {"microsoft":{"profiles":{"prod":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"},"dev":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}},
         "runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"}]}}}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly string home = Path.Join(Path.GetTempPath(), $"ldo-host-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(home))
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [TestMethod]
    public void A_settings_file_written_after_the_app_opened_is_read_without_closing_it()
    {
        AppFolders folders = Folders();
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        int changes = 0;
        host.ShellChanged += (_, _) => changes++;
        Assert.IsInstanceOfType<WelcomePageViewModel>(host.Shell.Pages[0]);
        Assert.IsTrue(host.Shell.CanReload);

        Write(folders, TwoProfiles);
        host.Shell.ReloadCommand.Execute(null);

        Assert.AreEqual((1, "incidents cases alerts indicators devices device-checks analyzer timeline pivot users conditional-access expiry hunt detections pim approvals jira runs/evening builder runs/setup-check diagnostics settings"), (changes, string.Join(' ', host.Shell.Pages.Select(page => page.Id))));
        Assert.AreEqual(("prod", false), (host.Current.ProfileName, host.Current.Started));
        Assert.IsNull(host.Shell.SignIn?.CheckCommand.ExecutionTask);
    }

    [TestMethod]
    public void A_reload_opens_on_the_profile_it_was_on_and_a_switch_of_profile_is_passed_on()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        int changes = 0;
        host.ShellChanged += (_, _) => changes++;

        Assert.IsNull(host.Current.SwitchTo("dev"));
        HuntPageViewModel typing = host.Shell.Pages.OfType<HuntPageViewModel>().Single();
        typing.Query = "DeviceInfo | take 5";
        host.Shell.CurrentPage = typing;
        Assert.IsNull(host.Reload());

        Assert.AreEqual(("dev", 2), (host.Shell.SignIn?.ProfileName, changes));
        HuntPageViewModel fresh = host.Shell.Pages.OfType<HuntPageViewModel>().Single();
        Assert.AreNotSame(typing, fresh);
        Assert.AreEqual(("DeviceInfo | take 5", "hunt"), (fresh.Query, host.Shell.CurrentPage.Id));
        Assert.AreEqual(AppTexts.SettingsReloaded.Format(), host.Shell.Toasts.Items.Single().Text);
    }

    [TestMethod]
    public void A_reload_that_drops_the_profile_it_was_on_opens_on_the_default()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        _ = host.Current.SwitchTo("dev");

        Write(folders, """{"microsoft":{"profiles":{"prod":{"tenant_id":"aaaaaaaa-0000-0000-0000-000000000001"}}}}""");

        Assert.IsNull(host.Reload());
        Assert.AreEqual("prod", host.Shell.SignIn?.ProfileName);
    }

    [TestMethod]
    public void A_reload_is_refused_while_a_runbook_runs_and_the_frame_says_why()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        host.Shell.Pages.OfType<RunbookPageViewModel>().First().IsRunning = true;
        App.Shell.ShellViewModel before = host.Shell;

        before.ReloadCommand.Execute(null);

        Assert.AreSame(before, host.Shell);
        Assert.AreEqual(AppTexts.SettingsReloadBusy.Format(new TextValue("reason", AppTexts.ProfilesBusyRun.Format(new TextValue("name", "Evening checks")))), before.NoticeText);
    }

    [TestMethod]
    public void A_profile_added_on_the_settings_page_goes_into_the_file_and_is_read_with_the_page_kept()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        host.Shell.CurrentPage = host.Current.Settings;
        AddProfileViewModel adding = host.Current.Settings.Profiles!;
        adding.OpenCommand.Execute(null);
        adding.ClientId = "bbbbbbbb-0000-0000-0000-000000000002";

        adding.AddCommand.Execute(null);

        Assert.IsFalse(adding.HasProblem, adding.ProblemText);
        Assert.AreEqual(("prod", "settings"), (host.Shell.SignIn?.ProfileName, host.Shell.CurrentPage.Id));
        Assert.AreEqual("prod dev browser", string.Join(' ', host.Current.Settings.Profiles!.Profiles.Select(row => row.Name)));
        Assert.Contains("\"evening\"", File.ReadAllText(folders.SettingsFile));
        Assert.IsNull(host.Current.SwitchTo("browser"));
    }

    [TestMethod]
    public void The_demo_has_no_profiles_to_add_to()
    {
        using ComposedApp demo = Composition.Demo(clock, TimeSpan.Zero);

        Assert.IsFalse(demo.Settings.HasProfiles);
    }

    [TestMethod]
    public void A_started_app_read_again_starts_again_and_the_old_one_stops_recording()
    {
        using AppHost host = new(_ => Composition.Demo(clock, TimeSpan.Zero));
        host.Current.Start();
        ComposedApp before = host.Current;

        Assert.IsNull(host.Reload());

        Assert.AreNotSame(before, host.Current);
        Assert.IsTrue(host.Current.Started);
        Assert.IsNotNull(host.Shell.SignIn?.CheckCommand.ExecutionTask);
        Assert.AreEqual(DemoTenant.ProfileName, host.Shell.SignIn?.ProfileName);
    }

    [TestMethod]
    public void A_changed_file_is_told_on_every_profiles_frame_until_it_is_read_again()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload));
        Assert.IsFalse(host.Shell.OffersReload);

        host.SettingsFileChanged();
        Assert.IsTrue(host.Shell.OffersReload);
        _ = host.Current.SwitchTo("dev");
        Assert.IsTrue(host.Shell.SettingsChanged);

        Assert.IsNull(host.Reload());
        Assert.IsFalse(host.Shell.SettingsChanged);
        _ = host.Current.SwitchTo("prod");
        Assert.IsFalse(host.Shell.SettingsChanged);
    }

    // The welcome page's form writes the first settings file and opens the app on it; the watcher
    // tells of that write a moment later, once the app has already read it. It used to be said to
    // have changed, on a file nobody had touched since.
    [TestMethod]
    public void The_apps_own_write_and_a_save_that_changed_nothing_are_not_said_to_be_changes()
    {
        AppFolders folders = Folders();
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload), () => AppHost.TextOf(folders.SettingsFile));
        host.SettingsFileChanged();
        Assert.IsFalse(host.Shell.SettingsChanged, "With no file, before and after.");

        Write(folders, TwoProfiles);
        Assert.IsNull(host.Reload());
        host.SettingsFileChanged();
        Assert.IsFalse(host.Shell.SettingsChanged, "The write the app was opened on.");

        Write(folders, TwoProfiles);
        host.SettingsFileChanged();
        Assert.IsFalse(host.Shell.SettingsChanged, "Saved again as it was.");
    }

    [TestMethod]
    public void A_file_changed_by_hand_is_said_to_have_changed_until_it_is_put_back_or_read_again()
    {
        AppFolders folders = Folders();
        Write(folders, TwoProfiles);
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload), () => AppHost.TextOf(folders.SettingsFile));
        string edited = TwoProfiles.Replace("Evening checks", "Night checks", StringComparison.Ordinal);

        Write(folders, edited);
        host.SettingsFileChanged();
        Assert.IsTrue(host.Shell.OffersReload);

        Write(folders, TwoProfiles);
        host.SettingsFileChanged();
        Assert.IsFalse(host.Shell.SettingsChanged, "Put back as it was.");

        Write(folders, edited);
        host.SettingsFileChanged();
        Assert.IsNull(host.Reload());
        Assert.IsFalse(host.Shell.SettingsChanged);
        host.SettingsFileChanged();
        Assert.IsFalse(host.Shell.SettingsChanged, "The file it was just read from.");

        // A file taken away, or one that cannot be read, is a change too.
        File.Delete(folders.SettingsFile);
        host.SettingsFileChanged();
        Assert.IsTrue(host.Shell.SettingsChanged);
        Assert.IsNull(AppHost.TextOf(folders.SettingsFile));
    }

    // A file made by hand while the welcome page is open is one to read.
    [TestMethod]
    public void A_first_file_made_by_hand_is_said_to_have_changed()
    {
        AppFolders folders = Folders();
        using AppHost host = new(reload => Composition.FromSettings(folders, clock, () => { }, reload), () => AppHost.TextOf(folders.SettingsFile));

        Write(folders, TwoProfiles);
        host.SettingsFileChanged();

        Assert.IsTrue(host.Shell.SettingsChanged);
    }

    private AppFolders Folders() => new(Path.Join(home, "settings"), Path.Join(home, "local"));

    private static void Write(AppFolders folders, string json)
    {
        _ = Directory.CreateDirectory(folders.Settings);
        File.WriteAllText(folders.SettingsFile, json);
    }
}
