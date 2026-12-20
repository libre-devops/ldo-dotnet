using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.DefenderForCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.ResourceManager;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.DefenderForCloud;

[TestClass]
public sealed class DefenderForCloudStepTests : IDisposable
{
    private const string Tenant = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string Production = "11111111-0000-0000-0000-000000000001";
    private const string Development = "11111111-0000-0000-0000-000000000002";
    private static readonly TenantProfile Contoso = new("contoso", Tenant, SignInMethod.Interactive, Cloud.Public);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly DefenderForCloudReader reader;

    public DefenderForCloudStepTests() =>
        reader = new DefenderForCloudReader(new ApiClient(ResourceManagerApi.Options(Cloud.Public.ResourceManager, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void The_plan_says_which_subscriptions_and_which_severities()
    {
        Assert.AreEqual(
            "Subscriptions: all subscriptions you can access in the tenant|Severity: High",
            string.Join('|', Step().Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual(
            $"Subscriptions: profile subscription {Production}|Severity: Medium and above",
            string.Join('|', Step("medium", Contoso with { SubscriptionId = Production }).Plan.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual("all severities", Step("LOW").Plan[1].Value);
    }

    [TestMethod]
    public void It_is_a_posture_step() => Assert.AreEqual(StepKind.Posture, Step().Kind);

    [TestMethod]
    public void A_severity_it_does_not_know_is_a_mistake() =>
        Assert.ThrowsExactly<ArgumentException>(() => Step("critical"));

    [TestMethod]
    public async Task No_subscriptions_needs_a_look_and_says_nothing_was_checked()
    {
        network.Answer(HttpStatusCode.OK, """{"value": []}""");

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("defender.for.cloud.none", true, true, null), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Incomplete, outcome.Table));
        Assert.IsFalse(new StepCondition("cloud", StepTest.FoundNone).MetBy(outcome), "Nothing to read never found none.");
        Assert.AreEqual("No subscriptions found in this tenant for the signed-in account, so nothing was checked.", outcome.Summary.ToString());
    }

    [TestMethod]
    public async Task High_failing_is_listed_most_severe_first_and_medium_is_left_out()
    {
        Both();

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("defender.for.cloud.failing", "Unhealthy recommendations (High): 2. Subscriptions: 2.", true), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Severity Recommendation Resource Subscription", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "High|Enable MFA|11111111-0000-0000-0000-000000000002|Development;High|Patch machines|vm-01|Production",
            string.Join(';', outcome.Table.Rows.Select(row => string.Join('|', row))));
        Assert.AreEqual(
            "Secure score: Development: no secure score|Plans enabled: Development: 0 of 1|"
                + "Secure score: Production: 31.5 of 58 (54%)|Plans enabled: Production: 1 of 2, VirtualMachines",
            string.Join('|', outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
    }

    [TestMethod]
    public async Task Counting_from_low_takes_every_severity()
    {
        Both();

        StepOutcome outcome = await Step("low").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("High High Medium Low", string.Join(' ', outcome.Table!.Rows.Select(row => row[0])));
    }

    [TestMethod]
    public async Task Nothing_failing_at_the_severity_is_all_well()
    {
        Subscriptions(Production);
        Posture(Production, Score(10, 10), [Assessment(Production, "/x", "Turn on logs", "Low")], []);

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No unhealthy recommendations (High). Subscriptions: 1.", false, false, 0), (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete, outcome.Table!.Rows.Count));
    }

    [TestMethod]
    public async Task A_subscription_not_read_says_why_and_the_rest_are_still_counted()
    {
        Subscriptions(Production, Development);
        Posture(Production, Score(10, 10), [Assessment(Production, "/x", "Patch machines", "High")], []);
        foreach (string rest in new[] { "/secureScores/ascScore", "/secureScoreControls", "/assessments", "/pricings" })
        {
            for (int time = 0; time < 2; time++)
            {
                network.AnswerWhen(request => request.RequestUri!.AbsolutePath == $"/subscriptions/{Development}/providers/Microsoft.Security{rest}", HttpStatusCode.Forbidden, """{"error": {"code": "AuthorizationFailed", "message": "No."}}""");
            }
        }

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("defender.for.cloud.unread", true, true, 1), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Incomplete, outcome.Table!.Rows.Count));
        Assert.AreEqual("Couldn't read 1 of 2 subscriptions. Unhealthy recommendations (High) in the rest: 1.", outcome.Summary.ToString());
        StepFact unread = outcome.Facts.Single(fact => fact.Label.Code == "defender.for.cloud.not.read");
        Assert.AreEqual("Read failed", unread.Label.ToString());
        StringAssert.StartsWith(unread.Value, "Development: ", StringComparison.Ordinal);
        StringAssert.EndsWith(unread.Value, "Reading Defender for Cloud requires Security Reader or Reader on the subscription.", StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task More_failing_than_the_table_lists_says_how_many_were_left_out()
    {
        Subscriptions(Production);
        Posture(Production, Score(0, 10), [.. Enumerable.Range(0, DefenderForCloudStep.MostRows + 2).Select(at => Assessment(Production, $"/r{at}", $"Rule {at:0000}", "High"))], []);

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(DefenderForCloudStep.MostRows, outcome.Table!.Rows.Count);
        Assert.AreEqual("first 500 of 502, most severe first", outcome.Facts.Single(fact => fact.Label.Code == "defender.for.cloud.listed").Value);
        Assert.AreEqual("Unhealthy recommendations (High): 502. Subscriptions: 1.", outcome.Summary.ToString());
    }

    [TestMethod]
    public async Task More_assessments_than_are_read_is_said_for_the_subscription()
    {
        Subscriptions(Production);
        StringBuilder many = new("""{"value": [""");
        for (int at = 0; at <= DefenderForCloudReader.MostAssessments; at++)
        {
            many.Append(at == 0 ? string.Empty : ",").Append("""{"id": "a", "properties": {"status": {"code": "Healthy"}}}""");
        }

        Posture(Production, Score(10, 10), many.Append("]}").ToString(), []);

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(
            "Production: more than 20000 assessments. Only the first 20000 were read, so some unhealthy recommendations may be missing.",
            outcome.Facts.Single(fact => fact.Label.Code == "defender.for.cloud.cut.of").Value);
    }

    private DefenderForCloudStep Step(string severity = "high", TenantProfile? profile = null) =>
        new("cloud", CoreTexts.Written.With(new TextValue("text", "Check Defender for Cloud")), CoreTexts.Written.With(new TextValue("text", "Reads it.")), [], profile ?? Contoso, reader, severity);

    private void Both()
    {
        Subscriptions(Production, Development);
        Posture(
            Production,
            Score(31.5, 58),
            [Assessment(Production, "/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-01", "Patch machines", "High"), Assessment(Production, "/st", "Restrict storage", "Medium")],
            ["""{"name": "VirtualMachines", "properties": {"pricingTier": "Standard"}}""", """{"name": "KeyVaults", "properties": {"pricingTier": "Free"}}"""]);
        Posture(Development, null, [Assessment(Development, string.Empty, "Enable MFA", "High"), Assessment(Development, "/kv", "Turn on logs", "Low")], ["""{"name": "VirtualMachines", "properties": {"pricingTier": "Free"}}"""]);
    }

    private void Subscriptions(params string[] ids) =>
        network.AnswerWhen(
            request => request.RequestUri!.AbsolutePath == "/subscriptions",
            HttpStatusCode.OK,
            $$"""{"value": [{{string.Join(", ", ids.Select(id => $$"""{"subscriptionId": "{{id}}", "displayName": "{{(id == Production ? "Production" : "Development")}}", "tenantId": "{{Tenant}}"}"""))}}]}""");

    private void Posture(string id, string? score, IEnumerable<string> assessments, IEnumerable<string> plans) =>
        Posture(id, score, $$"""{"value": [{{string.Join(", ", assessments)}}]}""", plans);

    private void Posture(string id, string? score, string assessments, IEnumerable<string> plans)
    {
        string at = $"/subscriptions/{id}/providers/Microsoft.Security";
        if (score is null)
        {
            network.AnswerWhen(request => request.RequestUri!.AbsolutePath == at + "/secureScores/ascScore", HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "None."}}""");
        }
        else
        {
            network.AnswerWhen(request => request.RequestUri!.AbsolutePath == at + "/secureScores/ascScore", HttpStatusCode.OK, score);
        }

        network.AnswerWhen(request => request.RequestUri!.AbsolutePath == at + "/secureScoreControls", HttpStatusCode.OK, """{"value": []}""");
        network.AnswerWhen(request => request.RequestUri!.AbsolutePath == at + "/assessments", HttpStatusCode.OK, assessments);
        network.AnswerWhen(request => request.RequestUri!.AbsolutePath == at + "/pricings", HttpStatusCode.OK, $$"""{"value": [{{string.Join(", ", plans)}}]}""");
    }

    private static string Score(double current, double max) =>
        $$"""{"properties": {"score": {"current": {{current.ToString(CultureInfo.InvariantCulture)}}, "max": {{max.ToString(CultureInfo.InvariantCulture)}}, "percentage": {{(current / max).ToString(CultureInfo.InvariantCulture)}}} } }""";

    private static string Assessment(string subscription, string resource, string name, string severity) =>
        $$"""{"id": "/subscriptions/{{subscription}}{{resource}}/providers/Microsoft.Security/assessments/a", "properties": {"displayName": "{{name}}", "status": {"code": "Unhealthy"}, "metadata": {"severity": "{{severity}}"} } }""";
}
