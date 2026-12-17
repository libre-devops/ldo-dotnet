using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public PimPageViewModelTests()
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
    public async Task Nothing_is_read_until_asked_then_every_area_is_read_and_each_tab_counts_its_own()
    {
        using PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        Assert.IsEmpty(page.Rows);
        Assert.AreEqual(("Eligible ..", "Active ..", "Pending .."), (page.EligibleTabText, page.ActiveTabText, page.PendingTabText));

        await page.RefreshCommand.ExecuteAsync(null);

        // The made-up tenant has 14 roles: 8 to activate, 1 waiting for approval, and 5 held, some activated and some assigned outright.
        Assert.AreEqual(PimTab.Eligible, page.Tab);
        Assert.IsTrue(page.Rows.All(row => row.Standing.Eligible is not null));
        List<PimRoleRowViewModel> eligible = [.. page.Rows];
        page.Tab = PimTab.Active;
        Assert.HasCount(5, page.Rows);
        Assert.IsTrue(page.Rows.All(row => row.IsActive));
        int activated = page.Rows.Count(row => row.State == PimRowState.Active);
        Assert.IsTrue(activated is > 0 and < 5);
        Assert.HasCount(9 + activated, eligible);
        page.Tab = PimTab.Pending;
        Assert.AreEqual("Entra Exchange Administrator Waiting", $"{page.Rows.Single().AreaText} {page.Rows.Single().Role} {page.Rows.Single().State}");
        Assert.AreEqual(($"Eligible {9 + activated}", "Active 5", "Pending 1", false), (page.EligibleTabText, page.ActiveTabText, page.PendingTabText, page.IsPartlyCounted));
        Assert.IsFalse(page.HasWarnings);
        Assert.IsFalse(page.IsLoading);

        // Grouped Azure, Entra, Groups; roles by name then scope, and a group's by its name.
        Assert.AreEqual("Azure Entra Groups", string.Join(' ', eligible.Select(row => row.AreaText).Distinct()));
        foreach (IGrouping<PimArea, PimRoleRowViewModel> area in eligible.GroupBy(row => row.Area))
        {
            string[] names = [.. area.Select(row => area.Key == PimArea.Groups ? row.Scope : row.Role)];
            CollectionAssert.AreEqual(names.Order(StringComparer.OrdinalIgnoreCase).ToArray(), names, area.Key.ToString());
        }
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    [DataRow("exchange waiting", 1)]
    [DataRow("exchange active", 0)]
    [DataRow("PLATFORM admins", 2)]
    [DataRow("nothing like it", 0)]
    public async Task Each_word_typed_must_be_in_the_row_and_the_page_says_how_many_are_shown(string filter, int count)
    {
        using PimPageViewModel page = await LoadedAsync();
        int all = page.Rows.Count;
        Assert.AreEqual((string.Empty, false), (page.ShownText, page.ClearFiltersCommand.CanExecute(null)));

        page.FilterText = filter;

        Assert.HasCount(count, page.Rows);
        Assert.AreEqual($"{count} of {all} eligible roles shown", page.ShownText);
        page.FilterText = "   ";
        Assert.AreEqual((all, false), (page.Rows.Count, page.IsFiltered));
    }

    [TestMethod]
    public async Task The_area_chips_hide_an_area_and_turning_the_last_off_turns_the_other_two_on()
    {
        using PimPageViewModel page = await LoadedAsync();

        page.ShowAzure = false;
        Assert.IsFalse(page.Rows.Any(row => row.Area == PimArea.Azure));
        page.ShowEntra = false;
        Assert.IsTrue(page.Rows.All(row => row.Area == PimArea.Groups));
        page.ShowGroups = false;

        Assert.AreEqual((true, true, false), (page.ShowAzure, page.ShowEntra, page.ShowGroups));
        Assert.AreEqual("Azure Entra", string.Join(' ', page.Rows.Select(row => row.AreaText).Distinct()));
    }

    [TestMethod]
    public async Task Each_tab_keeps_its_own_filter_and_permanent_only_keeps_roles_with_no_end_and_clear_puts_all_back()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.FilterText = "reader";
        page.ChooseTabCommand.Execute(PimTab.Active);
        Assert.AreEqual((string.Empty, true), (page.FilterText, page.IsActiveTab));

        page.PermanentOnly = true;
        Assert.IsNotEmpty(page.Rows);
        Assert.IsTrue(page.Rows.All(row => row.Standing.Active!.Permanent));
        Assert.IsLessThan(5, page.Rows.Count);
        page.ChooseTabCommand.Execute(PimTab.Eligible);
        Assert.AreEqual(("reader", false), (page.FilterText, page.PermanentOnly));
        page.ShowGroups = false;
        page.ChooseTabCommand.Execute(PimTab.Active);
        Assert.AreEqual((true, true), (page.PermanentOnly, page.ShowGroups));

        page.ClearFiltersCommand.Execute(null);

        Assert.AreEqual((false, 5, string.Empty), (page.PermanentOnly, page.Rows.Count, page.ShownText));
        page.ChooseTabCommand.Execute(PimTab.Eligible);
        Assert.AreEqual(("reader", false), (page.FilterText, page.ShowGroups));
    }

    [TestMethod]
    public async Task A_rows_action_opens_a_request_for_it_and_a_row_without_one_opens_nothing()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.Tab = PimTab.Active;
        PimRoleRowViewModel assigned = page.Rows.First(row => row.State == PimRowState.Assigned);
        PimRoleRowViewModel active = page.Rows.First(row => row.State == PimRowState.Active);

        page.ActCommand.Execute(assigned);
        Assert.IsFalse(page.HasRequest);
        page.ActCommand.Execute(active);

        Assert.AreEqual(active, page.Request?.Row);
        Assert.IsFalse(page.Request?.IsActivation);
        page.CloseRequestCommand.Execute(null);
        Assert.IsFalse(page.HasRequest);
    }

    [TestMethod]
    public async Task What_is_ticked_is_what_is_seen_and_a_tab_starts_with_nothing_ticked()
    {
        using PimPageViewModel page = await LoadedAsync();
        Assert.AreEqual((true, false, 0), (page.CanTick, page.HasTicked, page.TickedCount));

        page.TickAllCommand.Execute(null);
        Assert.AreEqual(page.Rows.Count, page.TickedCount);
        Assert.AreEqual($"{page.Rows.Count} selected", page.SelectionText);

        // A role filtered out is unticked, and stays so when it comes back.
        page.FilterText = "reader";
        int readers = page.Rows.Count;
        Assert.AreEqual(readers, page.TickedCount);
        page.FilterText = string.Empty;
        Assert.AreEqual(readers, page.TickedCount);
        Assert.IsTrue(page.Rows.Where(row => row.IsTicked).All(row => row.Holds("reader")));

        page.Tab = PimTab.Active;
        Assert.AreEqual((0, false), (page.TickedCount, page.ActOnTickedCommand.CanExecute(null)));
        page.Rows[0].IsTicked = true;
        Assert.AreEqual(("1 selected", "Deactivate 1 role..."), (page.SelectionText, page.TickedActionText));
        page.ClearSelectionCommand.Execute(null);
        Assert.AreEqual((0, false), (page.TickedCount, page.ClearSelectionCommand.CanExecute(null)));

        // Pending's requests are not the person's to act on here.
        page.Tab = PimTab.Pending;
        Assert.AreEqual((false, false), (page.CanTick, page.TickAllCommand.CanExecute(null)));
    }

    [TestMethod]
    public async Task An_area_folded_hides_its_rows_unticks_them_and_stays_folded_on_every_tab_and_after_a_refresh()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.TickAllCommand.Execute(null);
        PimRoleRowViewModel azure = page.Rows.First(row => row.Area == PimArea.Azure);
        int azureRows = page.Rows.Count(row => row.Area == PimArea.Azure);

        page.FoldCommand.Execute(azure);

        Assert.IsTrue(page.Rows.Where(row => row.Area == PimArea.Azure).All(row => row.IsFolded && !row.IsTicked));
        Assert.IsTrue(page.Rows.Where(row => row.Area != PimArea.Azure).All(row => !row.IsFolded && row.IsTicked));
        Assert.AreEqual(page.Rows.Count - azureRows, page.TickedCount);
        page.ClearSelectionCommand.Execute(null);
        page.TickAllCommand.Execute(null);
        Assert.AreEqual(page.Rows.Count - azureRows, page.TickedCount);

        page.Tab = PimTab.Active;
        Assert.IsTrue(page.Rows.Where(row => row.Area == PimArea.Azure).All(row => row.IsFolded));
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.IsTrue(page.Rows.Where(row => row.Area == PimArea.Azure).All(row => row.IsFolded));

        page.FoldCommand.Execute(page.Rows.First(row => row.Area == PimArea.Azure));
        page.FoldCommand.Execute(null);
        Assert.IsFalse(page.Rows.Any(row => row.IsFolded));
    }

    [TestMethod]
    public async Task The_ticked_roles_are_copied_as_the_table_shows_them_with_a_header_and_a_busy_clipboard_says_so()
    {
        List<string> copied = [];
        bool free = true;
        using PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, text =>
        {
            if (free)
            {
                copied.Add(text);
            }

            return free;
        });
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        await page.RefreshCommand.ExecuteAsync(null);
        Assert.IsFalse(page.CopyTickedCommand.CanExecute(null));
        PimRoleRowViewModel first = page.Rows[0];
        PimRoleRowViewModel second = page.Rows[1];
        first.IsTicked = second.IsTicked = true;

        page.CopyTickedCommand.Execute(null);

        string[] lines = copied.Single().Split(Environment.NewLine);
        Assert.AreEqual("role\tscope\tstate\tends", lines[0]);
        Assert.AreEqual($"{first.Role}\t{first.Scope}\t{first.StateText}\t{first.EndsText}", lines[1]);
        Assert.HasCount(3, lines);
        Assert.AreEqual(("Copied 2 roles as tab-separated text.", false), (toasts.Single().Text, toasts.Single().IsFailure));

        free = false;
        page.CopyTickedCommand.Execute(null);
        Assert.AreEqual(("The clipboard was busy, so the roles were not copied. Try again.", true), (toasts[^1].Text, toasts[^1].IsFailure));
    }

    // The note that a role is about to end offers this page, where it can be activated again.
    [TestMethod]
    public async Task A_role_about_to_end_says_so_in_a_note_about_this_page()
    {
        using PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        await page.RefreshCommand.ExecuteAsync(null);

        for (int step = 0; step < 24 * 12 && toasts.Count == 0; step++)
        {
            clock.Advance(TimeSpan.FromMinutes(5));
        }

        Assert.AreEqual((page.Id, false), (toasts[0].Opens, toasts[0].IsFailure));
    }

    [TestMethod]
    public async Task A_request_in_flight_is_not_closed_or_replaced()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.ActCommand.Execute(page.Rows[1]);
        PimRequestViewModel request = page.Request!;

        request.Stage = RequestStage.Sending;
        page.CloseRequestCommand.Execute(null);
        page.ActCommand.Execute(page.Rows[2]);

        Assert.AreSame(request, page.Request);
        Assert.IsFalse(request.CanClose);
    }

    [TestMethod]
    public async Task An_area_that_cannot_be_read_says_why_and_the_others_are_shown()
    {
        using GraphRefused refused = new(network);
        using ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refused, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        using PimPageViewModel page = new(limited.For(DemoTenant.Profile), clock);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasWarnings);
        Assert.HasCount(2, page.Warnings);
        Assert.StartsWith("Entra could not be read: ", page.Warnings[0]);
        Assert.StartsWith("Groups could not be read: ", page.Warnings[1]);
        Assert.IsNotEmpty(page.Rows);
        Assert.IsTrue(page.Rows.All(row => row.AreaText == "Azure"));
        Assert.AreEqual(($"Eligible {page.Rows.Count}", "Not counting Entra and Groups, which could not be read", true), (page.EligibleTabText, page.UncountedText, page.IsPartlyCounted));
    }

    [TestMethod]
    public async Task When_no_area_can_be_read_the_tabs_count_nothing()
    {
        using GraphRefused refused = new(network, everything: true);
        using ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refused, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        using PimPageViewModel page = new(limited.For(DemoTenant.Profile), clock);

        await page.RefreshCommand.ExecuteAsync(null);

        Assert.HasCount(3, page.Warnings);
        Assert.IsEmpty(page.Rows);
        Assert.AreEqual(("Eligible -", "Active -", "Pending -"), (page.EligibleTabText, page.ActiveTabText, page.PendingTabText));
    }

    private async Task<PimPageViewModel> LoadedAsync()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        await page.RefreshCommand.ExecuteAsync(null);
        return page;
    }

    // Graph refuses as it does a sign-in without the PIM permissions; Resource Manager answers as the made-up tenant does,
    // unless everything is refused.
    private sealed class GraphRefused(DemoNetwork demo, bool everything = false) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo, everything));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork demo, bool everything) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                everything || request.RequestUri?.Host == "graph.microsoft.com"
                    ? Task.FromResult(Refused(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            private static HttpResponseMessage Refused(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"UnknownError","message":"{\"errorCode\":\"PermissionScopeNotGranted\",\"message\":\"missing scope\"}"}}""", Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
