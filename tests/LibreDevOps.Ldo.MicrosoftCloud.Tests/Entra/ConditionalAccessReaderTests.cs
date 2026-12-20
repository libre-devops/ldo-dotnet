using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class ConditionalAccessReaderTests : IDisposable
{
    private const string BreakGlass = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string Admins = "aaaaaaaa-0000-0000-0000-000000000002";
    private const string GlobalAdmin = "62e90394-69f5-4237-9190-012177145e10";
    private const string Office = "00000002-0000-0ff1-ce00-000000000000";
    private const string Offices = "aaaaaaaa-0000-0000-0000-000000000003";

    private const string Full = $$$"""
        {
          "id": "p1", "displayName": "Require MFA for admins", "state": "enabled",
          "createdDateTime": "2026-01-02T03:04:05Z", "modifiedDateTime": "2026-12-15T08:00:00Z",
          "conditions": {
            "users": {"includeUsers": [], "excludeUsers": ["{{{BreakGlass}}}"], "includeGroups": ["{{{Admins}}}"], "excludeGroups": [], "includeRoles": ["{{{GlobalAdmin}}}"], "excludeRoles": []},
            "applications": {"includeApplications": ["All"], "excludeApplications": ["{{{Office}}}"], "includeUserActions": []},
            "clientAppTypes": ["browser", "mobileAppsAndDesktopClients"],
            "platforms": {"includePlatforms": ["all"], "excludePlatforms": ["linux"]},
            "locations": {"includeLocations": ["All"], "excludeLocations": ["{{{Offices}}}", "AllTrusted"]},
            "signInRiskLevels": ["high", "medium"], "userRiskLevels": [],
            "devices": {"deviceFilter": {"mode": "exclude", "rule": "device.isCompliant -eq True"}}
          },
          "grantControls": {"operator": "OR", "builtInControls": ["mfa", "compliantDevice"], "customAuthenticationFactors": [], "termsOfUse": ["t1"], "authenticationStrength": {"displayName": "Phishing-resistant MFA"}},
          "sessionControls": {"signInFrequency": {"isEnabled": true, "value": 4, "type": "hours", "frequencyInterval": "timeBased"}, "persistentBrowser": {"isEnabled": true, "mode": "never"}, "cloudAppSecurity": {"isEnabled": true, "cloudAppSecurityType": "monitorOnly"}, "applicationEnforcedRestrictions": {"isEnabled": true}, "disableResilienceDefaults": true}
        }
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ConditionalAccessReader reader;

    public ConditionalAccessReaderTests() =>
        reader = new ConditionalAccessReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Every_policy_is_read_across_pages_and_given_by_name()
    {
        network
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "b", "displayName": "block legacy", "state": "disabled"}], "@odata.nextLink": "https://graph.microsoft.com/v1.0/identity/conditionalAccess/policies?$skiptoken=2"}""")
            .Answer(HttpStatusCode.OK, """{"value": [{"id": "a", "displayName": "Admins MFA", "state": "enabledForReportingButNotEnforced"}, {"id": "c", "displayName": "Odd", "state": "somethingNew"}]}""");

        // Graph takes one Conditional Access request a second, so the second page waits its turn.
        Task<IReadOnlyList<ConditionalAccessPolicy>> reading = reader.PoliciesAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(2));
        IReadOnlyList<ConditionalAccessPolicy> policies = await reading;

        Assert.AreEqual("Admins MFA ReportOnly|block legacy Off|Odd Off", string.Join('|', policies.Select(policy => $"{policy.Name} {policy.State}")));
        Assert.AreEqual("/v1.0/identity/conditionalAccess/policies", network.Sent[0].Url.AbsolutePath);
        Assert.HasCount(2, network.Sent);
    }

    [TestMethod]
    public async Task A_policy_is_read_with_its_conditions_grants_and_session_flattened()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Full}}]}""");

        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();

        Assert.AreEqual((PolicyState.On, "Require MFA for admins"), (policy.State, policy.Name));
        Assert.AreEqual(BreakGlass, policy.Users.Exclude.Single());
        Assert.AreEqual((Admins, GlobalAdmin), (policy.Groups.Include.Single(), policy.Roles.Include.Single()));
        Assert.AreEqual("All|" + Office, $"{policy.Applications.Include.Single()}|{policy.Applications.Exclude.Single()}");
        Assert.AreEqual("browser mobileAppsAndDesktopClients|all|linux|All|AllTrusted|high medium", string.Join('|', string.Join(' ', policy.ClientApps), policy.Platforms.Include.Single(), policy.Platforms.Exclude.Single(), policy.Locations.Include.Single(), policy.Locations.Exclude[1], string.Join(' ', policy.SignInRisk)));
        Assert.AreEqual("exclude: device.isCompliant -eq True", policy.DeviceFilter);
        Assert.AreEqual(("mfa compliantDevice termsOfUse", "OR", "Phishing-resistant MFA"), (string.Join(' ', policy.Grants), policy.GrantOperator, policy.AuthenticationStrength));
        Assert.AreEqual(new SessionControls(TimeSpan.FromHours(4), false, "never", true, "monitorOnly", true), policy.Session);
        Assert.IsFalse(policy.Session.IsEmpty);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero), policy.Changed);
    }

    [TestMethod]
    public async Task A_policy_with_no_conditions_or_controls_reads_as_empty_and_one_never_changed_was_changed_when_made()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "x", "displayName": "Bare", "state": "enabled", "createdDateTime": "2026-03-01T00:00:00Z", "modifiedDateTime": null, "conditions": {"platforms": null, "locations": null}, "grantControls": null, "sessionControls": {"signInFrequency": {"isEnabled": true, "frequencyInterval": "everyTime"}}}]}""");

        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();

        Assert.IsTrue(policy.Users.IsEmpty && policy.Platforms.IsEmpty && policy.Locations.IsEmpty);
        Assert.AreEqual((0, string.Empty, string.Empty), (policy.Grants.Count, policy.GrantOperator, policy.DeviceFilter));
        Assert.AreEqual(new SessionControls(null, true, string.Empty, false, string.Empty, false), policy.Session);
        Assert.AreEqual(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), policy.Changed);
        Assert.IsTrue(new SessionControls(null, false, string.Empty, false, string.Empty, false).IsEmpty);
    }

    [TestMethod]
    public async Task Sign_in_frequency_in_days_is_read_as_days()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "x", "displayName": "Weekly", "state": "enabled", "sessionControls": {"signInFrequency": {"isEnabled": true, "value": 7, "type": "days", "frequencyInterval": "timeBased"}}}]}""");

        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();

        Assert.AreEqual(TimeSpan.FromDays(7), policy.Session.SignInEvery);
    }

    [TestMethod]
    public async Task A_refusal_says_the_permission_and_that_the_azure_cli_does_not_carry_it()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.PoliciesAsync(CancellationToken.None));

        Assert.AreEqual(CloudTexts.ConditionalAccessHintScope.Id, refused.Hint?.Code);
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        ConditionalAccessReader browser = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.PoliciesAsync(CancellationToken.None));

        Assert.AreEqual(CloudTexts.ConditionalAccessHintScopeApp.Id, refused.Hint?.Code);
        Assert.DoesNotContain("Azure CLI", refused.Hint!.ToString());
    }

    [TestMethod]
    public async Task Names_are_read_for_the_ids_a_policy_holds_and_kept_for_the_next()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Full}}]}""");
        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();
        clock.Advance(TimeSpan.FromSeconds(2));
        network
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/directoryObjects/getByIds", HttpStatusCode.OK, $$"""{"value": [{"id": "{{BreakGlass}}", "displayName": "", "userPrincipalName": "breakglass@contoso.example"}, {"id": "{{Admins}}", "displayName": "Tenant admins"}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/servicePrincipals", HttpStatusCode.OK, $$"""{"value": [{"appId": "{{Office}}", "displayName": "Office 365 Exchange Online"}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/roleManagement/directory/roleDefinitions", HttpStatusCode.OK, $$"""{"value": [{"id": "{{GlobalAdmin}}", "templateId": "{{GlobalAdmin}}", "displayName": "Global Administrator"}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/identity/conditionalAccess/namedLocations", HttpStatusCode.OK, $$"""{"value": [{"id": "{{Offices}}", "displayName": "UK offices"}]}""");

        PolicyNames names = await reader.NamesAsync(policy, CancellationToken.None);
        int asked = network.Sent.Count;
        PolicyNames again = await reader.NamesAsync(policy, CancellationToken.None);

        Assert.AreEqual(
            "breakglass@contoso.example|Tenant admins|Global Administrator|Office 365 Exchange Online|UK offices|All",
            string.Join('|', new[] { BreakGlass, Admins, GlobalAdmin, Office, Offices, "All" }.Select(names.Of)));
        Assert.HasCount(0, names.Unread);
        Assert.AreEqual((5, 5), (asked, network.Sent.Count));
        Assert.AreEqual("Tenant admins", again.Of(Admins.ToUpperInvariant()));
        SentRequest byIds = network.Sent.Single(sent => sent.Url.AbsolutePath == "/v1.0/directoryObjects/getByIds");
        Assert.AreEqual("POST", byIds.Method);
        Assert.AreEqual($$"""{"ids":["{{BreakGlass}}","{{Admins}}"],"types":["user","group"]}""", byIds.BodyText);
        Assert.Contains($"appId in ('{Office}')", Uri.UnescapeDataString(network.Sent.Single(sent => sent.Url.AbsolutePath == "/v1.0/servicePrincipals").Url.Query));
    }

    [TestMethod]
    public async Task A_kind_of_name_that_cannot_be_read_is_said_and_the_rest_are_named()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{Full}}]}""");
        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();
        clock.Advance(TimeSpan.FromSeconds(2));
        network
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/directoryObjects/getByIds", HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "no"}}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/servicePrincipals", HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "no"}}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/roleManagement/directory/roleDefinitions", HttpStatusCode.OK, $$"""{"value": [{"id": "{{GlobalAdmin}}", "templateId": "{{GlobalAdmin}}", "displayName": "Global Administrator"}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/identity/conditionalAccess/namedLocations", HttpStatusCode.OK, """{"value": []}""");

        PolicyNames names = await reader.NamesAsync(policy, CancellationToken.None);

        Assert.AreEqual("People Apps", string.Join(' ', names.Unread));
        Assert.AreEqual((Admins, "Global Administrator", Offices), (names.Of(Admins), names.Of(GlobalAdmin), names.Of(Offices)));
    }

    [TestMethod]
    public async Task A_policy_naming_only_words_such_as_all_reads_no_names()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "x", "displayName": "All", "state": "enabled", "conditions": {"users": {"includeUsers": ["All"], "excludeUsers": ["GuestsOrExternalUsers"]}, "applications": {"includeApplications": ["Office365"]}, "locations": {"includeLocations": ["AllTrusted"]}}}]}""");
        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();

        PolicyNames names = await reader.NamesAsync(policy, CancellationToken.None);

        Assert.AreEqual((1, 0, "Office365"), (network.Sent.Count, names.Unread.Count, names.Of("Office365")));
    }

    [TestMethod]
    public async Task More_app_ids_than_graph_takes_at_once_are_asked_for_in_batches()
    {
        string apps = string.Join(',', Enumerable.Range(1, 16).Select(at => $"\"bbbbbbbb-0000-0000-0000-{at:D12}\""));
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "x", "displayName": "Apps", "state": "enabled", "conditions": {"applications": {"includeApplications": [APPS]}}}]}""".Replace("APPS", apps, StringComparison.Ordinal));
        ConditionalAccessPolicy policy = (await reader.PoliciesAsync(CancellationToken.None)).Single();
        network.Answer(HttpStatusCode.OK, """{"value": []}""").Answer(HttpStatusCode.OK, """{"value": []}""");

        PolicyNames names = await reader.NamesAsync(policy, CancellationToken.None);

        Assert.HasCount(3, network.Sent);
        Assert.HasCount(0, names.Unread);
    }
}
