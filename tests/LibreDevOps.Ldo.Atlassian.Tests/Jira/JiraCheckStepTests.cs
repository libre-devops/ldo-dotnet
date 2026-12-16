using System.Net;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraCheckStepTests : IDisposable
{
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_token_the_site_takes_says_who_it_reads_as_and_only_reads()
    {
        _ = network.Answer(HttpStatusCode.OK, """{"accountId":"x","displayName":"Ada Fraser","emailAddress":"a.fraser@contoso.example"}""");
        JiraCheckStep step = Step(Sites.WithToken());

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("contoso.atlassian.net takes the token kept, as Ada Fraser.", outcome.Summary.ToString());
        Assert.AreEqual("as=Ada Fraser", string.Join(' ', outcome.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual(("GET", StepKind.Record, "site=contoso.atlassian.net"), (network.Sent.Single().Method, step.Kind, string.Join(' ', step.Plan.Select(fact => $"{fact.Label}={fact.Value}"))));
    }

    [TestMethod]
    public async Task No_token_kept_fails_without_asking_the_site()
    {
        AuthException missing = await Assert.ThrowsExactlyAsync<AuthException>(() => Step(new MemorySecretStore()).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("No Jira token is kept for contoso.atlassian.net.", "Give one on the Jira page, then run again from this step."), (missing.Message, missing.Hint?.ToString()));
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_token_the_site_refuses_fails_saying_why()
    {
        const string Refusal = """{"errorMessages":["Client must be authenticated to access this resource."]}""";
        _ = network.Answer(HttpStatusCode.Unauthorized, Refusal).Answer(HttpStatusCode.Unauthorized, Refusal);

        AuthException refused = await Assert.ThrowsExactlyAsync<AuthException>(() => Step(Sites.WithToken()).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("step.jira.not.checked", refused.Code);
        Assert.Contains("Client must be authenticated", refused.Message);
    }

    private JiraCheckStep Step(ISecretStore secrets) => new("jira", Words("Check the Jira token"), Words("Checks."), [], Sites.Session(network, secrets));

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);
}
