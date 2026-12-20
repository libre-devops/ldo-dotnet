using System.IO;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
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

        WelcomePageViewModel welcome = (WelcomePageViewModel)app.Shell.Pages[0];
        Assert.AreEqual((folders.SettingsFile, false), (welcome.SettingsFile, welcome.HasProblem));
        Assert.AreEqual("welcome settings", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        Assert.IsFalse(app.Shell.HasSignIn);
        Assert.IsNull(app.Pim);
        Assert.IsFalse(app.Settings.HasTimes, "No page shows a time, so there is no zone to choose.");
        app.Start();
    }

    [TestMethod]
    public void A_settings_file_that_cannot_be_used_opens_the_welcome_page_saying_why()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"contoso":{"tenant_id":"TENANT","auth":"device-code"}}}}""");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        WelcomePageViewModel welcome = (WelcomePageViewModel)app.Shell.Pages[0];
        Assert.Contains("device-code", welcome.ProblemText);
    }

    [TestMethod]
    public void The_welcome_pages_demo_button_is_the_one_given()
    {
        int opened = 0;
        using ComposedApp app = Composition.FromSettings(Folders(), clock, () => opened++);

        ((WelcomePageViewModel)app.Shell.Pages[0]).OpenDemoCommand.Execute(null);

        Assert.AreEqual(1, opened);
    }

    [TestMethod]
    public void The_form_for_a_first_file_is_offered_only_where_there_is_no_file_and_a_reload_to_open_it()
    {
        // The same folders throughout: composed before the file is written, then after.
        AppFolders none = Folders();
        using ComposedApp offered = Composition.FromSettings(none, clock, () => { }, () => null);
        using ComposedApp noReload = Composition.FromSettings(none, clock, () => { });
        using ComposedApp fileThere = Composition.FromSettings(Write("{}"), clock, () => { }, () => null);

        Assert.AreEqual(none.SettingsFile, ((WelcomePageViewModel)offered.Shell.Pages[0]).Starter?.SettingsFile);
        Assert.IsFalse(((WelcomePageViewModel)noReload.Shell.Pages[0]).HasStarter);
        Assert.IsFalse(((WelcomePageViewModel)fileThere.Shell.Pages[0]).HasStarter);
    }

    [TestMethod]
    public void A_profile_opens_the_pages_that_run_on_the_engine_for_that_profile_and_is_not_the_demo()
    {
        AppFolders folders = Write("""{"microsoft":{"default_profile":"prod","profiles":{"dev":{"tenant_id":"TENANT"},"prod":{"tenant_id":"TENANT"}}}}""");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual("incidents cases alerts indicators devices device-checks analyzer timeline pivot users conditional-access expiry hunt detections pim approvals jira builder runs/setup-check diagnostics settings", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        // With no runbooks in the file there is no page for them: they are made on the My runbooks page.
        Assert.IsEmpty(app.Shell.Pages.OfType<RunbookHelpPageViewModel>());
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

    // The settings file's APIs are on the Settings page, an HTTP request step is built over them and
    // the setup check looks for their passwords: and until the app starts, nothing is read from
    // Credential Manager or sent to an API.
    [TestMethod]
    public void The_settings_files_apis_are_put_together_and_nothing_is_read_from_the_credential_store_until_the_app_starts()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "apis":{"cmdb":{"name":"CMDB","base_url":"https://cmdb.contoso.example/api/","auth":"basic","user":"svc-ldo"},"status":{"base_url":"https://status.contoso.example/","auth":"none"}},
             "runbooks":{"changes":{"name":"Change review","steps":[{"id":"changes","kind":"http","api":"cmdb","path":"v1/changes"},{"id":"elsewhere","kind":"http","api":"itsm","path":"v1"}]}}}
            """);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        ApisViewModel apis = app.Settings.Apis!;
        Assert.AreEqual(("CMDB status", false), (string.Join(' ', apis.Rows.Select(row => row.Name)), apis.HasProblem));
        Assert.IsTrue(apis.Rows.All(row => row.IsSet is null && !row.HasState), "Nothing is read from Credential Manager before the app starts.");
        RunbookPageViewModel changes = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        Assert.AreEqual("API: CMDB, https://cmdb.contoso.example/api/|API: itsm (not in the settings file)", string.Join('|', changes.Steps.Select(step => $"{step.PlanFacts[0].Label}: {step.PlanFacts[0].Value}")));
        Assert.AreEqual("http http", string.Join(' ', changes.Steps.Select(step => step.Block)));
        RunbookPageViewModel setup = app.Shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == RunbookPageViewModel.IdFor(RunbookSettings.SetupCheckId));
        Assert.AreEqual(1, setup.Steps.Count(step => step.Name == "CMDB API"), "Only an API with a password or token is checked.");
    }

    // The demo names its made-up CMDB with the password in memory: once started, Settings says it is set.
    [TestMethod]
    public void The_demos_cmdb_is_listed_in_settings_with_its_password_set_once_started()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ApiRowViewModel cmdb = app.Settings.Apis!.Rows.Single();
        Assert.AreEqual(("CMDB", null), (cmdb.Name, cmdb.IsSet));

        app.Start();

        Assert.AreEqual("Password set", cmdb.StateText);
    }

    [TestMethod]
    public void Each_runbook_in_the_settings_file_has_a_page_first_and_nothing_is_asked_of_anyone()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "atlassian":{"profiles":{"work":{"site":"contoso","email":"a.fraser@contoso.example"}}},
             "runbooks":{
               "morning":{"name":"Morning checks","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"jira","kind":"jira","after":["sign-in"],"issue":"OPS-1"}]},
               "evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"}]}}}
            """);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual("incidents cases alerts indicators devices device-checks analyzer timeline pivot users conditional-access expiry hunt detections pim approvals jira runs/morning runs/evening builder runs/setup-check diagnostics settings", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        Assert.AreEqual("Morning checks Evening checks Setup check", string.Join(' ', app.Shell.Pages.OfType<RunbookPageViewModel>().Select(page => page.Name)));
        Assert.AreSame(app.Shell.Pages.OfType<IncidentsPageViewModel>().Single(), app.Shell.CurrentPage);
    }

    [TestMethod]
    public async Task A_runbooks_runs_are_kept_in_the_local_runs_folder()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},"runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"}]}}}""");
        using (RunHistory earlier = new(folders.Runs))
        {
            _ = await earlier.AddAsync(new RunRecord("evening", clock.GetUtcNow(), TimeSpan.FromSeconds(1), false, [new StepRecord("sign-in", StepState.Succeeded, null, null, TimeSpan.Zero)]), CancellationToken.None);
        }

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });
        RunbookPageViewModel evening = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        await evening.LoadHistoryCommand.ExecuteAsync(null);

        Assert.AreEqual(Path.Join(home, "local", "runs"), folders.Runs);
        Assert.IsTrue(evening.HasHistory);
    }

    [TestMethod]
    [DataRow("""{"d":{"name":"D"}}""", "runbooks.d.steps must be a list", DisplayName = "a broken runbooks table")]
    [DataRow("""{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"email","after":["a"]}]}}""", "runbooks.d.steps[1].kind must be", DisplayName = "a step of a kind it does not know")]
    public void Runbooks_that_cannot_be_used_open_the_help_page_saying_why_and_the_profiles_pages_still_open(string runbooks, string said)
    {
        AppFolders folders = Write("{\"microsoft\":{\"profiles\":{\"prod\":{\"tenant_id\":\"TENANT\"}}},\"runbooks\":" + runbooks + "}");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        RunbookHelpPageViewModel help = app.Shell.Pages.OfType<RunbookHelpPageViewModel>().Single();
        Assert.AreEqual((true, "incidents cases alerts indicators devices device-checks analyzer timeline pivot users conditional-access expiry hunt detections pim approvals jira runs builder runs/setup-check diagnostics settings"), (help.HasProblem, string.Join(' ', app.Shell.Pages.Select(page => page.Id))));
        Assert.AreEqual(folders.SettingsFile, help.SettingsFile);
        Assert.Contains(said, help.ProblemText);
    }

    [TestMethod]
    public void A_runbook_with_a_jira_step_opens_with_no_atlassian_profile_and_the_step_stands_in()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},"runbooks":{"d":{"name":"D","steps":[{"id":"a","kind":"sign-in"},{"id":"b","kind":"jira","after":["a"],"issue":"OPS-1"}]}}}""");

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        RunbookPageViewModel runs = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        Assert.AreEqual("site", runs.Steps[1].PlanFacts[0].Label);
    }

    [TestMethod]
    public void The_status_bar_says_which_build_this_is_and_settings_give_all_of_it()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        BuildStamp stamp = ComposedApp.Stamp;

        Assert.AreEqual(AppTexts.ShellVersion.Format(new TextValue("version", stamp.Shown)), app.Shell.VersionText);
        Assert.AreEqual(AppTexts.SettingsVersion.Format(new TextValue("version", stamp.Full)), app.Settings.VersionText);
        Assert.AreEqual(stamp.IsRelease || stamp.Commit is null, !stamp.Shown.StartsWith("dev ", StringComparison.Ordinal));
    }

    [TestMethod]
    public void The_demo_opens_on_the_incident_queue_with_the_made_up_persons_own_runbook_saved_under_my_runbooks()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);

        Assert.IsInstanceOfType<IncidentsPageViewModel>(app.Shell.Pages[0]);
        Assert.AreSame(app.Shell.Pages[0], app.Shell.CurrentPage);
        Assert.AreEqual("incidents cases alerts indicators devices device-checks analyzer timeline pivot users conditional-access expiry hunt detections pim approvals jira builder runs/windows-11-daily-checks runs/friday-handover runs/look-into-a-device runs/setup-check diagnostics settings", string.Join(' ', app.Shell.Pages.Select(page => page.Id)));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        Assert.AreEqual(("Windows 11 daily checks|Friday handover|Device investigation", 0), (string.Join("|", builder.Mine.Select(runbook => runbook.Name)), builder.Team.Count));
        Assert.IsTrue(app.Shell.IsDemo);
        Assert.IsInstanceOfType<PimPageViewModel>(app.Pim);
    }

    [TestMethod]
    public void Each_profile_has_a_frame_of_its_own_made_once_sharing_jira_and_diagnostics_and_nothing_is_asked_before_the_app_starts()
    {
        AppFolders folders = Write("""
            {"microsoft":{"default_profile":"prod","profiles":{
               "prod":{"tenant_id":"TENANT","description":"Production"},
               "dev":{"tenant_id":"TENANT","auth":"azure-cli","subscription_id":"66666666-7777-8888-9999-000000000000"}}}}
            """);
        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });
        ShellViewModel prod = app.Shell;
        Assert.IsNotNull(prod.Profiles, "The settings file opens the profile, not the welcome page.");
        int changes = 0;
        app.ShellChanged += (_, _) => changes++;

        Assert.AreEqual("prod:True dev:False", string.Join(' ', prod.Profiles!.Choices.Select(choice => $"{choice.Name}:{choice.IsCurrent}")));
        Assert.IsNull(app.SwitchTo("prod"));
        Assert.AreEqual(0, changes);

        Assert.IsNull(app.SwitchTo("dev"));
        ShellViewModel dev = app.Shell;
        Assert.AreEqual(("dev", 1), (dev.SignIn?.ProfileName, changes));
        Assert.AreEqual("prod:False dev:True", string.Join(' ', dev.Profiles!.Choices.Select(choice => $"{choice.Name}:{choice.IsCurrent}")));
        Assert.AreSame(prod.Jira, dev.Jira);
        Assert.AreSame(prod.Pages[^1], dev.Pages[^1]);
        Assert.AreNotSame(prod.Pages.OfType<PimPageViewModel>().Single(), app.Pim);
        Assert.IsNull(dev.SignIn?.CheckCommand.ExecutionTask);

        Assert.IsNull(app.SwitchTo("prod"));
        Assert.AreSame(prod, app.Shell);
        Assert.AreSame(prod.Pages.OfType<PimPageViewModel>().Single(), app.Pim);
        Assert.ThrowsExactly<ArgumentException>(() => app.SwitchTo("nowhere"));
    }

    [TestMethod]
    public void The_runbooks_follow_the_apps_pages_the_teams_then_my_runbooks_with_the_persons_own_and_one_with_a_teams_id_is_left_out()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"}]}}}
            """);
        File.WriteAllText(folders.OwnRunbooksFile, """
            {"version": 1, "runbooks": {
              "mine": {"name": "Mine", "steps": [{"id": "sign-in", "kind": "sign-in"}]},
              "evening": {"name": "Not the team's", "steps": [{"id": "sign-in", "kind": "sign-in"}]}}}
            """);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.AreEqual("jira runs/evening builder runs/mine runs/setup-check", Runbooks(app.Shell));
        Assert.AreEqual("Evening checks", app.Shell.Pages.Single(page => page.Id == "runs/evening").Name);
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        Assert.AreEqual(("Mine", "Evening checks"), (builder.Mine.Single().Name, builder.Team.Single().Name));
        Assert.AreEqual(Path.Join(home, "settings", "my-runbooks.json"), folders.OwnRunbooksFile);
    }

    // A copy of a team runbook that has changed since says so on its run page and in the builder,
    // one note for both, and dismissed it is kept in the person's own file.
    [TestMethod]
    public void A_copy_of_a_team_runbook_that_has_changed_says_so_on_its_page_and_in_the_builder_alike()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"},{"id":"alerts","kind":"alerts","after":["sign-in"]}]}}}
            """);
        File.WriteAllText(folders.OwnRunbooksFile, CopiedFromEvening);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        RunbookPageViewModel mine = Mine(app.Shell);
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        builder.OpenCommand.Execute(builder.Mine.Single());
        Assert.AreEqual(AppTexts.RunsCopiedChanged.Format(new TextValue("name", "Evening checks")), mine.CopyNote!.Text);
        Assert.AreSame(mine.CopyNote, builder.CopyNote);
        mine.CopyNote.DismissCommand.Execute(null);
        Assert.IsFalse(builder.CopyNote!.IsShown);
        Assert.DoesNotContain(new string('0', 64), File.ReadAllText(folders.OwnRunbooksFile), StringComparison.Ordinal);
    }

    // A settings file whose runbooks can't be read hasn't removed the one a copy came from.
    [TestMethod]
    public void A_copy_says_nothing_while_the_team_runbooks_cant_be_read()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},
             "runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"nope"}]}}}
            """);
        File.WriteAllText(folders.OwnRunbooksFile, CopiedFromEvening);

        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        Assert.IsFalse(Mine(app.Shell).CopyNote!.IsShown);
    }

    // One of the person's own, copied from the team's evening checks as they were before a change.
    private static readonly string CopiedFromEvening = """
        {"version": 1, "runbooks": {
          "mine": {"name": "Mine", "copied_from": {"id": "evening", "name": "Evening checks", "hash": "HASH"}, "steps": [{"id": "sign-in", "kind": "sign-in"}]}}}
        """.Replace("HASH", new string('0', 64), StringComparison.Ordinal);

    [TestMethod]
    public async Task A_profile_is_not_switched_while_devices_are_watched()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        DeviceChecksPageViewModel checks = app.Shell.Pages.OfType<DeviceChecksPageViewModel>().Single();
        checks.NamesText = "kiosk-07";
        checks.Active = true;
        TaskCompletionSource waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        checks.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(DeviceChecksPageViewModel.WatchText) && checks.IsWatching)
            {
                waiting.TrySetResult();
            }
        };

        Task watch = checks.WatchCommand.ExecuteAsync(null);
        await waiting.Task;

        Assert.AreEqual(AppTexts.ProfilesBusyWatch.Format(), app.SwitchTo(DemoTenant.CliProfile.Name));
        checks.StopCommand.Execute(null);
        await watch;
        Assert.IsNull(app.SwitchTo(DemoTenant.CliProfile.Name));
    }

    // A step of the runbook being built running on its own runs on the open profile: it isn't
    // switched until the step has stopped. The made-up tenant's answer is held back by its clock.
    [TestMethod]
    public async Task A_profile_is_not_switched_while_a_step_runs_on_its_own_in_the_builder()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.FromSeconds(30));
        BuilderPageViewModel builder = app.Shell.Pages.OfType<BuilderPageViewModel>().Single();
        builder.AddCommand.Execute(StepBlock.Of("incidents"));
        BuilderStepViewModel queue = builder.Steps.Single();

        builder.TryStepCommand.Execute(queue);
        StepTrialViewModel trial = queue.Trial ?? throw new AssertFailedException("The panel opens under the card.");

        Assert.AreEqual(AppTexts.ProfilesBusyTrial.Format(), app.SwitchTo(DemoTenant.CliProfile.Name));
        trial.CancelCommand.Execute(null);
        await trial.StartCommand.ExecutionTask!;
        Assert.AreEqual(AppTexts.ProfilesBusyBuilder.Format(new TextValue("name", builder.DraftTitle)), app.SwitchTo(DemoTenant.CliProfile.Name));
    }

    [TestMethod]
    public void A_runbook_saved_in_the_builder_joins_every_frames_rail_and_one_deleted_leaves_it()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ShellViewModel first = app.Shell;
        Assert.IsNull(app.SwitchTo(DemoTenant.CliProfile.Name));
        ShellViewModel second = app.Shell;
        BuilderPageViewModel builder = second.Pages.OfType<BuilderPageViewModel>().Single();
        second.CurrentPage = builder;
        builder.DraftName = "Mine";
        builder.AddCommand.Execute(StepBlock.Of("sign-in"));

        Assert.AreEqual(AppTexts.ProfilesBusyBuilder.Format(new TextValue("name", "Mine")), app.SwitchTo(DemoTenant.Profile.Name));
        builder.SaveCommand.Execute(null);

        Assert.AreEqual("jira builder runs/windows-11-daily-checks runs/friday-handover runs/look-into-a-device runs/mine runs/setup-check", Runbooks(first));
        Assert.AreEqual("jira builder runs/windows-11-daily-checks runs/friday-handover runs/look-into-a-device runs/mine runs/setup-check", Runbooks(second));
        Assert.AreNotSame(Mine(first), Mine(second));

        RunbookPageViewModel mine = Mine(second);
        second.CurrentPage = mine;
        mine.IsRunning = true;
        builder.DraftPurpose = "Changed while it runs";
        builder.SaveCommand.Execute(null);
        Assert.AreSame(mine, Mine(second));
        mine.IsRunning = false;
        builder.SaveCommand.Execute(null);
        Assert.AreNotSame(mine, Mine(second));
        Assert.AreSame(Mine(second), second.CurrentPage);

        builder.DeleteCommand.Execute(null);
        builder.DeleteForGoodCommand.Execute(null);

        Assert.AreEqual("jira builder runs/windows-11-daily-checks runs/friday-handover runs/look-into-a-device runs/setup-check", Runbooks(first));
        Assert.AreEqual("jira builder runs/windows-11-daily-checks runs/friday-handover runs/look-into-a-device runs/setup-check", Runbooks(second));
        Assert.AreSame(second.Pages[0], second.CurrentPage);
        Assert.IsNull(app.SwitchTo(DemoTenant.Profile.Name));
    }

    // A runbook saved later is connected as the ones the app started with: its hunt opens on the
    // Hunting page of the frame it is in, with the step's query, window and workspace.
    [TestMethod]
    public void A_runbook_saved_in_the_builder_opens_its_hunt_on_the_hunting_page_of_its_own_frame()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ShellViewModel first = app.Shell;
        BuilderPageViewModel builder = first.Pages.OfType<BuilderPageViewModel>().Single();
        first.CurrentPage = builder;
        builder.DraftName = "Mine";
        builder.AddCommand.Execute(StepBlock.Of("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)builder.Selected!;
        hunt.Query = "SigninLogs | take 5";
        hunt.Window.ChooseCommand.Execute(hunt.Window.Choices.Single(choice => choice.Value == "7d"));
        builder.SaveCommand.Execute(null);

        RunbookPageViewModel mine = Mine(first);
        Assert.IsTrue(mine.OpenInHuntingCommand.CanExecute(null));
        mine.OpenInHuntingCommand.Execute(null);

        HuntPageViewModel hunting = first.Pages.OfType<HuntPageViewModel>().Single();
        Assert.AreSame(hunting, first.CurrentPage);
        Assert.AreEqual(("SigninLogs | take 5", HuntWindow.LastWeek), (hunting.Query, hunting.Window));
    }

    // A check's results lead to its page: the team's daily checks' incidents step to Incidents, and
    // a runbook saved in the builder later to the pages of its own frame.
    [TestMethod]
    public void A_check_step_opens_its_page_in_its_own_frame_for_a_team_runbook_and_one_saved_later()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel daily = shell.Pages.OfType<RunbookPageViewModel>().First(page => page.Steps.Any(step => step.PageId == "incidents"));
        daily.SelectedStep = daily.Steps.First(step => step.PageId == "incidents");
        daily.OpenPageCommand.Execute(null);
        Assert.AreEqual("incidents", shell.CurrentPage?.Id);
        // Set as the step was: the last day's open incidents from high.
        IncidentsPageViewModel incidents = (IncidentsPageViewModel)shell.CurrentPage!;
        Assert.AreEqual((HuntWindow.LastDay, true, "high"), (incidents.Window, incidents.OpenOnly, string.Join(' ', incidents.Severities.Where(chip => chip.IsOn).Select(chip => chip.Severity))));

        BuilderPageViewModel builder = shell.Pages.OfType<BuilderPageViewModel>().Single();
        shell.CurrentPage = builder;
        builder.DraftName = "Mine";
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.SaveCommand.Execute(null);
        RunbookPageViewModel mine = Mine(shell);
        mine.OpenPageCommand.Execute(null);

        Assert.AreEqual("approvals", shell.CurrentPage?.Id);
    }

    // What a run finds goes as far from a runbook saved later as from the team's: a table saved, and
    // the page a fact leads to opened in the browser. Nothing is opened here.
    [TestMethod]
    public void A_runbook_saved_in_the_builder_saves_tables_and_opens_the_pages_a_steps_results_lead_to()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ShellViewModel shell = app.Shell;
        RunbookPageViewModel daily = shell.Pages.OfType<RunbookPageViewModel>().First();
        BuilderPageViewModel builder = shell.Pages.OfType<BuilderPageViewModel>().Single();
        shell.CurrentPage = builder;
        builder.DraftName = "Mine";
        builder.AddCommand.Execute(StepBlock.Of("approvals"));
        builder.SaveCommand.Execute(null);
        StepFactViewModel issue = new(new StepFact(AppTexts.ResultsCopyLink.With(), "OPS-123") { Link = new Uri("https://contoso-demo.atlassian.net/browse/OPS-123") });

        foreach (RunbookPageViewModel page in new[] { daily, Mine(shell) })
        {
            Assert.IsTrue(page.CanSaveTables, page.Id);
            Assert.IsTrue(page.OpenFactCommand.CanExecute(issue), page.Id);
        }
    }

    // Hunting's Use in a runbook shows its own frame's builder with the query added.
    [TestMethod]
    public void A_query_used_in_a_runbook_from_hunting_shows_the_builder_with_it_added()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        ShellViewModel shell = app.Shell;
        HuntPageViewModel hunting = shell.Pages.OfType<HuntPageViewModel>().Single();
        shell.CurrentPage = hunting;
        hunting.Query = "SigninLogs | take 5";

        hunting.UseInRunbookCommand.Execute(null);

        BuilderPageViewModel builder = shell.Pages.OfType<BuilderPageViewModel>().Single();
        Assert.AreSame(builder, shell.CurrentPage);
        Assert.AreEqual("SigninLogs | take 5", ((HuntStepViewModel)builder.Selected!).Query);
    }

    [TestMethod]
    public void A_switch_is_refused_while_a_runbook_runs_so_nothing_goes_on_unseen()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"},"dev":{"tenant_id":"TENANT"}}},
             "runbooks":{"evening":{"name":"Evening checks","steps":[{"id":"sign-in","kind":"sign-in"}]}}}
            """);
        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });
        RunbookPageViewModel evening = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        evening.IsRunning = true;

        string? refused = app.SwitchTo("dev");

        Assert.AreEqual(AppTexts.ProfilesBusyRun.Format(new TextValue("name", "Evening checks")), refused);
        Assert.AreEqual("prod", app.Shell.SignIn?.ProfileName);
    }

    [TestMethod]
    public async Task Once_started_a_switch_looks_at_the_new_profiles_sign_in_and_reads_its_roles_but_not_while_a_pim_request_is_open()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        app.Start();
        using PimPageViewModel first = app.Pim!;
        await first.RefreshCommand.ExecutionTask!;

        first.ActCommand.Execute(first.Rows.First(row => row.CanAct));
        Assert.AreEqual(AppTexts.ProfilesBusyPim.Format(), app.SwitchTo(DemoTenant.CliProfile.Name));
        first.CloseRequestCommand.Execute(null);

        Assert.IsNull(app.SwitchTo(DemoTenant.CliProfile.Name));

        Assert.AreEqual(DemoTenant.CliProfile.Name, app.Shell.SignIn?.ProfileName);
        Assert.IsNotNull(app.Shell.SignIn?.CheckCommand.ExecutionTask);
        Assert.IsNotNull(app.Pim?.RefreshCommand.ExecutionTask);
        await app.Pim!.RefreshCommand.ExecutionTask!;
        Assert.IsNotEmpty(app.Pim.Rows);
    }

    [TestMethod]
    public void Starting_reads_each_runbooks_kept_runs()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);
        RunbookPageViewModel runbook = app.Shell.Pages.OfType<RunbookPageViewModel>().First();
        Assert.IsNull(runbook.LoadHistoryCommand.ExecutionTask);

        app.Start();

        Assert.IsNotNull(runbook.LoadHistoryCommand.ExecutionTask);
    }

    [TestMethod]
    public void A_collector_in_the_settings_file_is_sent_spans_only_once_export_starts_and_the_demo_never_is()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}},"telemetry":{"otlp":"http://127.0.0.1:9"}}""");
        using ComposedApp demo = Composition.Demo(clock, TimeSpan.Zero);
        demo.StartExport();
        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });
        bool before = app.Exporting;

        app.StartExport();
        app.StartExport();

        Assert.AreEqual((false, true, false), (before, app.Exporting, demo.Exporting));
    }

    [TestMethod]
    public void The_diagnostics_page_comes_before_settings_at_the_end_and_sees_what_the_demo_sends()
    {
        using ComposedApp app = Composition.Demo(clock, TimeSpan.Zero);

        Assert.AreEqual((app.Diagnostics, app.Settings), (app.Shell.Pages[^2], app.Shell.Pages[^1]));
        Assert.IsTrue(app.Diagnostics?.HasNoRequests);
    }

    [TestMethod]
    public void Without_a_collector_nothing_is_sent()
    {
        AppFolders folders = Write("""{"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}}}""");
        using ComposedApp app = Composition.FromSettings(folders, clock, () => { });

        app.StartExport();

        Assert.IsFalse(app.Exporting);
    }

    private AppFolders Folders() => new(Path.Join(home, "settings"), Path.Join(home, "local"));

    [TestMethod]
    public void The_zoom_is_shared_by_every_profiles_frame_and_kept_for_the_next_start_but_never_by_the_demo()
    {
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"},"dev":{"tenant_id":"TENANT"}}}}
            """);
        using (ComposedApp app = Composition.FromSettings(folders, clock, () => { }))
        {
            app.Shell.Zoom.ZoomInCommand.Execute(null);
            app.Shell.Zoom.ZoomInCommand.Execute(null);
            ShellViewModel prod = app.Shell;
            _ = app.SwitchTo("dev");
            Assert.AreNotSame(prod, app.Shell);
            Assert.AreSame(prod.Zoom, app.Shell.Zoom);
            Assert.AreSame(app.Settings, app.Shell.Pages[^1]);
        }

        using ComposedApp again = Composition.FromSettings(folders, clock, () => { });
        Assert.AreEqual(1.2, again.Shell.Zoom.Level);

        using ComposedApp demo = Composition.Demo(clock, TimeSpan.Zero);
        demo.Shell.Zoom.ZoomInCommand.Execute(null);
        Assert.AreEqual(1.2, LookFile.Read(folders.LookFile).Zoom);
        Assert.AreEqual("None (demo mode)", demo.Settings.SettingsFileText);
    }

    // Times in UTC, once chosen, are how a runbook's table shows them from its next run, and are
    // kept for the next start; the demo starts on this computer's zone and keeps nothing.
    [TestMethod]
    public void The_time_zone_chosen_is_applied_to_the_pages_at_once_and_kept_for_the_next_start_but_never_by_the_demo()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"}}}}
            """);
        using (ComposedApp app = Composition.FromSettings(folders, clock, () => { }))
        {
            Assert.AreEqual((TimesChoice.System, "2026-12-16 10:52:13"), (app.Settings.Times!.Chosen, Found(app.Shell)));
            app.Settings.Times.Chosen = TimesChoice.Utc;
            Assert.AreEqual("2026-12-16 08:52:13", Found(app.Shell));
        }

        using ComposedApp again = Composition.FromSettings(folders, clock, () => { });
        Assert.AreEqual((TimesChoice.Utc, "2026-12-16 08:52:13"), (again.Settings.Times!.Chosen, Found(again.Shell)));

        using ComposedApp demo = Composition.Demo(clock, TimeSpan.Zero);
        Assert.AreEqual(TimesChoice.System, demo.Settings.Times!.Chosen);
        demo.Settings.Times.Chosen = TimesChoice.System;
        Assert.AreEqual(TimesChoice.Utc, LookFile.Read(folders.LookFile).Times);

        // A runbook page's first step, as if a run had found a time: the time as its table draws it.
        static string Found(ShellViewModel shell)
        {
            RunbookStepViewModel step = shell.Pages.OfType<RunbookPageViewModel>().First().Steps[0];
            step.Apply(new StepReport(step.Id, StepState.Succeeded, new StepOutcome(step.Step.Name, [], new StepTable(["At"], [["2026-12-16T08:52:13Z"]])), null, TimeSpan.Zero));
            return step.Grid!.Rows[0].Cells[0].Shown;
        }
    }

    // The app's own checks let an operator with nothing after it through; Microsoft's parser does not.
    [TestMethod]
    public void Microsofts_kql_parser_starts_off_is_turned_on_for_every_profiles_hunting_and_kept_for_the_next_start_but_never_by_the_demo()
    {
        const string WhereAlone = "DeviceLogonEvents\n| where";
        AppFolders folders = Write("""
            {"microsoft":{"profiles":{"prod":{"tenant_id":"TENANT"},"dev":{"tenant_id":"TENANT"}}}}
            """);
        using (ComposedApp app = Composition.FromSettings(folders, clock, () => { }))
        {
            HuntPageViewModel prod = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
            prod.Query = WhereAlone;
            Assert.IsFalse(app.Settings.Kql.Checks.UsesMicrosoft);
            Assert.IsFalse(prod.HasProblems);
            Assert.IsFalse(File.Exists(folders.KqlParserFile));

            app.Settings.Kql.Checks.UsesMicrosoft = true;

            Assert.IsTrue(prod.HasErrors);
            Assert.IsFalse(prod.RunCommand.CanExecute(null));
            _ = app.SwitchTo("dev");
            HuntPageViewModel dev = app.Shell.Pages.OfType<HuntPageViewModel>().Single();
            Assert.AreNotSame(prod, dev);
            dev.Query = WhereAlone;
            Assert.IsTrue(dev.HasErrors);
        }

        Assert.IsTrue(KqlParserFile.Read(folders.KqlParserFile));
        using (ComposedApp again = Composition.FromSettings(folders, clock, () => { }))
        {
            HuntPageViewModel hunt = again.Shell.Pages.OfType<HuntPageViewModel>().Single();
            hunt.Query = WhereAlone;
            Assert.IsTrue(again.Settings.Kql.Checks.UsesMicrosoft);
            Assert.IsTrue(hunt.HasErrors);
        }

        using ComposedApp demo = Composition.Demo(clock, TimeSpan.Zero);
        Assert.IsFalse(demo.Settings.Kql.Checks.UsesMicrosoft);
        demo.Settings.Kql.Checks.UsesMicrosoft = true;
        demo.Settings.Kql.Checks.UsesMicrosoft = false;
        Assert.IsTrue(KqlParserFile.Read(folders.KqlParserFile), "The demo wrote the person's choice.");
    }

    private AppFolders Write(string json)
    {
        AppFolders folders = Folders();
        Directory.CreateDirectory(folders.Settings);
        File.WriteAllText(folders.SettingsFile, json.Replace("TENANT", "aaaaaaaa-0000-0000-0000-000000000001", StringComparison.Ordinal));
        return folders;
    }

    // The rail from the Jira page to the Setup check: where the runbooks go.
    private static string Runbooks(ShellViewModel shell) =>
        string.Join(' ', shell.Pages.Select(page => page.Id).SkipWhile(id => id != "jira").TakeWhile(id => id != "diagnostics"));

    private static RunbookPageViewModel Mine(ShellViewModel shell) =>
        shell.Pages.OfType<RunbookPageViewModel>().Single(page => page.Id == "runs/mine");
}
