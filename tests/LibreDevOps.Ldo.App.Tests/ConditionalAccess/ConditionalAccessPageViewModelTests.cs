using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.ConditionalAccess;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.ConditionalAccess;

[TestClass]
public sealed class ConditionalAccessPageViewModelTests : IDisposable
{
    // Admins, compliant device, expenses, admin portals, register security info: one of each shape.
    private static readonly int[] Sampled = [7, 6, 3, 0, 5];
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public ConditionalAccessPageViewModelTests()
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
    public async Task A_read_shows_every_policy_by_name_and_marks_the_rail_for_those_changed_this_week()
    {
        ConditionalAccessPageViewModel page = Page();
        Assert.AreEqual(("Load policies to see the tenant's Conditional Access policies.", false), (page.CountText, page.HasRows));

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("9 policies: 6 on, 2 report-only, 1 off. 9 shown.", page.CountText);
        Assert.AreEqual(
            "Admin portals: sign in every 4 hours|Block legacy authentication|Block sign-ins from outside the UK|Expenses on phones: approved apps only|Guests accept the terms of use|Register security info only from trusted places|Require a compliant or hybrid joined device|Require phishing-resistant MFA for admins|Risky sign-ins need MFA every time",
            string.Join('|', page.Rows.Select(row => row.Name)));
        Assert.AreEqual((PageMark.Attention, "2 policies modified in the last 7 days"), (page.Mark, page.MarkText));
        Assert.AreEqual("Require phishing-resistant MFA for admins Block sign-ins from outside the UK", string.Join(' ', page.Rows.Where(row => row.IsRecent).Select(row => row.Name).Reverse()));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task Each_policy_reads_in_short_as_the_list_shows_it()
    {
        ConditionalAccessPageViewModel page = Page();

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual(
            "4 roles, 1 excluded / All resources / Authentication strength: Phishing-resistant MFA / -|" +
            "1 group, 1 excluded / Office 365 / Compliant device or hybrid joined device / -|" +
            "1 group / 2 apps / Approved client app or app protection policy / Defender for Cloud Apps: monitorOnly|" +
            "2 roles, 1 excluded / Microsoft admin portals / MFA / Sign-in frequency: 4 hours, persistent browser session: never|" +
            "All users, 1 excluded / Register security information / Block access / -",
            string.Join('|', Sampled.Select(at => page.Rows[at]).Select(row => $"{row.UsersText} / {row.AppsText} / {row.GrantText} / {row.SessionText}")));
    }

    [TestMethod]
    public async Task States_and_words_typed_narrow_what_is_shown_and_a_policy_chosen_but_hidden_is_put_away()
    {
        ConditionalAccessPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        await page.ChooseCommand.ExecuteAsync(page.Rows[1]);

        page.ChooseStateCommand.Execute(page.States[2]);
        Assert.AreEqual("Expenses on phones: approved apps only|Require a compliant or hybrid joined device", string.Join('|', page.Rows.Select(row => row.Name)));
        Assert.AreEqual(("9 policies: 6 on, 2 report-only, 1 off. 2 shown.", false), (page.CountText, page.HasSelected));

        page.ChooseStateCommand.Execute(page.States[0]);
        page.FilterText = "mfa";
        Assert.AreEqual("Admin portals: sign in every 4 hours|Require phishing-resistant MFA for admins|Risky sign-ins need MFA every time", string.Join('|', page.Rows.Select(row => row.Name)));
        page.ChooseStateCommand.Execute(page.States[0]);
        Assert.IsTrue(page.States[0].IsChosen);
        page.ChooseStateCommand.Execute(null);
    }

    [TestMethod]
    public async Task A_policy_chosen_shows_all_of_it_with_names_for_its_ids_and_chosen_again_closes()
    {
        ConditionalAccessPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        ConditionalAccessRowViewModel abroad = page.Rows.Single(row => row.Name == "Block sign-ins from outside the UK");

        await page.ChooseCommand.ExecuteAsync(abroad);

        Assert.AreEqual((true, string.Empty), (page.HasSelected, page.NamesText));
        Assert.AreEqual(
            "state: On|users: All users|users excluded: Emergency access|groups excluded: Service accounts|apps: All resources|client apps: any|locations: Any network or location|locations excluded: United Kingdom, Head office|grant: Block access",
            string.Join('|', abroad.Facts.Take(9).Select(fact => $"{fact.Label}: {fact.Value}")));

        ConditionalAccessRowViewModel admins = page.Rows.Single(row => row.Name == "Require phishing-resistant MFA for admins");
        await page.ChooseCommand.ExecuteAsync(admins);
        Assert.AreEqual("Global Administrator, Security Administrator, Exchange Administrator, Conditional Access Administrator", admins.Facts.Single(fact => fact.Label == "roles").Value);

        ConditionalAccessRowViewModel expenses = page.Rows.Single(row => row.Name.StartsWith("Expenses", StringComparison.Ordinal));
        await page.ChooseCommand.ExecuteAsync(expenses);
        Assert.AreEqual(("Finance", "Contoso Expenses, Office 365 Exchange Online"), (expenses.Facts.Single(fact => fact.Label == "groups").Value, expenses.Facts.Single(fact => fact.Label == "apps").Value));

        await page.ChooseCommand.ExecuteAsync(expenses);
        Assert.AreEqual((false, string.Empty), (page.HasSelected, page.NamesText));
    }

    [TestMethod]
    public async Task Names_that_cannot_be_read_are_said_and_the_ids_stay()
    {
        using Refusing refusing = new(network, "/v1.0/directoryObjects/getByIds", "Authorization_RequestDenied");
        ConditionalAccessPageViewModel page = Page(refusing);
        await page.ReadCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        ConditionalAccessRowViewModel legacy = page.Rows.Single(row => row.Name == "Block legacy authentication");

        await page.ChooseCommand.ExecuteAsync(legacy);

        Assert.StartsWith("Couldn't resolve names for users and groups, so IDs are shown.", page.NamesText);
        Assert.AreEqual("bbbbbbbb-0000-0000-0000-000000000007", legacy.Facts.Single(fact => fact.Label == "users excluded").Value);
    }

    [TestMethod]
    public async Task Policies_that_cannot_be_read_say_what_reading_them_needs()
    {
        using Refusing refusing = new(network, "/v1.0/identity/conditionalAccess/policies", "Authorization_RequestDenied");
        ConditionalAccessPageViewModel page = Page(refusing);

        await page.ReadCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasWarning);
        Assert.Contains(CloudTexts.ConditionalAccessHintScopeApp.Template, page.WarningText);
        Assert.AreEqual((false, PageMark.None), (page.HasRows, page.Mark));
    }

    [TestMethod]
    public async Task The_chosen_policys_id_is_copied_and_a_clipboard_in_use_says_so()
    {
        ConditionalAccessPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        page.CopyIdCommand.Execute(null);
        await page.ReadCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        await page.ChooseCommand.ExecuteAsync(page.Rows[0]);

        page.CopyIdCommand.Execute(null);
        ConditionalAccessPageViewModel busy = new(sessions.For(DemoTenant.Profile), clock, _ => false);
        busy.Toasted += (_, note) => toasts.Add(note);
        await busy.ReadCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromSeconds(2));
        await busy.ChooseCommand.ExecuteAsync(busy.Rows[0]);
        busy.CopyIdCommand.Execute(null);

        Assert.AreEqual("10000000-0000-0000-0000-000000000006", copied.Single());
        Assert.AreEqual(("Policy ID copied.", false, true), (toasts[0].Text, toasts[0].IsFailure, toasts[1].IsFailure));
    }

    [TestMethod]
    public void The_palette_offers_to_read_the_policies()
    {
        ConditionalAccessPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Load Conditional Access policies", "Conditional Access", page), (item.Name, item.Detail, item.Page));
    }

    private ConditionalAccessPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, text =>
    {
        copied.Add(text);
        return true;
    });

    private ConditionalAccessPageViewModel Page(Refusing refusing)
    {
        ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refusing, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        refusing.Keep(limited);
        return new(limited.For(DemoTenant.Profile), clock, _ => true);
    }

    // The demo, but one path is refused.
    private sealed class Refusing(DemoNetwork demo, string path, string code) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo, path, code));
        private ProfileSessions? kept;

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Keep(ProfileSessions sessions) => kept = sessions;

        public void Dispose()
        {
            kept?.Dispose();
            invoker.Dispose();
        }

        private sealed class Handler(DemoNetwork demo, string path, string code) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.AbsolutePath == path
                    ? Task.FromResult(Refusal(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            // The caller disposes the answer, as it does any a handler gives.
            private HttpResponseMessage Refusal(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"CODE","message":"Insufficient privileges."}}""".Replace("CODE", code, StringComparison.Ordinal), Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
