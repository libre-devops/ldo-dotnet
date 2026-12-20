using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Detections;

[TestClass]
public sealed class DetectionRuleReaderTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly DetectionRuleReader reader;

    public DetectionRuleReaderTests() =>
        reader = new DetectionRuleReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task It_reads_every_page_of_graphs_beta_and_lists_the_rules_by_name_numbers_in_order()
    {
        network.Answer(HttpStatusCode.OK, """
            {"value": [{"id": "3", "displayName": "web10 beacon", "status": "enabled"}, {"id": "1", "displayName": "Web2 beacon", "status": "autoDisabled"}, 7],
             "@odata.nextLink": "https://graph.microsoft.com/beta/security/rules/detectionRules?$skiptoken=next"}
            """);
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "2", "displayName": "ASR bypass", "isEnabled": false}]}""");

        IReadOnlyList<DetectionRule> rules = await reader.ListAsync(CancellationToken.None);

        Assert.AreEqual("/beta/security/rules/detectionRules", network.Sent[0].Url.AbsolutePath);
        Assert.AreEqual("?$skiptoken=next", network.Sent[1].Url.Query);
        Assert.AreEqual("ASR bypass|Web2 beacon|web10 beacon", string.Join('|', rules.Select(rule => rule.DisplayName)));
        Assert.AreEqual("disabled autoDisabled enabled", string.Join(' ', rules.Select(rule => rule.Status)));
    }

    [TestMethod]
    public async Task A_refusal_says_which_permission_the_rules_need()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ListAsync(CancellationToken.None));

        Assert.AreEqual(("detections.hint.scope", 403), (error.Hint?.Code, error.Status));
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refusal_names_what_its_app_registration_needs()
    {
        DetectionRuleReader browser = new(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock), SignInMethod.Interactive);
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => browser.ListAsync(CancellationToken.None));

        Assert.AreEqual(("detections.hint.scope.app", 403), (error.Hint?.Code, error.Status));
        Assert.DoesNotContain("Azure CLI", error.Hint!.ToString());
    }

    [TestMethod]
    public async Task Another_failure_is_left_as_graph_gave_it()
    {
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "No."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => reader.ListAsync(CancellationToken.None));

        Assert.AreNotEqual("detections.hint.scope", error.Hint?.Code);
    }
}
