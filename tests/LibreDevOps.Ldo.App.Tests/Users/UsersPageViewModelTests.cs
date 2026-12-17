using System.Net;
using System.Text;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Users;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Users;

[TestClass]
public sealed class UsersPageViewModelTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public UsersPageViewModelTests()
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
    public async Task Someone_looked_up_shows_their_account_groups_roles_and_the_last_days_sign_ins()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);
        Assert.AreEqual(("Look someone up by their user principal name, object id or display name.", false), (page.StatusText, page.LookUpCommand.CanExecute(null)));

        page.Query = " avery.quinn@contoso.example ";
        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual(("Avery Quinn, avery.quinn@contoso.example", true, false), (page.StatusText, page.HasUser, page.IsDisabled));
        Assert.AreEqual(
            "object id: bbbbbbbb-0000-0000-0000-000000000001|account: enabled|type: Member|comes from: on-premises Active Directory|mail: avery.quinn@contoso.example",
            string.Join('|', page.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual(
            "All staff, through a group, dynamic, not security|PIM: Security Reader, through a group, assigned, security|SOC analysts, directly, assigned, security|Tier 1 responders, through a group, assigned, security",
            string.Join('|', page.Groups.Select(group => $"{group.Name}, {group.Membership}, {group.Kind}")));
        Assert.AreEqual("4 groups, 1 directly", page.GroupsText);
        Assert.AreEqual(
            "Security Reader active whole tenant permanent|Exchange Administrator eligible whole tenant permanent|Global Reader eligible whole tenant permanent|Security Administrator eligible whole tenant 2027-03-31 09:30",
            string.Join('|', page.Roles.Select(role => $"{role.Name} {role.State} {role.Scope} {role.Ends}")));
        Assert.AreEqual(("1 held now, 3 eligible through PIM", string.Empty), (page.RolesText, page.RolesNote));
        Assert.AreEqual("3 sign-ins in the last 24h, 1 failed", page.SignInsText);
        Assert.AreEqual(
            new SignInRow("2026-12-16 09:12", "Microsoft Defender XDR", "success", false, "203.0.113.24 (Leeds, GB)", "LT-CON-0042 (Windows)", "success"),
            page.SignIns[0]);
        Assert.AreEqual(("50074: Strong Authentication is required.", true), (page.SignIns[2].Result, page.SignIns[2].IsFailure));
        Assert.AreEqual(PageMark.None, page.Mark);
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public async Task A_longer_window_and_failures_only_read_the_sign_ins_again_and_nothing_else()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock) { Query = "bbbbbbbb-0000-0000-0000-000000000001" };
        await page.LookUpCommand.ExecuteAsync(null);
        int asked = network.Asked.Count;

        await page.ChooseWindowCommand.ExecuteAsync(page.Windows[1]);
        Assert.AreEqual("6 sign-ins in the last 7d, 2 failed", page.SignInsText);
        await page.ToggleFailuresCommand.ExecuteAsync(null);
        await page.ChooseWindowCommand.ExecuteAsync(page.Windows[1]);

        Assert.AreEqual(("2 sign-ins in the last 7d, 2 failed", true), (page.SignInsText, page.FailuresOnly));
        Assert.AreEqual("53003: Access has been blocked by Conditional Access policies.", page.SignIns[1].Result);
        Assert.AreEqual(2, network.Asked.Count - asked);
        Assert.IsTrue(network.Asked.Skip(asked).All(request => request.Contains("/v1.0/auditLogs/signIns", StringComparison.Ordinal)));
        Assert.IsTrue(page.Windows[1].IsChosen);
    }

    [TestMethod]
    public async Task A_disabled_account_marks_the_page_and_its_failed_sign_ins_say_why()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock) { Query = "svc-backup@contoso.example" };

        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual((true, PageMark.Attention, "disabled: cannot sign in"), (page.IsDisabled, page.Mark, page.MarkText));
        Assert.AreEqual("object id: bbbbbbbb-0000-0000-0000-000000000003|account: disabled: cannot sign in|type: Member|comes from: Entra ID (cloud only)", string.Join('|', page.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual("No directory role held now, and none eligible.", page.RolesText);
        Assert.AreEqual("1 sign-in in the last 24h, 1 failed", page.SignInsText);
        Assert.StartsWith("50057: User account is disabled.", page.SignIns[0].Result);
        Assert.AreEqual(("198.51.100.90 (London, GB)", "SRV-BACKUP-01 (Windows)"), (page.SignIns[0].Address, page.SignIns[0].Device));
    }

    [TestMethod]
    public async Task A_name_two_people_share_is_refused_and_someone_not_there_is_not_found()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock) { Query = "Sam Taylor" };

        await page.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual(("2 Entra users are called Sam Taylor. Give the one meant by their user principal name or object id.", false), (page.WarningText, page.HasUser));

        page.Query = "nobody@contoso.example";
        await page.LookUpCommand.ExecuteAsync(null);
        Assert.AreEqual("No Entra user is nobody@contoso.example.", page.WarningText);
    }

    [TestMethod]
    public async Task A_guest_is_found_by_their_name_in_the_tenant_and_a_person_with_no_sign_ins_says_so()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock) { Query = "kim_fabrikam.example#EXT#@contoso.example" };

        await page.LookUpCommand.ExecuteAsync(null);

        Assert.AreEqual("Kim Lee, kim_fabrikam.example#EXT#@contoso.example", page.StatusText);
        Assert.AreEqual("Guest", page.Facts[2].Value);
        Assert.AreEqual(("0 groups, 0 directly", "0 sign-ins in the last 24h, 0 failed"), (page.GroupsText, page.SignInsText));
        Assert.HasCount(0, page.Groups);
    }

    [TestMethod]
    public async Task Eligibility_and_sign_ins_that_cannot_be_read_say_why_and_the_rest_shows()
    {
        using PartlyRefused refused = new(network);
        using ProfileSessions limited = new(new EngineParts { Clock = clock, Transport = refused, Credentials = new DemoCredentials(clock, network.Me), UserAgent = "ldo-dotnet/test" });
        UsersPageViewModel page = new(limited.For(DemoTenant.Profile), clock) { Query = "avery.quinn@contoso.example" };

        await page.LookUpCommand.ExecuteAsync(null);

        Assert.HasCount(4, page.Groups);
        Assert.AreEqual("Security Reader", page.Roles.Single().Name);
        Assert.AreEqual("1 held now, 0 eligible through PIM", page.RolesText);
        Assert.StartsWith("The roles PIM makes them eligible for could not be read: ", page.RolesNote);
        Assert.Contains("Entra ID P2", page.RolesNote);
        Assert.Contains("Sign-in logs can be read through Graph only in a tenant with Entra ID P1 or P2.", page.SignInsText);
        Assert.IsEmpty(page.SignIns);
        Assert.IsFalse(page.HasWarning);
    }

    [TestMethod]
    public void The_palette_offers_to_look_someone_up()
    {
        UsersPageViewModel page = new(sessions.For(DemoTenant.Profile), clock);

        PaletteItem item = page.PaletteActions.Single();

        Assert.AreEqual(("Look up a user in Entra ID", "Users", page), (item.Name, item.Detail, item.Page));
    }

    // The demo, but PIM eligibility is refused for want of P2, and sign-ins for want of P1.
    private sealed class PartlyRefused(DemoNetwork demo) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork demo) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.AbsolutePath switch
                {
                    "/v1.0/roleManagement/directory/roleEligibilitySchedules" => Task.FromResult(Refused(request, "AadPremiumLicenseRequired")),
                    "/v1.0/auditLogs/signIns" => Task.FromResult(Refused(request, "Authentication_RequestFromNonPremiumTenantOrB2CTenant")),
                    _ => demo.GetInvoker().SendAsync(request, cancellationToken),
                };
#pragma warning restore CA2000

            private static HttpResponseMessage Refused(HttpRequestMessage request, string code) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"CODE","message":"No licence."}}""".Replace("CODE", code, StringComparison.Ordinal), Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
