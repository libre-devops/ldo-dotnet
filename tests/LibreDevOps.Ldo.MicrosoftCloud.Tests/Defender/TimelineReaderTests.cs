using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class TimelineReaderTests
{
    private static readonly DateTimeOffset Since = new(2026, 12, 15, 9, 30, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    public void The_query_is_the_clis_for_an_fqdn_with_names_in_capitals()
    {
        string query = TimelineReader.Query("LT-CON-0142.contoso.example", Since, [TimelineKind.Alert, TimelineKind.Process]);

        Assert.AreEqual(
            """
            let device = dynamic(["LT-CON-0142.CONTOSO.EXAMPLE", "LT-CON-0142"]);
            let process_events = DeviceProcessEvents
                | where Timestamp >= datetime(2026-12-15T09:30:00Z)
                | where DeviceName in~ (device)
                | project Timestamp, Type = "process", ActionType, Detail = coalesce(ProcessCommandLine, FolderPath, FileName),
                    Account = coalesce(AccountName, InitiatingProcessAccountName), Process = InitiatingProcessFileName,
                    DeviceName, DeviceId, Id = tostring(ReportId);
            let alert_events = AlertEvidence
                | where Timestamp >= datetime(2026-12-15T09:30:00Z)
                | where DeviceName in~ (device)
                | summarize Timestamp = min(Timestamp) by AlertId, DeviceName, DeviceId
                | join kind=leftouter (AlertInfo | summarize arg_max(Timestamp, Title, Severity) by AlertId) on AlertId
                | project Timestamp, Type = "alert", ActionType = Severity, Detail = Title, Account = "", Process = "", DeviceName, DeviceId, Id = AlertId;
            union process_events, alert_events
            | top 1000 by Timestamp desc
            """.ReplaceLineEndings("\n"),
            query);
    }

    [TestMethod]
    public void A_host_name_also_finds_the_device_by_its_first_label()
    {
        string query = TimelineReader.Query(" lt-con-0142. ", Since, [TimelineKind.Network], 50);

        Assert.AreEqual(
            """
            let device = dynamic(["LT-CON-0142"]);
            let network_events = DeviceNetworkEvents
                | where Timestamp >= datetime(2026-12-15T09:30:00Z)
                | where DeviceName in~ (device) or DeviceName startswith "LT-CON-0142."
                | project Timestamp, Type = "network", ActionType, Detail = iff(isempty(RemoteIP), strcat("listening on ", LocalIP, ":", LocalPort), strcat(RemoteIP, ":", RemotePort, iff(isempty(RemoteUrl), "", strcat(" ", RemoteUrl)))),
                    Account = InitiatingProcessAccountName, Process = InitiatingProcessFileName,
                    DeviceName, DeviceId, Id = tostring(ReportId);
            union network_events
            | top 50 by Timestamp desc
            """.ReplaceLineEndings("\n"),
            query);
    }

    [TestMethod]
    public void Every_kind_has_its_part_in_the_clis_order_and_a_name_finds_its_kind()
    {
        string query = TimelineReader.Query("web01", Since, [.. TimelineKind.All.Reverse()]);

        Assert.Contains("union process_events, network_events, file_events, registry_events, logon_events, image_load_events, other_events, alert_events", query);
        Assert.AreEqual(8, query.Split('\n').Count(line => line.StartsWith("let ", StringComparison.Ordinal) && line.Contains("_events = ", StringComparison.Ordinal)));
        Assert.AreSame(TimelineKind.ImageLoad, TimelineKind.Named("IMAGE-LOAD"));
        Assert.IsNull(TimelineKind.Named("printer"));
    }

    [TestMethod]
    [DataRow("web01\" or 1==1")]
    [DataRow("web 01")]
    [DataRow("")]
    public void A_name_that_is_not_a_device_name_never_reaches_the_query(string name) =>
        Assert.ThrowsExactly<InputException>(() => TimelineReader.Query(name, Since, TimelineKind.All));

    [TestMethod]
    public void No_kind_and_a_limit_out_of_range_are_refused()
    {
        InputException none = Assert.ThrowsExactly<InputException>(() => TimelineReader.Query("web01", Since, []));

        Assert.AreEqual("No kind of event was chosen.", none.What.ToString());
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TimelineReader.Query("web01", Since, TimelineKind.All, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TimelineReader.Query("web01", Since, TimelineKind.All, TimelineReader.MostEvents + 1));
    }

    [TestMethod]
    public async Task A_read_runs_the_query_from_the_window_back_and_sorts_the_newest_first()
    {
        Recorder hunts = new(new HuntResult(
            ["Timestamp", "Type", "ActionType", "Detail", "Account", "Process", "DeviceName", "DeviceId", "Id"],
            [
                ["2026-12-16T08:00:00Z", "process", "ProcessCreated", "cmd.exe", "avery", "explorer.exe", "web01", "a1", "11"],
                ["", "file", "FileCreated", "C:\\x", "", "", "web01", "a1", "12"],
                ["2026-12-16T09:00:00.1234567Z", "alert", "High", "Bad thing", "", "", "web01", "b2", "da1"],
            ],
            TimeSpan.Zero));
        TimelineReader reader = new(hunts, clock);

        DeviceTimeline read = await reader.ReadAsync("web01", TimeSpan.FromHours(24), [TimelineKind.Process], CancellationToken.None);

        Assert.Contains("datetime(2026-12-15T09:30:00Z)", hunts.Asked!);
        Assert.AreEqual(HuntWindow.LastMonth, hunts.Window);
        Assert.AreEqual("da1 11 12", string.Join(' ', read.Events.Select(found => found.Id)));
        TimelineEvent first = read.Events[0];
        Assert.AreEqual(("alert", "High", "Bad thing", "web01", "b2"), (first.Kind, first.Action, first.Detail, first.DeviceName, first.DeviceId));
        Assert.IsNull(read.Events[2].Time);
        Assert.AreEqual("web01 (b2)|web01 (a1)", string.Join('|', read.Devices));
        Assert.IsFalse(read.Truncated);
        Assert.IsTrue(TimelineReader.Read("web01", hunts.Answer, 3).Truncated);
    }

    [TestMethod]
    public async Task A_window_of_nothing_or_past_what_hunting_keeps_is_refused()
    {
        TimelineReader reader = new(new Recorder(new HuntResult([], [], TimeSpan.Zero)), clock);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.ReadAsync("web01", TimeSpan.Zero, TimelineKind.All, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.ReadAsync("web01", TimeSpan.FromDays(31), TimelineKind.All, CancellationToken.None));
    }

    [TestMethod]
    public void A_row_missing_columns_reads_as_empty()
    {
        DeviceTimeline read = TimelineReader.Read("web01", new HuntResult(["Type"], [["process"]], TimeSpan.Zero));

        TimelineEvent only = read.Events.Single();
        Assert.AreEqual(("process", string.Empty, string.Empty), (only.Kind, only.Detail, only.Id));
    }

    private sealed class Recorder(HuntResult answer) : IHuntRunner
    {
        public HuntResult Answer { get; } = answer;

        public string? Asked { get; private set; }

        public HuntWindow? Window { get; private set; }

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
        {
            (Asked, Window) = (query, window);
            return Task.FromResult(Answer);
        }
    }
}
