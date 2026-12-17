using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.Expiry;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Expiry;

[TestClass]
public sealed class ExpiryPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];

    public ExpiryPageViewModelTests()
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
    public async Task A_read_shows_what_has_ended_or_ends_within_30_days_soonest_first_and_marks_the_rail()
    {
        ExpiryPageViewModel page = Page();
        Assert.AreEqual(("Load credentials to see expiry dates for app registrations and the key vaults listed.", "kv-contoso-app, kv-contoso-soc, kv-contoso-finance"), (page.CountText, page.VaultsText));

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("16 credentials: 2 expired, 6 expiring within 30 days. 8 shown.", page.CountText);
        Assert.AreEqual(
            "Before the move 15 days ago|legacy-api-key 3 days ago|defender-api-client-secret in 5 days|Production in 9 days|sql-admin-password in 12 days|app-contoso-com in 21 days|Runbooks in 26 days|soc-automation in 28 days",
            string.Join('|', page.Rows.Select(row => $"{row.NameText} {row.LeftText}")));
        Assert.AreEqual((PageMark.Attention, "8 credentials expired or expiring within 30 days"), (page.Mark, page.MarkText));
        Assert.StartsWith("Couldn't load kv-contoso-finance: ", page.WarningText);
        Assert.Contains("Key Vault Reader", page.WarningText);
        Assert.IsTrue(page.HasWarning);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task The_window_chosen_narrows_or_widens_what_is_shown_and_all_shows_every_credential()
    {
        ExpiryPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);

        page.ChooseWindowCommand.Execute(page.Windows[0]);
        Assert.AreEqual(("16 credentials: 2 expired, 1 expiring within 7 days. 3 shown.", "3 credentials expired or expiring within 7 days"), (page.CountText, page.MarkText));

        page.ChooseWindowCommand.Execute(page.Windows[2]);
        Assert.AreEqual("16 credentials: 2 expired, 8 expiring within 90 days. 10 shown.", page.CountText);

        page.ChooseWindowCommand.Execute(page.Windows[3]);
        Assert.AreEqual("16 credentials: 2 expired, 6 expiring within 30 days. 16 shown.", page.CountText);
        Assert.AreEqual("old-ftp-password Disabled", $"{page.Rows[0].NameText} {page.Rows[0].StateText}");
        Assert.AreEqual("signing-2025 No expiry", $"{page.Rows[^1].NameText} {page.Rows[^1].StateText}");
        Assert.AreEqual("starts with Bv4", page.Rows.Single(row => row.OwnerText == "Build pipeline").NameText);

        page.ChooseWindowCommand.Execute(page.Windows[3]);
        page.ChooseWindowCommand.Execute(null);
        Assert.IsTrue(page.Windows[3].IsChosen);
    }

    [TestMethod]
    public async Task Words_typed_narrow_what_is_shown_and_a_credential_chosen_but_hidden_is_put_away()
    {
        ExpiryPageViewModel page = Page();
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows.Single(row => row.NameText == "Production"));
        Assert.IsTrue(page.HasSelected);

        page.FilterText = "soc";
        Assert.AreEqual("Before the move|defender-api-client-secret|Runbooks|soc-automation", string.Join('|', page.Rows.Select(row => row.NameText)));
        Assert.IsFalse(page.HasSelected);

        page.FilterText = string.Empty;
        page.ChooseCommand.Execute(page.Rows[0]);
        page.ChooseCommand.Execute(page.Rows[0]);
        Assert.IsNull(page.Selected);
    }

    [TestMethod]
    public async Task Enterprise_apps_are_read_too_when_asked_for_their_saml_certificates()
    {
        ExpiryPageViewModel page = Page();
        page.IncludeServicePrincipals = true;

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("18 credentials: 2 expired, 7 expiring within 30 days. 9 shown.", page.CountText);
        Assert.AreEqual("Certificate · Contoso HR (SAML) · Enterprise app", page.Rows.Single(row => row.SourceText == "Enterprise app").CaptionText);
    }

    [TestMethod]
    public async Task The_vaults_typed_are_the_ones_read_and_none_reads_the_apps_alone()
    {
        ExpiryPageViewModel page = Page();
        page.VaultsText = " kv-contoso-soc ;kv-contoso-soc\n";
        await page.ReadCommand.ExecuteAsync(null);
        Assert.AreEqual(("9 credentials: 1 expired, 4 expiring within 30 days. 5 shown.", false), (page.CountText, page.HasWarning));
        Assert.AreEqual(3, VaultReads());

        ExpiryPageViewModel apps = new(sessions.For(DemoTenant.Profile with { Vaults = [] }), clock, _ => true);
        Assert.AreEqual(string.Empty, apps.VaultsText);
        await apps.ReadCommand.ExecuteAsync(null);
        Assert.AreEqual("6 credentials: 1 expired, 2 expiring within 30 days. 3 shown.", apps.CountText);
        Assert.AreEqual(3, VaultReads());
    }

    [TestMethod]
    public async Task A_vault_name_that_is_not_one_is_said_and_nothing_is_sent_for_it()
    {
        ExpiryPageViewModel page = Page();
        page.VaultsText = "kv_wrong";

        await page.ReadCommand.ExecuteAsync(null);

        Assert.AreEqual("Couldn't load kv_wrong: kv_wrong isn't a valid Key Vault name. A vault name is 3 to 24 letters, digits and hyphens and starts with a letter, such as kv-app-prd. You can also use the vault URI.", page.WarningText);
        Assert.IsFalse(network.Asked.Any(asked => asked.Contains("kv_wrong", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Apps_that_cannot_be_read_are_said_and_the_vaults_are_still_shown()
    {
        using Refusing refusing = new(network, "/v1.0/applications");
        ExpiryPageViewModel page = Page(refusing);

        await page.ReadCommand.ExecuteAsync(null);

        string[] lines = page.WarningText.Split(Environment.NewLine);
        Assert.HasCount(2, lines);
        Assert.StartsWith("Couldn't load app credentials: ", lines[0]);
        Assert.Contains("Application.Read.All", lines[0]);
        Assert.StartsWith("Couldn't load kv-contoso-finance: ", lines[1]);
        Assert.AreEqual("10 credentials: 1 expired, 4 expiring within 30 days. 5 shown.", page.CountText);
        Assert.IsFalse(page.IsLoading);
    }

    [TestMethod]
    public async Task Copy_id_puts_the_chosen_apps_id_on_the_clipboard_and_says_when_it_could_not()
    {
        ExpiryPageViewModel page = Page();
        page.Toasted += (_, note) => toasts.Add(note);
        page.CopyIdCommand.Execute(null);
        await page.ReadCommand.ExecuteAsync(null);
        page.ChooseCommand.Execute(page.Rows.Single(row => row.NameText == "Production"));

        page.CopyIdCommand.Execute(null);
        ExpiryPageViewModel busy = new(sessions.For(DemoTenant.Profile), clock, _ => false);
        busy.Toasted += (_, note) => toasts.Add(note);
        await busy.ReadCommand.ExecuteAsync(null);
        busy.ChooseCommand.Execute(busy.Rows[0]);
        busy.CopyIdCommand.Execute(null);

        Assert.AreEqual("a1a1a1a1-0000-0000-0000-000000000001", copied.Single());
        Assert.AreEqual(("Copied.", false, true), (toasts[0].Text, toasts[0].IsFailure, toasts[1].IsFailure));
    }

    [TestMethod]
    public void The_palette_offers_to_check_credential_expiry()
    {
        ExpiryPageViewModel page = Page();

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Check credential expiry", "Expiry", page, "expiry"), (item.Name, item.Detail, item.Page, page.Kind));
        Assert.AreEqual("7 days|30 days|90 days|All", string.Join('|', page.Windows.Select(window => window.Text)));
    }

    // Each vault is listed three times: its secrets, certificates and keys.
    private int VaultReads() => network.Asked.Count(asked => asked.Contains(".vault.azure.net/", StringComparison.Ordinal));

    // Opened from a runbook's expiry check: its days, vaults and service principals, nothing typed, read again.
    [TestMethod]
    public async Task Opened_from_an_expiry_check_it_is_set_as_the_check_was_and_reads_again()
    {
        ExpiryPageViewModel page = Page();
        page.FilterText = "words from before";
        ProfileSession session = sessions.For(DemoTenant.Profile);
        ExpiryStep step = new("expiry", Words, Words, session.AppCredentials, session.KeyVaults, ["kv-contoso-soc"], clock, [], days: 14, servicePrincipals: true);

        page.Follow(step);
        await page.ReadCommand.ExecutionTask!;

        Assert.AreEqual((30, "kv-contoso-soc", true, string.Empty), (Chosen(page), page.VaultsText, page.IncludeServicePrincipals, page.FilterText));
        Assert.IsTrue(page.HasRows);
    }

    [TestMethod]
    [DataRow(7, 7)]
    [DataRow(90, 90)]
    [DataRow(120, 0)]
    public void Opened_from_a_check_it_takes_the_narrowest_window_that_holds_its_days_or_all(int days, int window)
    {
        ExpiryPageViewModel page = Page();
        ProfileSession session = sessions.For(DemoTenant.Profile);

        page.Follow(new ExpiryStep("expiry", Words, Words, session.AppCredentials, session.KeyVaults, [], clock, [], days));
        page.Follow(FakeStep.Passing("a"));

        Assert.AreEqual((window, string.Empty), (Chosen(page), page.VaultsText));
    }

    private static readonly Phrase Words = new(new TextEntry("test.words", "Expiry"), []);

    private static int Chosen(ExpiryPageViewModel page) => page.Windows.Single(choice => choice.IsChosen).Value;

    private ExpiryPageViewModel Page() => new(sessions.For(DemoTenant.Profile), clock, text =>
    {
        copied.Add(text);
        return true;
    });

    private ExpiryPageViewModel Page(Refusing refusing)
    {
        ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refusing, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        refusing.Keep(limited);
        return new(limited.For(DemoTenant.Profile), clock, _ => true);
    }

    // The demo, but one path is refused as Graph refuses a sign-in without the permission.
    private sealed class Refusing(DemoNetwork demo, string path) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo, path));
        private ProfileSessions? kept;

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Keep(ProfileSessions sessions) => kept = sessions;

        public void Dispose()
        {
            kept?.Dispose();
            invoker.Dispose();
        }

        private sealed class Handler(DemoNetwork demo, string path) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.AbsolutePath == path
                    ? Task.FromResult(Refusal(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            // The caller disposes the answer, as it does any a handler gives.
            private static HttpResponseMessage Refusal(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges to complete the operation."}}""", Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
