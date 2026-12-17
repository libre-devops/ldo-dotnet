using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Timeline;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Timeline;

[TestClass]
public sealed class TimelinePageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public TimelinePageViewModelTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_read_shows_the_devices_day_newest_first_with_each_kinds_count()
    {
        TimelinePageViewModel page = Page();
        Assert.IsFalse(page.ReadCommand.CanExecute(null), "There is no device to read yet.");
        Assert.AreEqual("Type a device's name and read its timeline.", page.CountText);

        await page.OpenAsync("lt-con-0142");

        Assert.AreEqual("14 events on lt-con-0142 in the last 24 hours. 14 shown.", page.CountText);
        Assert.AreEqual("Processes 3|Network 3|Files 2|Registry 1|Logons 1|Image loads 1|Other 1|Alerts 2", Counts(page));
        TimelineRowViewModel first = page.Rows[0];
        Assert.AreEqual(("2026-12-16 08:56:00", "Other", "AntivirusDetection", "morgan.lee · invoice-2291.exe"), (first.TimeText, first.KindText, first.Action, first.Caption));
        Assert.AreEqual(("ALERT", "Alert", "Medium"), (page.Rows[2].KindKey, page.Rows[2].KindText, page.Rows[2].Action));
        Assert.IsFalse(page.HasNote);
        Assert.AreEqual("POST graph.microsoft.com/v1.0/security/runHuntingQuery", network.Asked.Single());
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task Kinds_and_words_narrow_what_is_shown_without_reading_again()
    {
        TimelinePageViewModel page = Page();
        await page.OpenAsync("lt-con-0142.contoso.example");

        page.ToggleKindCommand.Execute(page.Kinds[0]);
        Assert.AreEqual("14 events on lt-con-0142.contoso.example in the last 24 hours. 11 shown.", page.CountText);
        Assert.IsFalse(page.Rows.Any(row => row.KindKey == "PROCESS"));
        page.ToggleKindCommand.Execute(page.Kinds[0]);
        page.FilterText = "203.0.113.66";
        Assert.AreEqual("network process", string.Join(' ', page.Rows.Select(row => row.Event.Kind)));
        page.FilterText = "high download";
        Assert.AreEqual("da4127-1", page.Rows.Single().Event.Id);
        page.ToggleKindCommand.Execute(null);
        Assert.HasCount(1, network.Asked);
    }

    [TestMethod]
    public async Task Kinds_left_out_are_not_asked_for_and_turning_one_on_says_to_read_again()
    {
        TimelinePageViewModel page = Page();
        page.ToggleKindCommand.Execute(page.Kinds[5]);
        page.ToggleKindCommand.Execute(page.Kinds[1]);

        await page.OpenAsync("lt-con-0142");

        Assert.AreEqual("10 events on lt-con-0142 in the last 24 hours. 10 shown.", page.CountText);
        Assert.AreEqual("Processes 3|Network |Files 2|Registry 1|Logons 1|Image loads |Other 1|Alerts 2", Counts(page));
        page.ToggleKindCommand.Execute(page.Kinds[5]);
        page.ToggleKindCommand.Execute(page.Kinds[1]);
        Assert.AreEqual("Read again to add Network, Image loads.", page.NoteText);
        await page.ReadCommand.ExecuteAsync(null);
        Assert.IsFalse(page.HasNote);
    }

    [TestMethod]
    public async Task A_rebuilt_device_says_its_events_come_from_two_devices_of_the_name()
    {
        TimelinePageViewModel page = Page();
        page.DeviceText = "lt-con-0087";
        page.ChooseWindowCommand.Execute(page.Windows[2]);
        await page.ReadCommand.ExecuteAsync(null);
        Assert.AreEqual(("2 events on lt-con-0087 in the last 7 days. 2 shown.", false), (page.CountText, page.HasNote));

        page.ChooseWindowCommand.Execute(page.Windows[3]);
        page.ChooseWindowCommand.Execute(null);
        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("3 events on lt-con-0087 in the last 30 days. 3 shown.", page.CountText);
        Assert.AreEqual(
            "These come from 2 devices with the name, as a rebuilt device keeps its name and gets a new id: lt-con-0087.contoso.example (5f22eae02c33096ad93ed2aa568b176ff81f83c4), lt-con-0087.contoso.example (0d9e8f7a6b5c4d3e2f1a0b9c8d7e6f5a4b3c2d1e).",
            page.NoteText);
    }

    [TestMethod]
    public async Task An_event_chosen_shows_the_rest_of_it_and_its_detail_copies()
    {
        TimelinePageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        await page.OpenAsync("lt-con-0142");
        TimelineRowViewModel alert = page.Rows.First(row => row.Event.Id == "da4127-1");

        page.ChooseCommand.Execute(alert);

        Assert.AreEqual(
            "Time 2026-12-16 08:52:00|Kind Alert|Severity High|Title Suspicious PowerShell download cradle|Account -|Process -|Device lt-con-0142.contoso.example|Device ID 186cfe7215d5730b6263b32d5b63215c8dcc0f39|Alert ID da4127-1",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        page.CopyDetailCommand.Execute(null);
        Assert.AreEqual(("Suspicious PowerShell download cradle", "Event detail copied."), (copied.Single(), toasts.Single().Text));
        Assert.StartsWith("Action ", page.Rows[0].Facts[2].Label + " ");

        page.FilterText = "gpupdate";
        Assert.IsFalse(page.HasSelected);
        page.FilterText = string.Empty;
        page.ChooseCommand.Execute(page.Rows[0]);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public async Task A_detail_that_will_not_copy_says_so()
    {
        TimelinePageViewModel page = new(sessions.For(DemoTenant.Profile), clock, _ => false);
        page.Toasted += (_, note) => toasts.Add(note);
        await page.OpenAsync("ws-con-0019");
        page.ChooseCommand.Execute(page.Rows[0]);

        page.CopyDetailCommand.Execute(null);

        Assert.IsTrue(toasts.Single().IsFailure);
    }

    [TestMethod]
    public async Task A_name_that_is_not_a_device_name_and_no_kinds_are_said_without_asking()
    {
        TimelinePageViewModel page = Page();

        await page.OpenAsync("lt con 0142");
        Assert.Contains("is not a device name", page.WarningText);

        foreach (KindChoice kind in page.Kinds)
        {
            page.ToggleKindCommand.Execute(kind);
        }

        await page.OpenAsync("lt-con-0142");
        Assert.Contains("No kind of event was chosen.", page.WarningText);
        Assert.AreEqual((false, false), (page.HasRows, page.IsLoading));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public void The_palette_opens_the_page()
    {
        TimelinePageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Read a device's timeline from Advanced Hunting", "Timeline", page, null), (item.Name, item.Detail, item.Page, item.Action));
    }

    private static string Counts(TimelinePageViewModel page) => string.Join('|', page.Kinds.Select(kind => $"{kind.Text} {kind.CountText}"));

    private TimelinePageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, text =>
    {
        copied.Add(text);
        return true;
    });
}
