using System.Net;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimReaderTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ProfileSessions sessions;
    private readonly PimReader reader;

    public PimReaderTests()
    {
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });
        reader = sessions.For(Contoso).Pim;
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task Azure_roles_are_read_at_the_root_across_two_pages_and_joined_one_row_a_role()
    {
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Azure, CancellationToken.None);

        Assert.IsNull(read.Warning);
        Assert.AreEqual(
            "Contributor at rg-contoso-app-dev: eligible | Owner at sub-contoso-platform-prod: eligible | Reader at Contoso Landing Zones: eligible, Activated | Reader at sub-contoso-platform-dev: Assigned, permanent",
            Rows(read));
        Assert.AreEqual(
            "https://management.azure.com/providers/Microsoft.Authorization/roleEligibilityScheduleInstances?api-version=2020-10-01&%24filter=asTarget%28%29",
            network.Sent[0].Url.AbsoluteUri);
        Assert.AreEqual("https://management.azure.com/providers/Microsoft.Authorization/roleAssignmentScheduleRequests?api-version=2020-10-01&%24filter=asRequestor%28%29", network.Sent[3].Url.AbsoluteUri);
        Assert.HasCount(4, network.Sent);
        Assert.AreEqual(clock.GetUtcNow(), read.ReadAt);
    }

    [TestMethod]
    public async Task An_azure_row_keeps_what_an_activation_and_a_deactivation_will_need()
    {
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Azure, CancellationToken.None);
        Standing landingZones = read.Roles.Single(role => role.Scope == "Contoso Landing Zones");

        Assert.StartsWith("/providers/Microsoft.Management/managementGroups/mg-contoso-landing-zones/providers/Microsoft.Authorization/roleEligibilitySchedules/", landingZones.Eligible?.EligibilityScheduleId ?? string.Empty);
        Assert.IsNotNull(landingZones.Active?.LinkedEligibilityScheduleId);
        Assert.AreEqual("Avery Quinn", landingZones.Eligible?.PrincipalName);
        Assert.AreEqual("ffffffff-0000-0000-0000-000000000003", landingZones.Key.RoleId);
        Assert.AreEqual("/providers/microsoft.management/managementgroups/mg-contoso-landing-zones", landingZones.Key.Place);
    }

    [TestMethod]
    public async Task Azure_requests_come_newest_first()
    {
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Azure, CancellationToken.None);

        Assert.HasCount(2, read.Requests);
        Assert.IsGreaterThan(read.Requests[1].Created!.Value, read.Requests[0].Created!.Value);
    }

    [TestMethod]
    public async Task Entra_roles_are_named_from_the_role_definitions_read_after_the_first_list()
    {
        PimFixture.Queue(network, "G2", "G1", "G1b", "G3", "G4");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        Assert.IsNull(read.Warning);
        Assert.AreEqual(
            "Exchange Administrator at /: eligible, waiting | Global Reader at /: eligible | Security Administrator at /: eligible | Security Reader at /: eligible, Activated | User Administrator at /administrativeUnits/abababab-0000-0000-0000-000000000001: eligible | Directory Readers at /: Assigned, permanent",
            Rows(read));
        Assert.AreEqual("90909090-0000-0000-0000-000000000002", read.Roles[0].Waiting?.Id);
        Assert.AreEqual("https://graph.microsoft.com/v1.0/roleManagement/directory/roleEligibilityScheduleInstances/filterByCurrentUser(on='principal')", network.Sent[0].Url.AbsoluteUri);
        Assert.AreEqual("https://graph.microsoft.com/v1.0/roleManagement/directory/roleDefinitions?%24select=id%2CdisplayName", network.Sent[1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task Entra_role_names_are_read_once_for_the_sessions_life()
    {
        PimFixture.Queue(network, "G2", "G1", "G1b", "G3", "G4", "G2", "G3", "G4");

        await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);
        AreaRead again = await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        Assert.HasCount(6, again.Roles);
        Assert.HasCount(8, network.Sent);
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task Role_names_that_cannot_be_read_fail_the_area_and_are_asked_for_again_next_time()
    {
        // The lists are asked for together: the names, with no recorded reply of their own, get the 404.
        network.Answer(HttpStatusCode.NotFound, """{"error":{"code":"Request_ResourceNotFound","message":"Gone."}}""");
        PimFixture.Queue(network, "G2", "G3", "G4");
        AreaRead failed = await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        PimFixture.Queue(network, "G2", "G1", "G1b", "G3", "G4");
        AreaRead read = await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        Assert.IsNotNull(failed.Warning);
        Assert.IsEmpty(failed.Roles);
        Assert.HasCount(6, read.Roles);
    }

    [TestMethod]
    public async Task Groups_are_named_once_each_in_the_order_met()
    {
        PimFixture.Queue(network, "G5", "G8.3", "G8.1", "G8.2", "G6", "G7");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Groups, CancellationToken.None);

        Assert.IsNull(read.Warning);
        Assert.AreEqual(
            "member at Contoso Break Glass: eligible | member at Contoso Platform Admins: eligible | owner at Contoso Platform Admins: eligible | member at Contoso Security Operations: eligible, Activated",
            Rows(read));
        Assert.AreEqual("member of Contoso Break Glass", read.Roles[0].Name);
        Assert.AreEqual(
            "eeeeeeee-0000-0000-0000-000000000003 eeeeeeee-0000-0000-0000-000000000001 eeeeeeee-0000-0000-0000-000000000002",
            string.Join(' ', network.Sent.Where(sent => sent.Url.AbsolutePath.StartsWith("/v1.0/groups/", StringComparison.Ordinal)).Select(sent => sent.Url.Segments[^1])));
        Assert.HasCount(6, network.Sent);
        Assert.AreEqual("Contoso Security Operations", read.Requests[0].Scope);
    }

    [TestMethod]
    public async Task A_group_whose_name_cannot_be_read_is_shown_by_its_id_and_not_asked_for_again()
    {
        PimFixture.Queue(network, "G5", "F3", "G8.1", "G8.2", "G6", "G7");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Groups, CancellationToken.None);

        Assert.IsNull(read.Warning);
        Assert.AreEqual("eeeeeeee-0000-0000-0000-000000000003", read.Roles[^1].Scope);
        Assert.HasCount(6, network.Sent);
    }

    [TestMethod]
    public async Task A_group_id_that_is_not_a_guid_is_never_put_in_a_path()
    {
        network.Answer(HttpStatusCode.OK, """{"value":[{"groupId":"../me","accessId":"member","principalId":"p"}]}""");
        network.Answer(HttpStatusCode.OK, """{"value":[]}""");
        network.Answer(HttpStatusCode.OK, """{"value":[]}""");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Groups, CancellationToken.None);

        Assert.AreEqual("../me", read.Roles[0].Scope);
        Assert.HasCount(3, network.Sent);
    }

    [TestMethod]
    [DataRow(PimArea.Entra, "pim.hint.scopes.entra")]
    [DataRow(PimArea.Groups, "pim.hint.scopes.groups")]
    public async Task A_graph_area_the_sign_in_lacks_the_permissions_for_says_so_and_has_no_rows(PimArea area, string hint)
    {
        PimFixture.Queue(network, "F1");

        AreaRead read = await reader.ReadAreaAsync(area, CancellationToken.None);

        Assert.IsEmpty(read.Roles);
        Assert.AreEqual(403, read.Warning?.Status);
        Assert.Contains("PermissionScopeNotGranted", read.Warning?.Text ?? string.Empty);
        Assert.AreEqual(hint, read.Warning?.HintCode);
    }

    // The Azure CLI's token never carries Graph's PIM permissions: the way past is a browser profile.
    [TestMethod]
    [DataRow(PimArea.Entra)]
    [DataRow(PimArea.Groups)]
    public async Task On_an_azure_cli_profile_a_graph_area_refused_says_its_token_lacks_the_permissions(PimArea area)
    {
        PimFixture.Queue(network, "F1");
        PimReader cli = sessions.For(Contoso with { Name = "contoso-cli", Auth = SignInMethod.AzureCli, ClientId = null }).Pim;

        AreaRead read = await cli.ReadAreaAsync(area, CancellationToken.None);

        Assert.AreEqual("pim.hint.scopes", read.Warning?.HintCode);
    }

    [TestMethod]
    public async Task An_azure_refusal_keeps_the_services_own_hint()
    {
        PimFixture.Queue(network, "F3");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Azure, CancellationToken.None);

        Assert.AreEqual(403, read.Warning?.Status);
        Assert.IsFalse((read.Warning?.HintCode ?? string.Empty).StartsWith("pim.hint.scopes", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(PimArea.Azure)]
    [DataRow(PimArea.Entra)]
    public async Task A_tenant_without_the_licence_is_told_what_it_needs(PimArea area)
    {
        PimFixture.Queue(network, "F2");

        AreaRead read = await reader.ReadAreaAsync(area, CancellationToken.None);

        Assert.AreEqual("pim.hint.licence", read.Warning?.HintCode);
        Assert.AreEqual("PIM requires a Microsoft Entra ID P2 or ID Governance licence in the tenant.", read.Warning?.Hint);
    }

    [TestMethod]
    public async Task An_areas_lists_are_asked_for_at_once_not_one_after_another()
    {
        network.Hang().Hang().Hang();
        using CancellationTokenSource stop = new();
        Task<AreaRead> reading = reader.ReadAreaAsync(PimArea.Azure, stop.Token);

        // None is answered, so only lists asked for together can all be out.
        for (int look = 0; look < 500 && network.Sent.Count < 3; look++)
        {
            await Task.Delay(10);
        }

        int sentTogether = network.Sent.Count;
        await stop.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => reading);
        Assert.AreEqual(3, sentTogether);
    }

    [TestMethod]
    public async Task A_read_given_up_on_is_not_a_warning()
    {
        // All three of the area's lists are out at once when it is given up on.
        network.Hang().Hang().Hang();
        using CancellationTokenSource stop = new();
        Task<AreaRead> reading = reader.ReadAreaAsync(PimArea.Azure, stop.Token);

        await stop.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => reading);
    }

    [TestMethod]
    public async Task Azure_records_met_twice_are_kept_once_and_a_role_is_named_by_its_id_when_not_expanded()
    {
        const string Item = """{"id":"/x/1","properties":{"roleDefinitionId":"/providers/Microsoft.Authorization/roleDefinitions/R1","scope":"/subscriptions/s"}}""";
        network.Answer(HttpStatusCode.OK, $$$"""{"value":[{{{Item}}},{{{Item}}},{"properties":{"roleDefinitionId":"/r/R2","scope":"/s"}}]}""");
        network.Answer(HttpStatusCode.OK, """{"value":[]}""");
        network.Answer(HttpStatusCode.OK, """{"value":[{"id":"","properties":{"createdOn":"2026-01-01T00:00:00Z"}},{"id":"","properties":{}}]}""");

        AreaRead read = await reader.ReadAreaAsync(PimArea.Azure, CancellationToken.None);

        Assert.AreEqual("/providers/Microsoft.Authorization/roleDefinitions/R1 at /subscriptions/s: eligible | /r/R2 at /s: eligible", Rows(read));
        Assert.HasCount(1, read.Requests);
    }

    private static string Rows(AreaRead read) => string.Join(" | ", read.Roles.Select(Row));

    private static string Row(Standing role)
    {
        List<string> what = [];
        if (role.Eligible is not null)
        {
            what.Add("eligible");
        }

        if (role.Active is not null)
        {
            what.Add(role.Active.Permanent ? $"{role.Active.AssignmentType}, permanent" : role.Active.AssignmentType);
        }

        if (role.Waiting is not null)
        {
            what.Add("waiting");
        }

        return $"{role.Role} at {role.Scope}: {string.Join(", ", what)}";
    }
}
