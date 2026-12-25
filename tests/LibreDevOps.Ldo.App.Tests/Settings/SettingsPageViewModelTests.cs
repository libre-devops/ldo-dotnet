using System.Runtime.InteropServices;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class SettingsPageViewModelTests
{
    [TestMethod]
    public void The_page_says_what_the_app_is_and_copies_it_for_a_bug_report()
    {
        List<string> copied = [];
        bool free = true;
        SettingsPageViewModel page = new(new ZoomViewModel(), "1.2.3", @"C:\Users\you\AppData\Roaming\ldo-dotnet\settings.json", text =>
        {
            if (free)
            {
                copied.Add(text);
            }

            return free;
        });

        Assert.AreEqual(("settings", "Settings", "My SOC Shift 1.2.3"), (page.Id, page.Name, page.VersionText));
        Assert.Contains(RuntimeInformation.FrameworkDescription, page.RuntimeText);
        Assert.EndsWith("settings.json", page.SettingsFileText);

        page.CopyAboutCommand.Execute(null);
        Assert.AreEqual($"My SOC Shift 1.2.3{Environment.NewLine}{page.RuntimeText}", copied.Single());
        Assert.AreEqual("Copied.", page.CopiedText);

        free = false;
        page.CopyAboutCommand.Execute(null);
        Assert.AreEqual("Couldn't copy: the clipboard is in use. Try again.", page.CopiedText);
    }

    [TestMethod]
    public void The_demo_has_no_settings_file_and_every_shortcut_says_what_it_does()
    {
        SettingsPageViewModel page = new(new ZoomViewModel(), "1.2.3", null, _ => true);

        Assert.AreEqual("None (demo mode)", page.SettingsFileText);
        Assert.IsTrue(page.Shortcuts.All(shortcut => shortcut.Keys.Length > 0 && shortcut.What.Length > 0));
        Assert.Contains("Ctrl+K", page.Shortcuts.Select(shortcut => shortcut.Keys));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    // Microsoft's parser is off until the person turns it on, and its licence is there to read first.
    [TestMethod]
    public void The_demo_opens_from_a_real_tenants_page_and_is_not_offered_in_the_demo()
    {
        int opened = 0;
        SettingsPageViewModel page = new(new ZoomViewModel(), "1.2.3", @"C:\settings.json", _ => true) { OpenDemo = () => opened++ };
        SettingsPageViewModel demo = new(new ZoomViewModel(), "1.2.3", null, _ => true);

        page.OpenTheDemoCommand.Execute(null);
        demo.OpenTheDemoCommand.Execute(null);

        Assert.AreEqual((true, 1), (page.HasDemo, opened));
        Assert.IsFalse(demo.HasDemo);
        Assert.AreEqual(("Open the demo", "Opens a second window with sample tenant data. No requests are sent."), (AppTexts.SettingsDemo.Format(), AppTexts.SettingsDemoNote.Format()));
    }

    [TestMethod]
    public void Microsofts_kql_parser_is_off_with_its_licence_to_read()
    {
        SettingsPageViewModel page = new(new ZoomViewModel(), "1.2.3", null, _ => true);

        Assert.IsFalse(page.Kql.Checks.UsesMicrosoft);
        Assert.AreEqual(AppTexts.KqlParserLicenceMissing.Format(), page.Kql.LicenceText);
    }

    [TestMethod]
    public void The_choice_of_time_zone_shows_when_there_is_one()
    {
        TimesViewModel times = new(new ShownClock(new FakeTimeProvider()));

        Assert.AreSame(times, new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true, times: times).Times);
        Assert.IsFalse(new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true).HasTimes);
    }

    // The APIs part shows wherever a profile is open, with or without APIs; on the welcome page it doesn't.
    [TestMethod]
    public void The_apis_show_when_a_profile_is_open()
    {
        ApisViewModel apis = new(null);

        Assert.AreSame(apis, new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true) { Apis = apis }.Apis);
        Assert.IsTrue(new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true) { Apis = apis }.HasApis);
        Assert.IsFalse(new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true).HasApis);
    }

    [TestMethod]
    public void The_scheduled_runbooks_show_when_there_are_some_and_offer_the_runbooks_there_are_as_the_page_is_shown()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
        using RunHistory history = new(null);
        List<RunbookPageViewModel> pages = [];
        using ScheduleWatch watch = new(clock, [new Schedule("book", new TimeOnly(8, 0), ScheduleDays.Weekdays)], _ => { }, id => pages.FirstOrDefault(page => page.Id == id), _ => { });
        SettingsPageViewModel page = new(new ZoomViewModel(), "1.2.3", null, _ => true, schedules: new SchedulesViewModel(watch, () => pages));
        page.Schedules!.AddCommand.Execute(null);
        pages.Add(new RunbookPageViewModel(FakeStep.Book(FakeStep.Passing("a")), new RunbookRunner(clock), clock, history));

        page.IsShown = true;

        Assert.IsTrue(page.HasSchedules);
        Assert.AreEqual(("A runbook for tests", false), (page.Schedules.Rows.Single().Name, page.Schedules.Rows.Single().IsGone));
        Assert.AreEqual("A runbook for tests", string.Join('|', page.Schedules.Adding!.Runbooks.Select(choice => choice.Text)));
        SpokenLines.AssertEachSaysWhatItIs(page);
        page.IsShown = false;
        Assert.IsFalse(new SettingsPageViewModel(new ZoomViewModel(), "1.2.3", null, _ => true).HasSchedules);
    }
}
