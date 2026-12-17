using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimDetailsViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(PimPages.Morning);
    private readonly DemoNetwork network;
    private readonly PoliciesRefused transport;
    private readonly ProfileSessions sessions;
    private readonly List<string> copied = [];
    private bool clipboardFree = true;

    public PimDetailsViewModelTests()
    {
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("plus-one", TimeSpan.FromHours(1), "plus one", "plus one"));
        network = new DemoNetwork(clock, strict: true);
        transport = new PoliciesRefused(network);
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = transport, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
    }

    public void Dispose()
    {
        sessions.Dispose();
        transport.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task A_role_chosen_shows_its_facts_and_its_settings_read_once_with_what_microsoft_will_check()
    {
        using PimPageViewModel page = await LoadedAsync();
        PimRoleRowViewModel role = page.Rows.Single(row => row.Role == "Security Administrator");

        page.ChooseCommand.Execute(role);
        PimDetailsViewModel details = page.Details!;
        await details.LoadSettingsCommand.ExecutionTask!;

        Assert.AreEqual(("Security Administrator", "Entra role", "role", false), (details.Title, details.KindText, details.Heading, details.IsRequest));
        Assert.AreEqual("Scope: Directory | Scope ID: / | Membership: Direct", string.Join(" | ", details.Facts.Take(3).Select(fact => $"{fact.Label}: {fact.Value}")));
        // The eligibility ends at 08:00 UTC, shown in the person's own zone, an hour ahead.
        Assert.AreEqual(("2027-06-01 09:00", "-", "-"), (Fact(details.Facts, "Eligible until"), Fact(details.Facts, "Active since"), Fact(details.Facts, "Active until")));
        Assert.AreEqual(("4h", "yes"), (Fact(details.Settings, "Maximum activation duration"), Fact(details.Settings, "Require approval")));
        Assert.Contains("Contoso Security Leads", Fact(details.Settings, "Approvers"));
        Assert.Contains("Security Administrator requires approval from Contoso Security Leads, bbbbbbbb-0000-0000-0000-000000000002. The request stays pending until approved.", details.Notes);
        Assert.AreEqual((false, false), (details.IsReading, details.HasProblem));

        // Chosen again, the settings are those read already: nothing more is asked.
        int asked = network.Asked.Count;
        page.CloseDetailsCommand.Execute(null);
        Assert.IsFalse(page.HasDetails);
        page.ChooseCommand.Execute(role);
        await page.Details!.LoadSettingsCommand.ExecutionTask!;
        Assert.AreEqual(asked, network.Asked.Count);
        Assert.AreEqual("4h", Fact(page.Details.Settings, "Maximum activation duration"));
    }

    [TestMethod]
    public async Task A_row_on_the_pending_tab_shows_its_request_in_local_time_and_reads_no_settings()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.ChooseTabCommand.Execute(PimTab.Pending);
        int asked = network.Asked.Count;

        page.ChooseCommand.Execute(page.Rows.Single());
        PimDetailsViewModel details = page.Details!;
        await details.LoadSettingsCommand.ExecuteAsync(null);

        Assert.AreEqual(("request", true, false), (details.Heading, details.IsRequest, details.ShowsSettings));
        Assert.AreEqual("PendingApproval", Fact(details.Facts, "Status"));
        Assert.MatchesRegex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$", Fact(details.Facts, "Requested"));
        Assert.AreEqual(asked, network.Asked.Count);
        Assert.IsEmpty(details.Settings);
        Assert.Contains("PendingApproval", details.RawText);
    }

    [TestMethod]
    public async Task The_name_and_the_record_copy_and_a_busy_clipboard_says_so()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "Global Reader"));
        PimDetailsViewModel details = page.Details!;

        details.CopyNameCommand.Execute(null);
        details.CopyJsonCommand.Execute(null);
        Assert.AreEqual("Global Reader", copied[0]);
        Assert.AreEqual(details.RawText, copied[1]);
        Assert.StartsWith("{", copied[1]);
        Assert.AreEqual("Copied.", details.CopiedText);

        clipboardFree = false;
        details.CopyNameCommand.Execute(null);
        Assert.AreEqual("Couldn't copy: the clipboard is in use. Try again.", details.CopiedText);
    }

    [TestMethod]
    public async Task Settings_that_cannot_be_read_say_why_and_are_read_again_when_asked()
    {
        using PimPageViewModel page = await LoadedAsync();
        transport.Refusing = true;

        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "Global Reader"));
        PimDetailsViewModel details = page.Details!;
        await details.LoadSettingsCommand.ExecutionTask!;

        Assert.IsTrue(details.HasProblem);
        Assert.StartsWith("Couldn't load settings: ", details.ProblemText);
        Assert.IsEmpty(details.Settings);

        transport.Refusing = false;
        await details.LoadSettingsCommand.ExecuteAsync(null);
        Assert.AreEqual((false, string.Empty), (details.HasProblem, details.ProblemText));
        Assert.IsNotEmpty(details.Settings);
    }

    [TestMethod]
    public async Task The_role_chosen_stays_chosen_through_a_refresh_and_a_tab_that_does_not_list_it_lets_it_go()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "Global Reader"));

        await page.RefreshCommand.ExecuteAsync(null);
        Assert.AreEqual("Global Reader", page.Selected?.Role);
        Assert.AreSame(page.Selected, page.Details?.Row);
        Assert.IsTrue(page.Rows.Contains(page.Selected!));

        page.ChooseTabCommand.Execute(PimTab.Pending);
        Assert.AreEqual((null, false), (page.Selected, page.HasDetails));
    }

    [TestMethod]
    public async Task An_entra_role_at_an_administrative_unit_says_its_settings_are_the_directorys()
    {
        using PimPageViewModel page = await LoadedAsync();

        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "User Administrator"));

        Assert.IsTrue(page.Details!.IsDirectoryWide);
        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "Global Reader"));
        Assert.IsFalse(page.Details!.IsDirectoryWide);
    }

    [TestMethod]
    public async Task A_role_held_outright_shows_it_has_no_end_and_was_never_eligible()
    {
        using PimPageViewModel page = await LoadedAsync();
        page.ChooseTabCommand.Execute(PimTab.Active);

        page.ChooseCommand.Execute(page.Rows.Single(row => row.Role == "Directory Readers"));
        PimDetailsViewModel details = page.Details!;

        // Graph sends no start for a role assigned outright, so there is nothing to say when it began.
        Assert.AreEqual(("Assigned", "No end date", "-"), (details.Row.StateText, Fact(details.Facts, "Active until"), Fact(details.Facts, "Active since")));
        Assert.AreEqual(("-", "-"), (Fact(details.Facts, "Eligible from"), Fact(details.Facts, "Eligible until")));
    }

    private static string Fact(IEnumerable<DetailFact> facts, string label) => facts.Single(fact => fact.Label == label).Value;

    private bool Copy(string text)
    {
        if (clipboardFree)
        {
            copied.Add(text);
        }

        return clipboardFree;
    }

    private async Task<PimPageViewModel> LoadedAsync()
    {
        PimPageViewModel page = new(sessions.For(DemoTenant.Profile), clock, Copy);
        await page.RefreshCommand.ExecuteAsync(null);
        return page;
    }

    // Refuses the reads of role policies while told to, as a sign-in without the policy permission is; the rest goes to the made-up tenant.
    private sealed class PoliciesRefused(DemoNetwork demo) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo, () => false));

        public bool Refusing { get; set; }

        public HttpMessageInvoker GetInvoker() => Refusing ? refusing.Value : invoker;

        private readonly Lazy<HttpMessageInvoker> refusing = new(() => new HttpMessageInvoker(new Handler(demo, () => true)));

        public void Dispose()
        {
            invoker.Dispose();
            if (refusing.IsValueCreated)
            {
                refusing.Value.Dispose();
            }
        }

        private sealed class Handler(DemoNetwork demo, Func<bool> refuse) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                refuse() && request.RequestUri?.AbsolutePath.Contains("roleManagementPolicyAssignments", StringComparison.OrdinalIgnoreCase) == true
                    ? Task.FromResult(Refused(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            private static HttpResponseMessage Refused(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges to complete the operation."}}""", Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
