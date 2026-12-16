using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Devices;

[TestClass]
public sealed class DevicesPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];
    private bool clipboardBusy;

    public DevicesPageViewModelTests()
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
    public async Task Names_pasted_are_looked_up_each_with_its_record_and_one_not_found_marks_the_rail()
    {
        DevicesPageViewModel page = Page();
        Assert.AreEqual(("Look a device up, or list those not seen lately.", false), (page.CountText, page.HasRows));
        page.NamesText = "lt-con-0142.contoso.example\r\nweb01, web02.contoso.example nope";

        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual("3 of 4 found in Defender.", page.CountText);
        Assert.AreEqual(
            "lt-con-0142.contoso.example Active Good|web01.contoso.example Active Good|web02 Active Good|nope Not in Defender Problem",
            string.Join('|', page.Rows.Select(row => $"{row.Name} {row.HealthText} {row.Tone}")));
        Assert.AreEqual(("asked as web01", "2 records", "Windows 11 24H2"), (page.Rows[1].AskedText, page.Rows[1].RecordsText, page.Rows[0].OsText));
        Assert.AreEqual((PageMark.Attention, "1 name not in Defender"), (page.Mark, page.MarkText));

        page.ChooseCommand.Execute(page.Rows[1]);
        Assert.IsTrue(page.Selected!.HasOthers);
        Assert.StartsWith("Inactive, last seen 95 d ago: ", page.Selected.Others.Single());
        Assert.AreEqual("Linux 22.04", page.Selected.Facts.Single(fact => fact.Label == "Operating system").Value);
        await page.ReadStaleCommand.ExecuteAsync(null);
        Assert.IsFalse(page.HasSelected, "the stale web01 is the other record, so the choice is not carried to it");
        page.ChooseCommand.Execute(page.Rows[0]);
        await page.ReadStaleCommand.ExecuteAsync(null);
        Assert.AreEqual("web01.contoso.example", page.Selected?.Name);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsFalse(page.HasSelected);
    }

    [TestMethod]
    public async Task Names_are_checked_before_anything_is_read()
    {
        DevicesPageViewModel page = Page();

        await page.LookUpCommand.ExecuteAsync(null);
        string none = page.NamesProblem;
        page.NamesText = "web01 bad'name";
        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual("Give a device name to look up, or paste a list.", none);
        Assert.StartsWith("'bad'name' is not a device name that can go in a query. Use the host name or FQDN", page.NamesProblem);
        Assert.IsFalse(page.HasRows);
    }

    [TestMethod]
    public async Task Devices_not_seen_lately_come_the_one_silent_longest_first_over_the_days_chosen()
    {
        DevicesPageViewModel page = Page();

        await page.ReadStaleCommand.ExecuteAsync(null);
        string month = string.Join(' ', page.Rows.Select(row => row.Name));
        string monthCount = page.CountText;
        await page.ChooseStaleCommand.ExecuteAsync(page.StaleChoices[0]);

        Assert.AreEqual("web01.contoso.example lt-con-0077.contoso.example", month);
        Assert.AreEqual("2 devices not seen for 30 days.", monthCount);
        Assert.AreEqual(("3 devices not seen for 7 days.", "7 days", true), (page.CountText, page.StaleChoices[0].Text, page.StaleChoices[0].IsChosen));
        Assert.AreEqual((PageMark.Attention, "3 devices not seen lately"), (page.Mark, page.MarkText));

        // The second record of web01 has been quiet for 95 days.
        await page.ChooseStaleCommand.ExecuteAsync(page.StaleChoices[2]);
        Assert.AreEqual(("1 device not seen for 90 days.", "1 device not seen lately"), (page.CountText, page.MarkText));
        network.Defender.RefusesReads = false;
        await page.ReadStaleCommand.ExecuteAsync(null);
        Assert.AreEqual("web01.contoso.example", page.Rows.Single().Name);
    }

    [TestMethod]
    public async Task A_refusal_says_what_reading_devices_needs_and_a_later_read_clears_it()
    {
        DevicesPageViewModel page = Page();
        network.Defender.RefusesReads = true;

        await page.ReadStaleCommand.ExecuteAsync(null);
        Assert.IsTrue(page.HasWarning);
        Assert.Contains("Machine.Read.All", page.WarningText);

        network.Defender.RefusesReads = false;
        await page.ReadStaleCommand.ExecuteAsync(null);
        Assert.IsFalse(page.HasWarning);
    }

    [TestMethod]
    public async Task The_chosen_devices_id_is_copied_and_a_busy_clipboard_says_so()
    {
        DevicesPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        page.NamesText = "web02";
        await page.LookUpCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);

        page.CopyIdCommand.Execute(null);
        clipboardBusy = true;
        page.CopyIdCommand.Execute(page.Rows[0]);

        Assert.AreEqual(page.Rows[0].Machine!.Id, copied.Single());
        Assert.AreEqual(("Copied the Defender ID of web02.", false), (toasts[0].Text, toasts[0].IsFailure));
        Assert.IsTrue(toasts[1].IsFailure);
        Assert.AreEqual("List devices not seen lately", page.PaletteActions.Single().Name);
    }

    private DevicesPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, Copy);

    private bool Copy(string text)
    {
        if (clipboardBusy)
        {
            return false;
        }

        copied.Add(text);
        return true;
    }
}
