using System.Net;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimApprovalsTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    [DataRow(PimArea.Azure, "Jordan Blake|Contributor|sub-contoso-platform-dev|PT2H|CHG-1187")]
    [DataRow(PimArea.Entra, "Sam Okafor|Security Administrator|/|PT4H|INC-20431")]
    [DataRow(PimArea.Groups, "Priya Natarajan|member|Contoso Security Operations|PT8H|")]
    public async Task Each_area_reads_the_requests_waiting_on_the_person_with_who_asked(PimArea area, string expected)
    {
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));

        ApprovalsRead read = await sessions.For(DemoTenant.Profile).Pim.ReadApprovalsAsync(area, CancellationToken.None);

        PimRequest request = read.Requests.Single();
        Assert.IsNull(read.Warning);
        Assert.AreEqual(expected, string.Join('|', request.PrincipalName, request.Role, request.Scope, request.Duration, request.Ticket));
        Assert.IsTrue(request.Waiting);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    [TestMethod]
    public async Task A_person_whose_name_cannot_be_read_is_shown_by_id_and_asked_for_once()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport network = new();
        const string Listed = """
            {"value":[
              {"id":"r1","status":"PendingApproval","action":"selfActivate","accessId":"member","principalId":"bbbbbbbb-0000-0000-0000-000000000099","groupId":"not-a-guid","createdDateTime":"2026-12-16T09:00:00Z"},
              {"id":"r2","status":"PendingApproval","action":"selfActivate","accessId":"owner","principalId":"bbbbbbbb-0000-0000-0000-000000000099","groupId":"not-a-guid","createdDateTime":"2026-12-16T09:10:00Z"},
              {"id":"r3","status":"Provisioned","action":"selfActivate","accessId":"member","principalId":"bbbbbbbb-0000-0000-0000-000000000099","groupId":"not-a-guid"}]}
            """;
        _ = network.Answer(HttpStatusCode.OK, Listed).Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        ApprovalsRead read = await sessions.For(contoso).Pim.ReadApprovalsAsync(PimArea.Groups, CancellationToken.None);

        Assert.AreEqual("r2 r1", string.Join(' ', read.Requests.Select(request => request.Id)));
        Assert.IsTrue(read.Requests.All(request => request.PrincipalName.Length == 0));
        Assert.AreEqual(2, network.Sent.Count);
        Assert.Contains("filterByCurrentUser(on='approver')", Uri.UnescapeDataString(network.Sent[0].Url.AbsolutePath));
    }

    [TestMethod]
    public async Task An_area_that_cannot_be_read_gives_a_warning_with_pims_hint()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport network = new();
        for (int answer = 0; answer < 4; answer++)
        {
            _ = network.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        }

        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        ApprovalsRead read = await sessions.For(contoso).Pim.ReadApprovalsAsync(PimArea.Entra, CancellationToken.None);

        Assert.IsEmpty(read.Requests);
        Assert.AreEqual(403, read.Warning?.Status);
        Assert.AreEqual("pim.hint.scopes.entra", read.Warning?.HintCode);
    }
}
