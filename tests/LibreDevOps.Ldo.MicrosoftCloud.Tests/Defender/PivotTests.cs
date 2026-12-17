using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Defender;

[TestClass]
public sealed class PivotTests
{
    private static readonly DateTimeOffset Since = new(2026, 12, 9, 9, 30, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(PivotKind.Ip, "ip", new[] { "203.0.113.66", "2001:DB8:0:0:1:0:0:1", "::ffff:198.51.100.7", "203.0.113.66" })]
    [DataRow(PivotKind.Hash, "hash", new[] { "5B2A7F3C9D1E4B8A6C0F2E7D9B3A1C5E8F0D2B4A6C8E0F1A3B5C7D9E1F2A4B6C", "a3f1c9e7b5d24f6a8c0e2b4d6f8a1c3e5b7d9f0a", "0123456789abcdef0123456789ABCDEF" })]
    [DataRow(PivotKind.User, "user", new[] { "Morgan.Lee@contoso.example", "o'brien+guest#ext#@contoso.example" })]
    public void The_query_is_the_clis_for_the_same_indicators(PivotKind kind, string golden, string[] values)
    {
        PivotPlan plan = PivotPlan.For(kind, values, DefenderTables.All, Since);

        Assert.AreEqual(Golden(golden), plan.Query + "\n");
    }

    [TestMethod]
    [DataRow("203.0.113.7", "203.0.113.7|::ffff:203.0.113.7")]
    [DataRow("::FFFF:203.0.113.7", "203.0.113.7|::ffff:203.0.113.7")]
    [DataRow("2001:0DB8::0001", "2001:db8::1")]
    [DataRow("::1", "::1")]
    [DataRow("::", "::")]
    [DataRow("1:0:2:0:3:0:4:0", "1:0:2:0:3:0:4:0")]
    [DataRow("1:0:0:2:0:0:0:3", "1:0:0:2::3")]
    public void An_address_is_searched_as_python_writes_it(string given, string searched)
    {
        PivotIndicator read = PivotIndicators.Read(PivotKind.Ip, [given]).Single();

        Assert.AreEqual((given, "ip", searched), (read.Given, read.Family, string.Join('|', read.Searched)));
    }

    [TestMethod]
    [DataRow("10.1")]
    [DataRow("010.0.0.1")]
    [DataRow("256.0.0.1")]
    [DataRow("1.2.3.4.5")]
    [DataRow("fe80::1%eth0")]
    [DataRow("203.0.113.0/24")]
    [DataRow("gggg::1")]
    [DataRow("12345")]
    public void What_is_not_an_address_is_refused(string given)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => PivotIndicators.Read(PivotKind.Ip, [given]));

        Assert.AreEqual($"'{given}' isn't a valid IP address.", error.What.ToString());
    }

    [TestMethod]
    [DataRow("0123456789ABCDEF0123456789abcdef", "md5")]
    [DataRow("0123456789abcdef0123456789abcdef01234567", "sha1")]
    [DataRow("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", "sha256")]
    public void A_hash_is_told_apart_by_its_length(string given, string family)
    {
        PivotIndicator read = PivotIndicators.Read(PivotKind.Hash, [given]).Single();

        Assert.AreEqual((family, PivotIndicators.AsciiLower(given)), (read.Family, read.Searched.Single()));
    }

    [TestMethod]
    [DataRow(PivotKind.Hash, "0123456789abcdef")]
    [DataRow(PivotKind.Hash, "0123456789abcdef0123456789abcdeg")]
    [DataRow(PivotKind.User, "morgan.lee")]
    [DataRow(PivotKind.User, "\"morgan\"@contoso.example")]
    [DataRow(PivotKind.User, "zoë@contoso.example")]
    public void What_is_not_of_the_kind_is_refused(PivotKind kind, string given) =>
        Assert.ThrowsExactly<InputException>(() => PivotIndicators.Read(kind, [given]));

    [TestMethod]
    public void Repeats_blanks_none_and_too_many_are_handled()
    {
        IReadOnlyList<PivotIndicator> read = PivotIndicators.Read(PivotKind.User, [" Avery@contoso.example ", "", "avery@CONTOSO.example", "riley@contoso.example"]);

        Assert.AreEqual("Avery@contoso.example riley@contoso.example", string.Join(' ', read.Select(indicator => indicator.Given)));
        Assert.AreEqual("No indicators entered.", Assert.ThrowsExactly<InputException>(() => PivotIndicators.Read(PivotKind.Ip, [" "])).What.ToString());
        string[] many = [.. Enumerable.Range(0, PivotIndicators.Most + 1).Select(number => $"10.0.{number / 256}.{number % 256}")];
        Assert.AreEqual("Too many indicators: 1,001. The maximum per query is 1,000.", Assert.ThrowsExactly<InputException>(() => PivotIndicators.Read(PivotKind.Ip, many)).What.ToString());
        Assert.AreEqual("sha256 sha1 md5", string.Join(' ', PivotIndicators.Families(PivotKind.Hash)));
    }

    [TestMethod]
    public void Tables_are_chosen_by_their_columns_names_and_a_table_without_timestamp_is_dated_by_its_first_datetime()
    {
        HuntingTable[] tables =
        [
            new("Events", [new("Timestamp", "datetime"), new("RemoteIP", "string"), new("LocalIP", "string"), new("RemotePort", "long")]),
            new("Info", [new("Seen", "datetime"), new("PublicIP", "dynamic"), new("IPAddresses", "dynamic")]),
            new("Plain", [new("Name", "string")]),
            new("Undated", [new("SenderIPv4", "string")]),
        ];

        IReadOnlyList<PivotSearch> found = PivotPlan.Find(["ip"], tables);

        Assert.AreEqual(
            "Events Timestamp RemoteIP,LocalIP -|Info Seen - IPAddresses|Undated - SenderIPv4 -",
            string.Join('|', found.Select(search => $"{search.Table} {search.Time ?? "-"} {Or(search.Columns)} {Or(search.Lists)}")));
        Assert.ThrowsExactly<ArgumentException>(() => PivotPlan.Find(["ip"], [new HuntingTable("Bad Table", [new("RemoteIP", "string")])]));
    }

    [TestMethod]
    public void A_reply_gives_sightings_with_spellings_added_together_and_says_what_was_not_searched()
    {
        PivotPlan plan = new(
            PivotKind.Ip,
            PivotIndicators.Read(PivotKind.Ip, ["203.0.113.66", "198.51.100.7", "192.0.2.1"]),
            [
                new("DeviceNetworkEvents", "Timestamp", ["RemoteIP", "LocalIP"], []),
                new("DeviceNetworkInfo", "Timestamp", [], ["IPAddresses"]),
                new("EmailEvents", "Timestamp", ["SenderIPv4"], []),
                new("CloudAppEvents", "Timestamp", ["IPAddress"], []),
                new("IdentityLogonEvents", "Timestamp", ["IPAddress"], []),
            ],
            Since);
        HuntResult reply = new(
            ["Indicator", "Table", "Column", "Events", "FirstSeen", "LastSeen", "Found"],
            [
                ["", "DeviceNetworkEvents", "", "", "", "", "Timestamp,RemoteIP,LocalIP"],
                ["", "DeviceNetworkInfo", "", "", "", "", "Timestamp,IPAddresses"],
                ["", "CloudAppEvents", "", "", "", "", "Timestamp,IpAddress"],
                ["", "IdentityLogonEvents", "", "", "", "", "IPAddress"],
                ["203.0.113.66", "DeviceNetworkEvents", "RemoteIP", "3", "2026-12-16T08:51:00Z", "2026-12-16T08:52:30Z", ""],
                ["::ffff:203.0.113.66", "DeviceNetworkEvents", "RemoteIP", "2", "2026-12-15T10:00:00Z", "2026-12-16T08:00:00Z", ""],
                ["203.0.113.66", "DeviceNetworkInfo", "IPAddresses", "1", "", "", ""],
                ["198.51.100.7", "DeviceNetworkEvents", "LocalIP", "4.0", "2026-12-14T10:00:00Z", "2026-12-16T09:00:00Z", ""],
                ["someone-else", "DeviceNetworkEvents", "RemoteIP", "9", "", "", ""],
            ],
            TimeSpan.Zero);

        PivotFound found = PivotReader.Read(plan, reply);

        Assert.AreEqual(
            "203.0.113.66 DeviceNetworkEvents.RemoteIP 5 2026-12-15T10:00:00 2026-12-16T08:52:30|203.0.113.66 DeviceNetworkInfo.IPAddresses 1 - -|198.51.100.7 DeviceNetworkEvents.LocalIP 4 2026-12-14T10:00:00 2026-12-16T09:00:00",
            string.Join('|', found.Sightings.Select(sighting => $"{sighting.Indicator} {sighting.Table}.{sighting.Column} {sighting.Events} {At(sighting.FirstSeen)} {At(sighting.LastSeen)}")));
        Assert.AreEqual("192.0.2.1", string.Join(' ', found.NotSeen));
        Assert.AreEqual("EmailEvents", string.Join(' ', found.MissingTables));
        Assert.AreEqual("IdentityLogonEvents.Timestamp", string.Join(' ', found.MissingColumns), "A table without its time is not searched; IpAddress is IPAddress spelt another way.");
        Assert.AreEqual("DeviceNetworkEvents DeviceNetworkInfo", string.Join(' ', found.Searched.Select(search => search.Table)));
        Assert.AreEqual(3, found.ColumnsSearched);
    }

    [TestMethod]
    public void A_column_its_table_lacks_is_named_and_the_rest_are_searched()
    {
        PivotPlan plan = new(PivotKind.Hash, PivotIndicators.Read(PivotKind.Hash, ["0123456789abcdef0123456789abcdef"]), [new("DeviceFileEvents", "Timestamp", ["MD5", "InitiatingProcessMD5"], [])], Since);
        HuntResult reply = new(["Table", "Found"], [["DeviceFileEvents", "Timestamp,MD5"]], TimeSpan.Zero);

        PivotFound found = PivotReader.Read(plan, reply);

        Assert.AreEqual("DeviceFileEvents.InitiatingProcessMD5", found.MissingColumns.Single());
        Assert.AreEqual("MD5", found.Searched.Single().Columns.Single());
    }

    [TestMethod]
    public async Task A_run_asks_graph_from_the_window_back()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        Recorder hunts = new();
        PivotReader reader = new(hunts, clock);

        PivotFound found = await reader.FindAsync(PivotKind.User, ["morgan.lee@contoso.example"], TimeSpan.FromDays(7), CancellationToken.None);

        Assert.Contains("At >= datetime(2026-12-09T09:30:00Z)", hunts.Asked!);
        Assert.AreEqual(HuntWindow.LastMonth, hunts.Window);
        Assert.AreEqual(("morgan.lee@contoso.example", 0), (found.NotSeen.Single(), found.Searched.Count));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => reader.FindAsync(PivotKind.User, ["a@b.c"], TimeSpan.FromDays(31), CancellationToken.None));
    }

    [TestMethod]
    public void The_shipped_tables_are_read_in_order_and_a_file_of_another_shape_is_refused()
    {
        Assert.AreEqual(66, DefenderTables.All.Count);
        HuntingTable network = DefenderTables.All.Single(table => table.Name == "DeviceNetworkEvents");
        Assert.AreEqual(("Timestamp", "datetime"), (network.Columns[0].Name, network.Columns[0].Type));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => DefenderTables.Parse("""{"tables": []}"""));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => DefenderTables.Parse("""{"tables": {"T": []}}"""));
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => DefenderTables.Parse("""{"tables": {"T": {"C": 1}}}"""));
    }

    private static string Or(IReadOnlyList<string> names) => names.Count > 0 ? string.Join(',', names) : "-";

    private static string At(DateTimeOffset? moment) => moment?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) ?? "-";

    private static string Golden(string name)
    {
        using Stream stream = typeof(PivotTests).Assembly.GetManifestResourceStream($"pivot-{name}.kql")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    private sealed class Recorder : IHuntRunner
    {
        public string? Asked { get; private set; }

        public HuntWindow? Window { get; private set; }

        public Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
        {
            (Asked, Window) = (query, window);
            return Task.FromResult(new HuntResult(["Indicator", "Table", "Column", "Events", "FirstSeen", "LastSeen", "Found"], [], TimeSpan.Zero));
        }
    }
}
