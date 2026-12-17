using LibreDevOps.Ldo.App.Pivot;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pivot;

[TestClass]
public sealed class PivotPageViewModelTests : IDisposable
{
    private const string Payload = "5B2A7F3C9D1E4B8A6C0F2E7D9B3A1C5E8F0D2B4A6C8E0F1A3B5C7D9E1F2A4B6C";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<string> hunts = [];
    private readonly List<ToastEventArgs> toasts = [];

    public PivotPageViewModelTests()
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
    public async Task Addresses_are_found_with_their_spellings_added_together_and_what_was_not_searched_is_said()
    {
        PivotPageViewModel page = Page();
        Assert.IsFalse(page.FindCommand.CanExecute(null), "There is nothing to look for yet.");
        page.IndicatorsText = "203.0.113.66\r\n198.51.100.23, 192.0.2.44 192.0.2.250";

        await page.FindCommand.ExecuteAsync(null);

        Assert.AreEqual("3 of 4 indicators found in the last 7 days. Searched 45 columns in 27 tables.", page.CountText);
        Assert.AreEqual(
            "203.0.113.66 DeviceNetworkEvents.RemoteIP 5 events 37 min ago|203.0.113.66 AlertEvidence.RemoteIP 1 event 38 min ago|198.51.100.23 DeviceNetworkEvents.RemoteIP 1 event 41 min ago|192.0.2.44 IdentityLogonEvents.IPAddress 4 events 1 d ago|192.0.2.44 DeviceLogonEvents.RemoteIP 1 event 3 d ago",
            string.Join('|', page.Rows.Select(row => $"{row.Indicator} {row.Table}.{row.Column} {row.EventsText} {row.LastText}")));
        Assert.AreEqual("Not found: 192.0.2.250. Skipped tables not in this tenant: CloudAppEvents.", page.NoteText);
        Assert.AreEqual("POST graph.microsoft.com/v1.0/security/runHuntingQuery", network.Asked.Single());
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_sighting_chosen_gives_the_rest_of_it_and_a_hunt_to_copy_or_open()
    {
        PivotPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        page.IndicatorsText = "203.0.113.66";
        Assert.IsFalse(page.OpenHuntCommand.CanExecute(null));
        await page.FindCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[0]);

        Assert.AreEqual(
            "Indicator 203.0.113.66|Type IP address|Table DeviceNetworkEvents|Column RemoteIP|Events 5|First seen 2026-12-14 09:30|Last seen 2026-12-16 08:53",
            string.Join('|', page.Selected!.Facts.Select(fact => $"{fact.Label} {fact.Value}")));
        string hunt = "DeviceNetworkEvents\n| where Timestamp >= ago(7d)\n| where RemoteIP in~ (\"203.0.113.66\", \"::ffff:203.0.113.66\")\n| order by Timestamp desc\n| take 100";
        Assert.AreEqual(hunt, page.Selected.Query);
        page.CopyQueryCommand.Execute(null);
        page.OpenHuntCommand.Execute(null);
        Assert.AreEqual((hunt, hunt, "Query copied."), (copied.Single(), hunts.Single(), toasts.Single().Text));
        Assert.IsTrue(page.CanOpenHunt);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public async Task A_hash_and_a_user_are_found_where_they_were_seen()
    {
        PivotPageViewModel page = Page();
        page.ChooseKindCommand.Execute(page.Kinds[1]);
        page.IndicatorsText = Payload;
        await page.FindCommand.ExecuteAsync(null);

        Assert.AreEqual("1 of 1 indicator found in the last 7 days. Searched 15 columns in 11 tables.", page.CountText);
        Assert.AreEqual("DeviceEvents AlertEvidence DeviceProcessEvents DeviceFileEvents", string.Join(' ', page.Rows.Select(row => row.Table)));
        Assert.AreEqual("SHA-256", page.Rows[0].Facts[1].Value);
        Assert.IsFalse(page.HasNote);

        page.ChooseKindCommand.Execute(page.Kinds[2]);
        page.ChooseKindCommand.Execute(null);
        page.IndicatorsText = "Morgan.Lee@contoso.example";
        await page.FindCommand.ExecuteAsync(null);

        Assert.AreEqual("DeviceProcessEvents AlertEvidence UrlClickEvents EntraIdSignInEvents IdentityLogonEvents", string.Join(' ', page.Rows.Select(row => row.Table)));
        Assert.AreEqual(("User", "42 events"), (page.Rows[0].Facts[1].Value, page.Rows[0].EventsText));
    }

    [TestMethod]
    public async Task A_shorter_window_leaves_out_what_is_older()
    {
        PivotPageViewModel page = Page();
        page.ChooseWindowCommand.Execute(page.Windows[0]);
        page.ChooseWindowCommand.Execute(null);
        page.IndicatorsText = "192.0.2.44";

        await page.FindCommand.ExecuteAsync(null);

        Assert.AreEqual("0 of 1 indicator found in the last 24 hours. Searched 45 columns in 27 tables.", page.CountText);
        Assert.StartsWith("Not found: 192.0.2.44.", page.NoteText);
        Assert.IsFalse(page.HasRows);
    }

    [TestMethod]
    public async Task Many_not_seen_are_counted_after_the_first_ten()
    {
        PivotPageViewModel page = Page();
        page.IndicatorsText = string.Join('\n', Enumerable.Range(1, 13).Select(number => $"192.0.2.{number + 100}"));

        await page.FindCommand.ExecuteAsync(null);

        Assert.StartsWith("Not found: 192.0.2.101, 192.0.2.102, 192.0.2.103, 192.0.2.104, 192.0.2.105, 192.0.2.106, 192.0.2.107, 192.0.2.108, 192.0.2.109, 192.0.2.110 and 3 more.", page.NoteText);
    }

    [TestMethod]
    public async Task What_is_not_of_the_kind_is_said_without_asking()
    {
        PivotPageViewModel page = Page();
        page.IndicatorsText = "203.0.113.66, nope";

        await page.FindCommand.ExecuteAsync(null);

        Assert.AreEqual("'nope' isn't a valid IP address. Enter a single address, such as 203.0.113.7 or 2001:db8::1. Ranges aren't supported.", page.WarningText);
        Assert.AreEqual((false, false), (page.HasRows, page.IsLoading));
        Assert.IsEmpty(network.Asked);
    }

    [TestMethod]
    public async Task A_query_that_will_not_copy_says_so_and_without_a_hunting_page_there_is_no_open()
    {
        PivotPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, _ => false);
        page.Toasted += (_, note) => toasts.Add(note);
        page.IndicatorsText = "203.0.113.66";
        await page.FindCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows[0]);

        page.CopyQueryCommand.Execute(null);

        Assert.IsTrue(toasts.Single().IsFailure);
        Assert.IsFalse(page.CanOpenHunt);
        Assert.IsFalse(page.OpenHuntCommand.CanExecute(null));
    }

    [TestMethod]
    public void A_hunt_reads_a_list_column_by_word_and_a_table_without_time_whole()
    {
        PivotIndicator address = PivotIndicators.Read(PivotKind.Ip, ["203.0.113.66"]).Single();
        PivotSighting listed = new("203.0.113.66", "ip", "DeviceNetworkInfo", "IPAddresses", 1, null, null);
        PivotSighting undated = new("203.0.113.66", "ip", "Undated", "SenderIPv4", 1, null, null);

        PivotRowViewModel byWord = new(listed, address, new PivotSearch("DeviceNetworkInfo", "Timestamp", [], ["IPAddresses"]), "30d", clock.GetUtcNow(), TimeZoneInfo.Utc);
        PivotRowViewModel whole = new(undated, address, new PivotSearch("Undated", null, ["SenderIPv4"], []), "30d", clock.GetUtcNow(), TimeZoneInfo.Utc);

        Assert.AreEqual("DeviceNetworkInfo\n| where Timestamp >= ago(30d)\n| where tostring(IPAddresses) has \"203.0.113.66\"\n| order by Timestamp desc\n| take 100", byWord.Query);
        Assert.AreEqual("Undated\n| where SenderIPv4 in~ (\"203.0.113.66\", \"::ffff:203.0.113.66\")\n| take 100", whole.Query);
        Assert.AreEqual(("-", "-"), (byWord.LastText, byWord.Facts[5].Value));
    }

    [TestMethod]
    public void The_palette_opens_the_page()
    {
        PivotPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Search for an IP address, file hash or user", "Pivot", page, null), (item.Name, item.Detail, item.Page, item.Action));
    }

    private PivotPageViewModel Page() => new(
        sessions.For(DemoTenant.Profile),
        clock,
        text =>
        {
            copied.Add(text);
            return true;
        },
        hunts.Add);
}
