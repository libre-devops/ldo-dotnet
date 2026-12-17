using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.DefenderForCloud;

[TestClass]
public sealed class DefenderForCloudReaderTests : IDisposable
{
    private const string Tenant = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string First = "11111111-0000-0000-0000-000000000001";
    private const string Second = "11111111-0000-0000-0000-000000000002";
    private static readonly TenantProfile Contoso = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public);
    private static readonly CloudSubscription Production = new(First, "Production", "Enabled", Tenant);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly DefenderForCloudReader reader;

    public DefenderForCloudReaderTests() =>
        reader = new DefenderForCloudReader(new ApiClient(ResourceManagerApi.Options(Cloud.Public.ResourceManager, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Every_subscription_seen_in_the_profiles_tenant_is_read_across_pages_by_name()
    {
        network
            .Answer(HttpStatusCode.OK, $$"""{"value": [{"subscriptionId": "{{Second}}", "displayName": "zeta", "state": "Enabled", "tenantId": "{{Tenant}}"}, {"subscriptionId": "22222222-0000-0000-0000-000000000009", "displayName": "Elsewhere", "tenantId": "bbbbbbbb-0000-0000-0000-000000000002"}], "nextLink": "https://management.azure.com/subscriptions?api-version=2022-12-01&$skiptoken=2"}""")
            .Answer(HttpStatusCode.OK, $$"""{"value": [{"subscriptionId": "{{First}}", "displayName": "Alpha", "state": "Enabled", "tenantId": "{{Tenant.ToUpperInvariant()}}"}]}""");

        IReadOnlyList<CloudSubscription> found = await reader.SubscriptionsAsync(Contoso, CancellationToken.None);

        Assert.AreEqual("Alpha zeta", string.Join(' ', found.Select(subscription => subscription.Name)));
        Assert.AreEqual("https://management.azure.com/subscriptions?api-version=2022-12-01", network.Sent[0].Url.AbsoluteUri);
    }

    [TestMethod]
    public async Task A_profile_that_names_its_subscription_reads_that_one_alone()
    {
        network.Answer(HttpStatusCode.OK, $$"""{"subscriptionId": "{{First}}", "displayName": "Production", "state": "Enabled", "tenantId": "{{Tenant}}"}""");

        IReadOnlyList<CloudSubscription> found = await reader.SubscriptionsAsync(Contoso with { SubscriptionId = First.ToUpperInvariant() }, CancellationToken.None);

        Assert.AreEqual("Production", found.Single().Name);
        Assert.AreEqual($"/subscriptions/{First}", network.Sent[0].Url.AbsolutePath);
    }

    [TestMethod]
    public async Task A_named_subscription_that_is_not_an_id_is_refused_before_anything_is_sent()
    {
        await Assert.ThrowsExactlyAsync<InputException>(() => reader.SubscriptionsAsync(Contoso with { SubscriptionId = "../providers" }, CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_subscription_is_read_in_full_its_four_reads_at_once()
    {
        Answer("/secureScores/ascScore", """{"properties": {"score": {"current": 31.5, "max": 58, "percentage": 0.5431}}}""");
        Answer("/secureScoreControls", """
            {"value": [
              {"name": "a", "properties": {"displayName": "Enable MFA", "score": {"current": 0, "max": 10}, "healthyResourceCount": 0, "unhealthyResourceCount": 2, "notApplicableResourceCount": 1}},
              {"name": "b", "properties": {"displayName": "Encrypt data in transit", "score": {"current": 3, "max": 4}, "healthyResourceCount": 9, "unhealthyResourceCount": 1}},
              {"name": "c", "properties": {"displayName": "Custom", "score": {"current": 0, "max": 0}}}
            ]}
            """);
        Answer("/assessments", $$"""
            {"value": [
              {{Assessment("Storage accounts should restrict network access", "Medium", "Unhealthy", "/subscriptions/" + First + "/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/stcontoso")}},
              {{Assessment("MFA should be enabled on accounts with owner permissions", "High", "Unhealthy", "/subscriptions/" + First)}},
              {{Assessment("Key vaults should have soft delete enabled", "High", "Healthy", "/subscriptions/" + First + "/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv")}}
            ]}
            """);
        Answer("/pricings", """{"value": [{"name": "VirtualMachines", "properties": {"pricingTier": "Standard", "subPlan": "P2", "enablementTime": "2026-01-05T10:00:00Z"}}, {"name": "KeyVaults", "properties": {"pricingTier": "Free"}}]}""");

        SubscriptionPosture posture = await reader.PostureAsync(Production, CancellationToken.None);

        Assert.IsNull(posture.Problem);
        Assert.AreEqual((31.5, 58.0, 0.5431), (posture.Score?.Current, posture.Score?.Max, posture.Score?.Percentage));
        Assert.AreEqual("Enable MFA 10|Encrypt data in transit 1", string.Join('|', posture.Controls.Select(control => $"{control.Name} {control.PointsLost}")));
        Assert.AreEqual("High MFA should be enabled on accounts with owner permissions|Medium Storage accounts should restrict network access", string.Join('|', posture.Failing.Select(item => $"{item.Severity} {item.Name}")));
        Assert.AreEqual(("stcontoso", false), (posture.Failing[1].ResourceName, posture.FailingCut));
        Assert.AreEqual("KeyVaults False|VirtualMachines True", string.Join('|', posture.Plans.Select(plan => $"{plan.Name} {plan.On}")));
        Assert.AreEqual(
            "/subscriptions/11111111-0000-0000-0000-000000000001/providers/Microsoft.Security/assessments?api-version=2021-06-01&$expand=metadata",
            network.Sent.Select(sent => Uri.UnescapeDataString(sent.Url.PathAndQuery)).Single(sent => sent.Contains("/assessments", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task A_subscription_without_a_secure_score_is_read_without_one()
    {
        AnswerRefused("/secureScores/ascScore", HttpStatusCode.NotFound);
        Answer("/secureScoreControls", """{"value": []}""");
        Answer("/assessments", """{"value": []}""");
        Answer("/pricings", """{"value": []}""");

        SubscriptionPosture posture = await reader.PostureAsync(Production, CancellationToken.None);

        Assert.AreEqual((null, null), (posture.Score, posture.Problem));
    }

    [TestMethod]
    public async Task A_refusal_is_kept_with_the_subscription_and_says_what_reading_needs()
    {
        AnswerRefused("/secureScores/ascScore", HttpStatusCode.Forbidden);
        AnswerRefused("/secureScoreControls", HttpStatusCode.Forbidden);
        AnswerRefused("/assessments", HttpStatusCode.Forbidden);
        AnswerRefused("/pricings", HttpStatusCode.Forbidden);

        SubscriptionPosture posture = await reader.PostureAsync(Production, CancellationToken.None);

        Assert.AreEqual(("defender.for.cloud.hint.scope", 0), (posture.Problem?.Hint?.Code, posture.Failing.Count));
    }

    [TestMethod]
    public async Task Another_failure_of_the_score_is_kept_as_it_is()
    {
        AnswerRefused("/secureScores/ascScore", HttpStatusCode.Conflict);
        Answer("/secureScoreControls", """{"value": []}""");
        Answer("/assessments", """{"value": []}""");
        Answer("/pricings", """{"value": []}""");

        SubscriptionPosture posture = await reader.PostureAsync(Production, CancellationToken.None);

        Assert.AreEqual(409, (posture.Problem as ApiException)?.Status);
    }

    [TestMethod]
    public async Task A_subscription_whose_id_is_not_one_is_kept_with_why()
    {
        SubscriptionPosture posture = await reader.PostureAsync(Production with { Id = "nope" }, CancellationToken.None);

        Assert.IsInstanceOfType<InputException>(posture.Problem);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task Nothing_to_read_is_a_mistake()
    {
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => reader.PostureAsync(null!, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => reader.SubscriptionsAsync(null!, CancellationToken.None));
    }

    private static string Assessment(string name, string severity, string status, string resource) =>
        $$"""{"id": "{{resource}}/providers/Microsoft.Security/assessments/x", "name": "x", "properties": {"displayName": "{{name}}", "status": {"code": "{{status}}", "cause": ""}, "metadata": {"severity": "{{severity}}"} } }""";

    private void Answer(string rest, string json) =>
        network.AnswerWhen(request => request.RequestUri!.AbsolutePath.EndsWith(rest, StringComparison.Ordinal), HttpStatusCode.OK, json);

    private void AnswerRefused(string rest, HttpStatusCode status)
    {
        // A refused token is sent once more, so a 401 or 403 may be asked twice.
        for (int time = 0; time < 2; time++)
        {
            network.AnswerWhen(request => request.RequestUri!.AbsolutePath.EndsWith(rest, StringComparison.Ordinal), status, """{"error": {"code": "AuthorizationFailed", "message": "The client does not have authorization."}}""");
        }
    }
}
