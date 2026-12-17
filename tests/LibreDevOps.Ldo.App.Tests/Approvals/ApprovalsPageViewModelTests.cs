using System.Net;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Approvals;

[TestClass]
public sealed class ApprovalsPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public ApprovalsPageViewModelTests()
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
    public async Task Nothing_is_read_until_asked_then_every_area_waiting_longest_first_marks_the_rail()
    {
        ApprovalsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        Assert.AreEqual(("approvals", "Approvals", "Not read yet.", PageMark.None), (page.Id, page.Name, page.CountText, page.Mark));
        Assert.IsEmpty(network.Asked);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(
            "Jordan Blake|Contributor|Azure|2h|1 h 20 min ago / Sam Okafor|Security Administrator|Entra|4h|35 min ago / Priya Natarajan|Member|Groups|8h|12 min ago",
            string.Join(" / ", page.Rows.Select(row => string.Join('|', row.Who, row.Role, row.AreaText, row.ForText, row.AskedText))));
        Assert.AreEqual("Directory", page.Rows[1].Scope);
        Assert.AreEqual(("3 requests wait on you.", PageMark.Attention, "3 waiting on you"), (page.CountText, page.Mark, page.MarkText));
        Assert.IsTrue(page.HasRows);
        Assert.IsFalse(page.HasWarnings);
        Assert.IsFalse(page.IsLoading);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_request_chosen_shows_what_it_asked_for_stays_chosen_across_a_refresh_and_a_second_click_closes_it()
    {
        ApprovalsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);

        page.ChooseCommand.Execute(page.Rows[1]);
        await page.RefreshCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasSelected);
        Assert.AreEqual("Sam Okafor", page.Selected?.Who);
        Dictionary<string, string> facts = page.Selected!.Facts.ToDictionary(fact => fact.Label, fact => fact.Value);
        Assert.AreEqual(("Rotate the device onboarding package after the agent update", "INC-20431", DemoApprovals.EntraAsker), (facts["Reason"], facts["Ticket"], facts["Their object ID"]));
        Assert.AreEqual("2026-12-16 08:55", facts["Asked"]);
        page.ChooseCommand.Execute(page.Selected);
        Assert.IsFalse(page.HasSelected);
    }

    [TestMethod]
    public async Task With_nothing_waiting_it_says_so_and_an_area_unread_says_why()
    {
        using FakeTransport fake = new();
        _ = fake.AnswerWhen(sent => sent.RequestUri!.Host == "management.azure.com", HttpStatusCode.OK, """{"value":[]}""")
            .AnswerWhen(sent => sent.RequestUri!.AbsolutePath.Contains("group", StringComparison.Ordinal), HttpStatusCode.OK, """{"value":[]}""");
        for (int answer = 0; answer < 4; answer++)
        {
            _ = fake.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        }

        // The made-up tenant's sign-in, over a network that answers as a sign-in without Graph's PIM permissions would.
        using ProfileSessions others = new(new EngineParts { Clock = clock, Transport = fake, Credentials = DemoTenant.Parts(clock, network).Credentials, UserAgent = "ldo-dotnet/test" });
        ApprovalsPageViewModel page = new(others.For(DemoTenant.Profile), clock);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(("Nothing waits on you.", PageMark.None, string.Empty), (page.CountText, page.Mark, page.MarkText));
        Assert.IsTrue(page.HasWarnings);
        Assert.StartsWith("Entra could not be read: ", page.Warnings.Single());
    }

    [TestMethod]
    public async Task A_row_holds_a_word_in_who_asked_what_where_why_or_its_ticket()
    {
        ApprovalsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual("Jordan Blake", page.Rows.Single(row => row.Holds("chg-1187")).Who);
        Assert.AreEqual("Priya Natarajan", page.Rows.Single(row => row.Holds("TRIAGE")).Who);
        Assert.IsFalse(page.Rows.Any(row => row.Holds("nothing like it")));
        Assert.AreEqual("Read the PIM requests waiting on you", page.PaletteActions.Single().Name);
    }

    [TestMethod]
    public async Task Ticking_counts_the_requests_offers_both_decisions_on_them_and_a_withdrawn_one_drops_its_tick()
    {
        ApprovalsPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual((0, false), (page.TickedCount, page.ApproveTickedCommand.CanExecute(null)));

        page.Rows[0].IsTicked = true;
        page.Rows[2].IsTicked = true;
        Assert.AreEqual(("2 selected", "Approve 2...", "Deny 2..."), (page.SelectionText, page.ApproveTickedText, page.DenyTickedText));

        network.Approvals.Withdraw(DemoApprovals.GroupAsker);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual(("1 selected", "Jordan Blake"), (page.SelectionText, page.Rows.Single(row => row.IsTicked).Who));

        page.DenyTickedCommand.Execute(null);
        Assert.AreEqual(("Deny Jordan Blake's request", false), (page.Decision!.Title, page.DenyTickedCommand.CanExecute(null)));
        page.CloseDecisionCommand.Execute(null);

        page.TickAllCommand.Execute(null);
        Assert.AreEqual(2, page.TickedCount);
        page.ClearSelectionCommand.Execute(null);
        Assert.AreEqual((0, false), (page.TickedCount, page.HasTicked));
    }
}
