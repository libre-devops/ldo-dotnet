using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Devices;

[TestClass]
public sealed class DeviceChecksPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public DeviceChecksPageViewModelTests()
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
    public async Task A_check_shows_each_device_a_column_a_check_and_marks_the_rail_for_those_not_right()
    {
        DeviceChecksPageViewModel page = Page();
        Assert.AreEqual(("Not checked yet.", false), (page.CountText, page.HasRows));
        page.NamesText = "lt-con-0142.contoso.example\r\nkiosk-07.contoso.example, lt-con-0200";
        page.Active = true;

        await page.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual("lt-con-0142.contoso.example kiosk-07.contoso.example lt-con-0200", string.Join(' ', page.Rows.Select(row => row.Name)));
        Assert.AreEqual("In Entra 3 of 3 True|Onboarded 2 of 3 False|Active 1 of 3 False", string.Join('|', page.Columns.Select(column => $"{column.Label} {column.CountText} {column.AllMet}")));
        Assert.AreEqual("MET present|MET onboarded, NoSensorData|UNMET NoSensorData", string.Join('|', page.Rows[1].Cells.Select(cell => $"{cell.StatusKey} {cell.Detail}")));
        Assert.AreEqual("True False False", string.Join(' ', page.Rows.Select(row => row.Complete)));
        Assert.AreEqual(("1 of 3 meet every check.", true), (page.CountText, page.HasRows));
        Assert.AreEqual((PageMark.Attention, "2 devices not yet right"), (page.Mark, page.MarkText));
        Assert.IsFalse(page.HasProblem);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task Tags_and_groups_are_split_by_commas_or_lines_and_repeated_ones_dropped()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142";
        page.TagsText = "Finance, finance\nVIP";
        page.GroupsText = "Finance laptops;Defender pilot ring";
        page.DeviceGroupsText = " Laptops ";

        await page.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual("In Entra|Onboarded|Tag Finance|Tag VIP|Device group Laptops|Group Finance laptops|Group Defender pilot ring", string.Join('|', page.Columns.Select(column => column.Label)));
        Assert.AreEqual("MET MET MET UNMET MET MET MET", string.Join(' ', page.Rows[0].Cells.Select(cell => cell.StatusKey)));
        Assert.AreEqual((PageMark.Attention, "1 device not yet right"), (page.Mark, page.MarkText));
    }

    [TestMethod]
    public async Task Antivirus_up_to_date_and_a_signature_version_are_two_more_columns()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142, kiosk-07";
        page.AntivirusUpToDate = true;
        page.SignatureAtLeast = " 1.419.0.0 ";

        await page.CheckCommand.ExecuteAsync(null);

        Assert.AreEqual("In Entra|Onboarded|Antivirus up to date|Signature at least 1.419.0.0", string.Join('|', page.Columns.Select(column => column.Label)));
        Assert.AreEqual("UNMET out of date, 1.405.12.0|UNMET 1.405.12.0", string.Join('|', page.Rows[1].Cells.Skip(2).Select(cell => $"{cell.StatusKey} {cell.Detail}")));
        Assert.IsTrue(page.Rows[0].Complete);
    }

    [TestMethod]
    public async Task A_signature_version_that_is_not_one_is_said_before_anything_is_sent()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142";
        page.SignatureAtLeast = "latest";

        await page.CheckCommand.ExecuteAsync(null);

        Assert.StartsWith("'latest' is not a version", page.Problem);
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task Nothing_to_check_and_nothing_asked_are_said_before_anything_is_sent()
    {
        DeviceChecksPageViewModel page = Page();

        await page.CheckCommand.ExecuteAsync(null);
        Assert.AreEqual("Give a device name to look up, or paste a list.", page.Problem);

        page.NamesText = "web01";
        page.InEntra = false;
        page.Onboarded = false;
        await page.CheckCommand.ExecuteAsync(null);
        Assert.StartsWith("Nothing is asked of the devices. Choose at least one:", page.Problem);

        page.Onboarded = true;
        page.GroupsText = "Nobody's group";
        await page.CheckCommand.ExecuteAsync(null);
        Assert.AreEqual(("No Entra group is Nobody's group.", false), (page.Problem, page.HasRows));
        Assert.IsTrue(page.HasProblem);
        Assert.HasCount(1, network.Asked);
    }

    [TestMethod]
    public async Task The_results_copy_as_csv_a_device_a_line()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142, web02";
        await page.CheckCommand.ExecuteAsync(null);

        page.CopyResultsCommand.Execute(null);

        Assert.AreEqual(
            "Device,In Entra,Onboarded\r\nlt-con-0142,MET: present,\"MET: onboarded, Active\"\r\nweb02,UNMET: not in Entra,\"MET: onboarded, Active\"\r\n",
            copied.Single().ReplaceLineEndings("\r\n"));
        Assert.AreEqual(("Copied 2 devices as CSV.", false), (toasts.Single().Text, toasts.Single().IsFailure));
    }

    [TestMethod]
    public async Task A_watch_rechecks_only_the_devices_not_yet_right_until_stopped()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142, kiosk-07";
        page.Active = true;
        Task first = Said(page, "Pass 1");

        Task watch = page.WatchCommand.ExecuteAsync(null);
        await first;

        Assert.AreEqual("Pass 1 done. The next is at 09:35, for the devices not yet right.", page.WatchText);
        Assert.AreEqual((true, false, false), (page.IsWatching, page.IsIdle, page.CheckCommand.CanExecute(null)));
        int asked = network.Asked.Count;
        Task second = Said(page, "Pass 2");
        clock.Advance(TimeSpan.FromMinutes(5));
        await second;

        List<string> again = [.. network.Asked.Skip(asked)];
        Assert.IsTrue(again.Any(request => request.Contains("kiosk-07", StringComparison.Ordinal)));
        Assert.IsFalse(again.Any(request => request.Contains("lt-con-0142", StringComparison.Ordinal)), "A device already right is not checked again.");
        Assert.AreEqual("lt-con-0142 kiosk-07", string.Join(' ', page.Rows.Select(row => row.Name)));

        page.StopCommand.Execute(null);
        await watch;

        Assert.AreEqual(("Stopped watching.", false, true), (page.WatchText, page.IsWatching, page.CheckCommand.CanExecute(null)));
    }

    [TestMethod]
    public async Task A_watch_whose_devices_are_all_right_ends_and_says_so()
    {
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142";
        page.ChooseIntervalCommand.Execute(page.Intervals[0]);

        await page.WatchCommand.ExecuteAsync(null);

        Assert.AreEqual(("Every device met every check, after 1 pass.", false), (page.WatchText, page.IsWatching));
        Assert.AreEqual("Every device now meets every check.", toasts.Single().Text);
        Assert.AreEqual((PageMark.None, "True False False"), (page.Mark, string.Join(' ', page.Intervals.Select(choice => choice.IsChosen))));
        Assert.AreEqual("2 min", page.Intervals[0].Text);
    }

    [TestMethod]
    public async Task A_watch_whose_sign_in_is_refused_ends_with_the_problem()
    {
        network.DeviceRecords.RefusesIntune = true;
        DeviceChecksPageViewModel page = Page();
        page.NamesText = "lt-con-0142";
        page.InIntune = true;

        await page.WatchCommand.ExecuteAsync(null);

        Assert.Contains("DeviceManagementManagedDevices.Read.All", page.Problem);
        Assert.AreEqual((false, string.Empty), (page.IsWatching, page.WatchText));
    }

    [TestMethod]
    public void The_palette_offers_a_check()
    {
        DeviceChecksPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Check devices against what is expected of them", "Device checks", page.CheckCommand), (item.Name, item.Detail, item.Action));
        Assert.AreEqual("device-checks", page.Kind);
    }

    private static Task Said(DeviceChecksPageViewModel page, string start)
    {
        TaskCompletionSource said = new(TaskCreationOptions.RunContinuationsAsynchronously);
        page.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(DeviceChecksPageViewModel.WatchText) && page.WatchText.StartsWith(start, StringComparison.Ordinal))
            {
                said.TrySetResult();
            }
        };
        return said.Task;
    }

    private DeviceChecksPageViewModel Page()
    {
        DeviceChecksPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, text =>
        {
            copied.Add(text);
            return true;
        });
        page.Toasted += (_, note) => toasts.Add(note);
        return page;
    }
}
