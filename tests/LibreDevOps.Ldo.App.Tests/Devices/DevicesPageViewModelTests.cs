using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.Testing.Runbooks;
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
        SpokenLines.AssertEachSaysWhatItIs(page);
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
    public async Task A_device_chosen_has_its_open_alerts_and_its_vulnerabilities_read_once()
    {
        DevicesPageViewModel page = Page();
        page.NamesText = "lt-con-0142 srv-sql-01 web02 nope";
        await page.LookUpCommand.ExecuteAsync(null);
        Assert.IsNull(page.Rows[3].Findings, "a name not in Defender has nothing to read");

        page.ChooseCommand.Execute(page.Rows[0]);
        await page.FindingsRead;
        DeviceFindingsViewModel laptop = page.Rows[0].Findings!;

        Assert.AreEqual(("2 open, 1 resolved.", false), (laptop.AlertsText, laptop.IsLoading));
        Assert.AreEqual(
            "MEDIUM Medium A file downloaded from the internet was run from a Downloads folder (36 min ago · New · incident 4127)|HIGH High Suspicious PowerShell download cradle (38 min ago · New · incident 4127)",
            string.Join('|', laptop.Alerts.Select(alert => $"{alert.Severity} {alert.SeverityText} {alert.Title} ({alert.Caption})")));
        Assert.AreEqual("High 2 · Low 1", laptop.VulnerabilitiesText);
        Assert.AreEqual(
            "CVE-2026-21188 8.8 exploit verified|CVE-2026-20977 7.8 public exploit|CVE-2026-19044 3.3 ",
            string.Join('|', laptop.Vulnerabilities.Select(found => $"{found.Id} {found.Score} {found.ExploitText}")));
        Assert.AreEqual("Web browser use after free in the rendering engine", laptop.Vulnerabilities[0].Description);

        int asked = network.Asked.Count;
        page.ChooseCommand.Execute(page.Rows[0]);
        page.ChooseCommand.Execute(page.Rows[0]);
        await page.FindingsRead;
        Assert.HasCount(asked, network.Asked, "a device chosen again is not read again");

        page.ChooseCommand.Execute(page.Rows[2]);
        await page.FindingsRead;
        Assert.AreEqual(("No alerts.", "None found."), (page.Rows[2].Findings!.AlertsText, page.Rows[2].Findings!.VulnerabilitiesText));
        page.ChooseCommand.Execute(page.Rows[3]);
        await page.FindingsRead;
        Assert.AreEqual("nope", page.Selected!.Name);
    }

    [TestMethod]
    public async Task A_device_chosen_is_shown_as_entra_and_intune_hold_it_with_what_looks_wrong_across_the_three()
    {
        DevicesPageViewModel page = Page();
        page.NamesText = "lt-con-0142 lt-con-0087 lt-con-0200";
        await page.LookUpCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[0]);
        await page.FindingsRead;
        DeviceRecordsViewModel laptop = page.Rows[0].Records!;
        page.ChooseCommand.Execute(page.Rows[1]);
        await page.FindingsRead;
        DeviceRecordsViewModel twice = page.Rows[1].Records!;
        page.ChooseCommand.Execute(page.Rows[2]);
        await page.FindingsRead;
        DeviceRecordsViewModel missing = page.Rows[2].Records!;

        Assert.AreEqual("Fine Its records in Defender, Entra and Intune look right.", string.Join('|', laptop.Notes.Select(note => $"{note.Level} {note.Text}")));
        EntraLineViewModel joined = laptop.EntraLines.Single();
        Assert.AreEqual(("Entra joined · enabled", "Windows 10.0.26100.2605 · signed in 2 h 0 min ago"), (joined.Title, joined.Caption));
        Assert.AreEqual("Groups: All Windows devices (dynamic), Defender pilot ring, Finance laptops", joined.GroupsText);
        IntuneLineViewModel managed = laptop.IntuneLines.Single();
        Assert.AreEqual(("Compliant", true, "MDM · synced 2 h 0 min ago · Company", "morgan.lee@contoso.example · serial PF4K2X01"), (managed.ComplianceText, managed.IsCompliant, managed.Caption, managed.UserText));

        Assert.AreEqual(
            "2 Entra objects share this name: the older ones are likely stale registrations.|Entra object 0a6f1c2e-3b4d-4e5f-8a9b-0c1d2e3f4a03 is disabled.|Intune's compliance state is noncompliant.",
            string.Join('|', twice.Notes.Select(note => note.Text)));
        Assert.AreEqual("Entra joined · enabled|Entra joined · disabled", string.Join('|', twice.EntraLines.Select(line => line.Title)));
        Assert.AreEqual(("In no groups.", true), (twice.EntraLines[1].GroupsText, twice.EntraLines[1].IsDisabled));
        Assert.AreEqual("Not compliant", twice.IntuneLines.Single().ComplianceText);

        Assert.AreEqual("Warning No Defender record.", string.Join('|', missing.Notes.Select(note => $"{note.Level} {note.Text}")));
        Assert.HasCount(1, missing.EntraLines);
        Assert.AreEqual(string.Empty, missing.IntuneText);
    }

    [TestMethod]
    public async Task Intune_refused_says_what_it_needs_and_nothing_is_said_to_look_fine()
    {
        DevicesPageViewModel page = Page();
        network.DeviceRecords.RefusesIntune = true;
        page.NamesText = "lt-con-0142 web01";
        await page.LookUpCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[0]);
        await page.FindingsRead;
        DeviceRecordsViewModel laptop = page.Rows[0].Records!;
        page.ChooseCommand.Execute(page.Rows[1]);
        await page.FindingsRead;
        DeviceRecordsViewModel server = page.Rows[1].Records!;

        Assert.AreEqual("Warning Intune could not be read: see below.", string.Join('|', laptop.Notes.Select(note => $"{note.Level} {note.Text}")));
        Assert.IsTrue(laptop.HasIntuneProblem);
        Assert.Contains("DeviceManagementManagedDevices.Read.All", laptop.IntuneProblem);
        Assert.HasCount(1, laptop.EntraLines);
        Assert.AreEqual(("No device object has this name.", "Not in Entra.|2 Defender records: the newest is shown.|Defender has no Entra device ID for it: it is not Entra joined or registered."), (server.EntraText, string.Join('|', server.Notes.Skip(1).Select(note => note.Text))));
    }

    [TestMethod]
    public async Task Vulnerabilities_refused_say_what_they_need_and_leave_the_alerts_shown()
    {
        DevicesPageViewModel page = Page();
        network.Defender.RefusesVulnerabilities = true;
        page.NamesText = "lt-con-0087";
        await page.LookUpCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[0]);
        await page.FindingsRead;
        DeviceFindingsViewModel findings = page.Rows[0].Findings!;

        Assert.AreEqual(("1 open, 1 resolved.", false), (findings.AlertsText, findings.HasAlertsProblem));
        Assert.AreEqual("INFORMATIONAL Informational", $"{findings.Alerts[0].Severity} {findings.Alerts[0].SeverityText}");
        Assert.IsTrue(findings.HasVulnerabilitiesProblem);
        Assert.Contains("Vulnerability.Read", findings.VulnerabilitiesProblem);
        Assert.IsEmpty(findings.Vulnerabilities);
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

    [TestMethod]
    public async Task The_timeline_button_opens_the_chosen_devices_timeline_by_its_defender_name()
    {
        List<string> opened = [];
        DevicesPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, Copy, name =>
        {
            opened.Add(name);
            return Task.CompletedTask;
        });
        Assert.IsTrue(page.CanOpenTimeline);
        await page.OpenTimelineCommand.ExecuteAsync(null);
        page.NamesText = "lt-con-0142";
        await page.LookUpCommand.ExecuteAsync(null);

        page.Selected = page.Rows[0];
        await page.OpenTimelineCommand.ExecuteAsync(null);

        Assert.AreEqual("lt-con-0142.contoso.example", opened.Single());
        Assert.IsFalse(Page().CanOpenTimeline);
    }

    // Opened from a runbook's devices gone quiet check: the longest "not seen for" within its days, read again.
    [TestMethod]
    [DataRow(14, 7, "3 devices not seen for 7 days.")]
    [DataRow(30, 30, "2 devices not seen for 30 days.")]
    [DataRow(365, 90, "1 device not seen for 90 days.")]
    [DataRow(3, 7, "3 devices not seen for 7 days.")]
    public async Task Opened_from_a_devices_check_it_reads_the_devices_quiet_as_long_as_the_check_said(int days, int chosen, string count)
    {
        DevicesPageViewModel page = Page();

        page.Follow(new DevicesStep("quiet", Words, Words, sessions.For(DemoTenant.Profile).Machines, [], days));
        await page.ReadStaleCommand.ExecutionTask!;

        Assert.AreEqual((chosen, count), (page.StaleChoices.Single(choice => choice.IsChosen).Days, page.CountText));
    }

    [TestMethod]
    public void A_step_of_another_kind_reads_nothing()
    {
        DevicesPageViewModel page = Page();

        page.Follow(FakeStep.Passing("a"));

        Assert.IsEmpty(network.Asked);
        Assert.AreEqual(30, page.StaleChoices.Single(choice => choice.IsChosen).Days);
    }

    private static readonly Phrase Words = new(new TextEntry("test.words", "Devices"), []);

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
