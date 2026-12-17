using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimSettingsTests : IDisposable
{
    private const string Prod = "/subscriptions/cccccccc-0000-0000-0000-000000000001";
    private const string OwnerId = Prod + "/providers/Microsoft.Authorization/roleDefinitions/ffffffff-0000-0000-0000-000000000001";
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private readonly FakeTimeProvider clock = new();
    private readonly FakeTransport network = new();
    private readonly ProfileSessions sessions;
    private readonly PimReader reader;

    public PimSettingsTests()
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
    public async Task An_entra_roles_settings_come_from_its_directory_wide_policy()
    {
        PimFixture.Queue(network, "G2", "G1", "G1b", "G3", "G4", "G9.2");
        AreaRead entra = await reader.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        SettingsRead read = await reader.ReadSettingsAsync(entra.Roles.Single(role => role.Role == "Security Administrator"), CancellationToken.None);

        Assert.IsNull(read.Problem);
        Assert.AreEqual("PT4H | mfa reason approval | Contoso Security Leads, bbbbbbbb-0000-0000-0000-000000000002 |  | P365D | P180D", Shown(read.Settings!));
        Assert.AreEqual(TimeSpan.FromHours(4), read.Settings!.Longest);
        Assert.AreEqual(
            "https://graph.microsoft.com/v1.0/policies/roleManagementPolicyAssignments?%24filter=scopeId%20eq%20%27%2F%27%20and%20scopeType%20eq%20%27DirectoryRole%27%20and%20roleDefinitionId%20eq%20%27dddddddd-0000-0000-0000-000000000002%27&%24expand=policy%28%24expand%3Drules%29",
            network.Sent[^1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_groups_members_and_owners_have_policies_of_their_own()
    {
        PimFixture.Queue(network, "G5", "G8.3", "G8.1", "G8.2", "G6", "G7", "G10.1", "G10.2");
        AreaRead groups = await reader.ReadAreaAsync(PimArea.Groups, CancellationToken.None);
        Standing member = groups.Roles.Single(role => role.Name == "member of Contoso Platform Admins");
        Standing owner = groups.Roles.Single(role => role.Name == "owner of Contoso Platform Admins");

        SettingsRead memberSettings = await reader.ReadSettingsAsync(member, CancellationToken.None);
        SettingsRead ownerSettings = await reader.ReadSettingsAsync(owner, CancellationToken.None);

        Assert.AreEqual(TimeSpan.FromHours(8), memberSettings.Settings?.Longest);
        Assert.AreEqual(TimeSpan.FromHours(2), ownerSettings.Settings?.Longest);
        Assert.IsTrue(ownerSettings.Settings?.RequiresMfa);
        Assert.Contains("scopeId%20eq%20%27eeeeeeee-0000-0000-0000-000000000001%27%20and%20scopeType%20eq%20%27Group%27%20and%20roleDefinitionId%20eq%20%27owner%27", network.Sent[^1].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task An_azure_roles_settings_come_from_its_scopes_policy_for_that_definition()
    {
        PimFixture.Queue(network, "A5.1");

        SettingsRead read = await reader.ReadSettingsAsync(Azure(OwnerId, Prod), CancellationToken.None);

        Assert.IsNull(read.Problem);
        Assert.AreEqual("PT4H | mfa reason approval | Contoso Security Leads |  | P365D | permanent allowed", Shown(read.Settings!));
        Assert.AreEqual(
            $"https://management.azure.com{Prod}/providers/Microsoft.Authorization/roleManagementPolicyAssignments?api-version=2020-10-01&%24filter=roleDefinitionId%20eq%20%27%2Fsubscriptions%2Fcccccccc-0000-0000-0000-000000000001%2Fproviders%2FMicrosoft.Authorization%2FroleDefinitions%2Fffffffff-0000-0000-0000-000000000001%27",
            network.Sent[0].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task An_azure_policy_for_another_role_is_never_taken_for_this_ones()
    {
        network.Answer(HttpStatusCode.OK, """{"value":[{"properties":{"roleDefinitionId":"/providers/Microsoft.Authorization/roleDefinitions/ffffffff-0000-0000-0000-000000000009","effectiveRules":[]}}]}""");

        SettingsRead read = await reader.ReadSettingsAsync(Azure(OwnerId, Prod), CancellationToken.None);

        Assert.IsNull(read.Settings);
        Assert.AreEqual("No PIM settings found for Owner.", read.Problem?.Text);
    }

    [TestMethod]
    public async Task A_role_with_no_policy_has_no_settings()
    {
        network.Answer(HttpStatusCode.OK, """{"value":[]}""");

        SettingsRead read = await reader.ReadSettingsAsync(Entra("dddddddd-0000-0000-0000-000000000002"), CancellationToken.None);

        Assert.AreEqual("No PIM settings found for Security Administrator.", read.Problem?.Text);
    }

    [TestMethod]
    public async Task Ids_that_cannot_go_into_a_request_are_refused_before_anything_is_sent()
    {
        SettingsRead badScope = await reader.ReadSettingsAsync(Azure(OwnerId, "/providers/Microsoft.Web/sites/app1"), CancellationToken.None);
        SettingsRead badDefinition = await reader.ReadSettingsAsync(Azure("/providers/Microsoft.Authorization/roleDefinitions/owner", Prod), CancellationToken.None);
        SettingsRead badEntra = await reader.ReadSettingsAsync(Entra("Security Administrator"), CancellationToken.None);
        SettingsRead badAccess = await reader.ReadSettingsAsync(Group("eeeeeeee-0000-0000-0000-000000000001", "Member"), CancellationToken.None);
        SettingsRead badGroup = await reader.ReadSettingsAsync(Group("../groups", "member"), CancellationToken.None);

        Assert.AreEqual("'/providers/Microsoft.Web/sites/app1' isn't a valid Azure scope.", badScope.Problem?.Text);
        Assert.AreEqual(ProblemKind.Input, badDefinition.Problem?.Kind);
        Assert.AreEqual(ProblemKind.Input, badEntra.Problem?.Kind);
        Assert.AreEqual("'Member' isn't valid. Use member or owner.", badAccess.Problem?.Text);
        Assert.AreEqual(ProblemKind.Input, badGroup.Problem?.Kind);
        Assert.IsEmpty(network.Sent);
    }

    private static string Shown(PimSettings settings)
    {
        List<string> needs = [];
        needs.AddRange(settings.RequiresMfa ? ["mfa"] : []);
        needs.AddRange(settings.RequiresReason ? ["reason"] : []);
        needs.AddRange(settings.RequiresTicket ? ["ticket"] : []);
        needs.AddRange(settings.RequiresApproval ? ["approval"] : []);
        return $"{settings.MaxActivation} | {string.Join(' ', needs)} | {string.Join(", ", settings.Approvers)} | {settings.AuthenticationContext} | {settings.EligibleExpiry} | {settings.ActiveExpiry}";
    }

    private static Standing Azure(string roleId, string place) => new(RoleKey.Of(PimArea.Azure, roleId, place), "Owner", "sub-contoso-platform-prod", roleId, place, null, null, null);

    private static Standing Entra(string roleId) => new(RoleKey.Of(PimArea.Entra, roleId, "/"), "Security Administrator", "/", roleId, "/", null, null, null);

    private static Standing Group(string groupId, string access) => new(RoleKey.Of(PimArea.Groups, access, groupId), access, "Contoso Platform Admins", access, groupId, null, null, null);
}
