using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class EntraUserReaderTests : IDisposable
{
    private const string UserId = "5c2e0f1a-2222-4b6c-9d7e-000000000010";
    private const string Kim = $$"""{"id": "{{UserId}}", "displayName": "Kim Lee", "userPrincipalName": "kim_fabrikam.example#EXT#@contoso.example", "mail": "kim@fabrikam.example", "accountEnabled": false, "userType": "Guest", "onPremisesSyncEnabled": null}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly EntraUserReader reader;
    private readonly EntraUser kim = new(UserId, "Kim Lee", "kim@contoso.example", string.Empty, true, "Member", null);

    public EntraUserReaderTests() =>
        reader = new EntraUserReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_guest_by_user_principal_name_is_read_with_the_name_escaped_but_its_at_sign_kept()
    {
        network.Answer(HttpStatusCode.OK, Kim);

        EntraUser user = await reader.FindAsync(" kim_fabrikam.example#EXT#@contoso.example ", CancellationToken.None);

        Assert.AreEqual(new EntraUser(UserId, "Kim Lee", "kim_fabrikam.example#EXT#@contoso.example", "kim@fabrikam.example", false, "Guest", null), user);
        Assert.AreEqual("/v1.0/users/kim_fabrikam.example%23EXT%23@contoso.example", network.Sent[0].Url.AbsolutePath);
        Assert.Contains("$select=id,displayName,userPrincipalName,mail,accountEnabled,userType,onPremisesSyncEnabled", Uri.UnescapeDataString(network.Sent[0].Url.Query));
    }

    [TestMethod]
    public async Task A_user_by_object_id_is_read_by_the_id_in_lower_case()
    {
        network.Answer(HttpStatusCode.OK, Kim);

        _ = await reader.FindAsync(UserId.ToUpperInvariant(), CancellationToken.None);

        Assert.AreEqual($"/v1.0/users/{UserId}", network.Sent[0].Url.AbsolutePath);
    }

    [TestMethod]
    public async Task A_user_by_name_is_found_by_the_exact_name_quoted_and_a_name_two_users_share_is_refused()
    {
        network
            .Answer(HttpStatusCode.OK, $$"""{"value": [{{Kim}}]}""")
            .Answer(HttpStatusCode.OK, $$"""{"value": [{{Kim}}, {{Kim}}]}""")
            .Answer(HttpStatusCode.OK, """{"value": []}""");

        EntraUser user = await reader.FindAsync("Kim O'Lee", CancellationToken.None);
        InputException twice = await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindAsync("Kim Lee", CancellationToken.None));
        NotFoundException none = await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.FindAsync("Nobody", CancellationToken.None));

        Assert.AreEqual(UserId, user.Id);
        Assert.Contains("$filter=displayName eq 'Kim O''Lee'", Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.AreEqual(("entra.user.ambiguous", "entra.user.ambiguous.hint"), (twice.Code, twice.Hint?.Code));
        Assert.AreEqual("entra.user.not.found", none.Code);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("users/kim")]
    [DataRow("kim\n@contoso.example")]
    public async Task Text_that_cannot_name_a_user_is_refused_before_anything_is_sent(string asked)
    {
        InputException error = await Assert.ThrowsExactlyAsync<InputException>(() => reader.FindAsync(asked, CancellationToken.None));

        Assert.AreEqual("entra.user.bad", error.Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_user_principal_name_no_one_has_is_not_found_and_a_refusal_says_what_reading_users_needs()
    {
        network
            .Answer(HttpStatusCode.NotFound, """{"error": {"code": "Request_ResourceNotFound", "message": "Resource does not exist."}}""")
            .Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges."}}""");

        NotFoundException none = await Assert.ThrowsExactlyAsync<NotFoundException>(() => reader.FindAsync("gone@contoso.example", CancellationToken.None));
        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.FindAsync("kim@contoso.example", CancellationToken.None));

        Assert.AreEqual("entra.user.not.found", none.Code);
        Assert.AreEqual(("entra.user.hint.scope", 403), (refused.Hint?.Code, refused.Status));
    }

    [TestMethod]
    public async Task Memberships_mark_the_groups_held_directly_and_take_the_roles_held_now_leaving_out_anything_else()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"@odata.type": "#microsoft.graph.group", "id": "g-direct", "displayName": "SOC analysts", "groupTypes": [], "securityEnabled": true}]}""")
            .Answer(HttpStatusCode.OK, """
                {"value": [
                  {"@odata.type": "#microsoft.graph.group", "id": "g-direct", "displayName": "SOC analysts", "groupTypes": [], "securityEnabled": true},
                  {"@odata.type": "#microsoft.graph.group", "id": "g-nested", "displayName": "all staff", "groupTypes": ["Unified", "DynamicMembership"], "securityEnabled": false},
                  {"@odata.type": "#microsoft.graph.directoryRole", "id": "r-1", "displayName": "Security Reader", "roleTemplateId": "5d6b6bb7-de71-4623-b4af-96380a352509"},
                  {"@odata.type": "#microsoft.graph.administrativeUnit", "id": "au-1", "displayName": "London"}]}
                """);

        UserMemberships memberships = await reader.MembershipsAsync(kim, CancellationToken.None);

        Assert.AreEqual(
            "all staff g-nested True False False|SOC analysts g-direct False True True",
            string.Join('|', memberships.Groups.Select(group => $"{group.Name} {group.Id} {group.IsDynamic} {group.IsSecurity} {group.IsDirect}")));
        Assert.AreEqual(new UserRole("Security Reader", "5d6b6bb7-de71-4623-b4af-96380a352509", UserRoleState.Active, "/", null), memberships.ActiveRoles.Single());
        Assert.AreEqual($"/v1.0/users/{UserId}/memberOf /v1.0/users/{UserId}/transitiveMemberOf", string.Join(' ', network.Sent.Select(sent => sent.Url.AbsolutePath)));
    }

    [TestMethod]
    public async Task A_refused_membership_read_says_what_it_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.MembershipsAsync(kim, CancellationToken.None));

        Assert.AreEqual("entra.membership.hint.scope", refused.Hint?.Code);
    }

    [TestMethod]
    public async Task Eligible_roles_are_read_for_the_user_with_their_definitions_and_ends()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [
              {"roleDefinitionId": "62e90394-69f5-4237-9190-012177145e10", "directoryScopeId": "/", "roleDefinition": {"displayName": "Global Administrator", "templateId": "62e90394-69f5-4237-9190-012177145e10"}, "scheduleInfo": {"expiration": {"type": "afterDateTime", "endDateTime": "2027-06-30T00:00:00Z"}}},
              {"roleDefinitionId": "def-only", "directoryScopeId": "", "scheduleInfo": {"expiration": {"type": "noExpiration"}}}]}
            """);

        IReadOnlyList<UserRole> roles = await reader.EligibleRolesAsync(kim, CancellationToken.None);

        Assert.AreEqual(new UserRole("def-only", "def-only", UserRoleState.Eligible, "/", null), roles[0]);
        Assert.AreEqual(new UserRole("Global Administrator", "62e90394-69f5-4237-9190-012177145e10", UserRoleState.Eligible, "/", new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero)), roles[1]);
        Assert.Contains($"$filter=principalId eq '{UserId}'", Uri.UnescapeDataString(network.Sent[0].Url.Query));
        Assert.Contains("$expand=roleDefinition", Uri.UnescapeDataString(network.Sent[0].Url.Query));
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Forbidden)]
    [DataRow(HttpStatusCode.BadRequest)]
    public async Task Eligibility_that_cannot_be_read_says_it_needs_pim_and_the_permission(HttpStatusCode status)
    {
        network.Answer(status, """{"error": {"code": "AadPremiumLicenseRequired", "message": "The tenant needs an AAD Premium 2 license."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.EligibleRolesAsync(kim, CancellationToken.None));

        Assert.AreEqual("entra.eligible.hint.scope", refused.Hint?.Code);
    }

    [TestMethod]
    public async Task Sign_ins_are_read_since_the_time_given_and_stop_at_the_most_asked_for()
    {
        network
            .Answer(HttpStatusCode.OK, """
                {"value": [
                  {"id": "s1", "createdDateTime": "2026-12-16T09:00:00Z", "userPrincipalName": "kim@contoso.example", "appDisplayName": "Azure Portal", "ipAddress": "203.0.113.7", "clientAppUsed": "Browser", "conditionalAccessStatus": "success", "status": {"errorCode": 0}, "deviceDetail": {"displayName": "LT-0042", "operatingSystem": "Windows10"}, "location": {"city": "Leeds", "countryOrRegion": "GB"}},
                  {"id": "s2", "createdDateTime": "2026-12-16T08:00:00Z", "userPrincipalName": "kim@contoso.example", "appDisplayName": "Office 365 Exchange Online", "status": {"errorCode": 50126, "failureReason": "Invalid username or password."}, "location": {"countryOrRegion": "NL"}}],
                 "@odata.nextLink": "https://graph.microsoft.com/v1.0/auditLogs/signIns?$skiptoken=b"}
                """)
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "s3", "status": {"errorCode": 1.5}}, {"id": "s4"}]}""");

        IReadOnlyList<SignInEvent> events = await reader.SignInsAsync(kim, new DateTimeOffset(2026, 12, 9, 9, 30, 0, TimeSpan.Zero), failuresOnly: true, most: 3, CancellationToken.None);

        string query = Uri.UnescapeDataString(network.Sent[0].Url.Query);
        Assert.Contains($"$filter=userId eq '{UserId}' and createdDateTime ge 2026-12-09T09:30:00Z and status/errorCode ne 0", query);
        Assert.Contains("$top=3", query);
        Assert.AreEqual("s1 s2 s3", string.Join(' ', events.Select(item => item.Id)));
        Assert.AreEqual(new SignInEvent("s1", new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero), "kim@contoso.example", "Azure Portal", "203.0.113.7", "Browser", "success", 0, string.Empty, "LT-0042", "Windows10", "Leeds, GB"), events[0]);
        Assert.AreEqual((50126, false, "NL", "Invalid username or password."), (events[1].ErrorCode, events[1].Succeeded, events[1].Location, events[1].FailureReason));
        Assert.AreEqual((0, true), (events[2].ErrorCode, events[2].Succeeded));
    }

    [TestMethod]
    [DataRow("Authentication_RequestFromNonPremiumTenantOrB2CTenant", "signins.hint.premium")]
    [DataRow("Authorization_RequestDenied", "signins.hint.scope")]
    public async Task A_refused_sign_in_read_says_whether_it_is_the_licence_or_the_permission(string code, string hint)
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "CODE", "message": "No."}}""".Replace("CODE", code, StringComparison.Ordinal));

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.SignInsAsync(kim, clock.GetUtcNow().AddDays(-1), failuresOnly: false, most: 50, CancellationToken.None));

        Assert.AreEqual(hint, refused.Hint?.Code);
        Assert.DoesNotContain("errorCode", Uri.UnescapeDataString(network.Sent[0].Url.Query));
    }
}
