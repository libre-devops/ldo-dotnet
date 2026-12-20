using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.KeyVault;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class ExpiryStepTests : IDisposable
{
    private const string Apps = """
        {"value": [{"id": "o1", "appId": "11111111-1111-1111-1111-111111111111", "displayName": "Payroll",
          "passwordCredentials": [
            {"displayName": "Old", "hint": "Ab1", "keyId": "s1", "endDateTime": "2026-12-10T00:00:00Z"},
            {"displayName": "", "hint": "Kx9", "keyId": "s2", "endDateTime": "2026-12-25T00:00:00Z"},
            {"displayName": "Forever", "keyId": "s3"}],
          "keyCredentials": [{"displayName": "CN=payroll", "keyId": "k1", "endDateTime": "2027-06-01T00:00:00Z"}]}]}
        """;

    private const string Empty = """{"value": []}""";
    private const string Refused = """{"error": {"code": "Forbidden", "message": "Caller is not authorized to perform action on resource.", "innererror": {"code": "ForbiddenByRbac"}}}""";

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly AppCredentialReader apps;
    private readonly KeyVaultReader vaults;

    public ExpiryStepTests()
    {
        apps = new AppCredentialReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));
        vaults = new KeyVaultReader(address => new ApiClient(KeyVaultApi.Options(address, "ldo-dotnet/0.1.0", HttpLimits.Default), network, new FakeTokens(clock), clock), Cloud.Public);
    }

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task What_has_ended_or_ends_within_the_days_is_listed_soonest_first_and_needs_a_look()
    {
        network
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/v1.0/applications", HttpStatusCode.OK, Apps)
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/secrets", HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/secrets/db", "attributes": {"enabled": true, "exp": 1797724800}}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/certificates", HttpStatusCode.OK, """{"value": [{"id": "https://kv-app.vault.azure.net/certificates/web", "attributes": {"exp": 1803859200}}]}""")
            .AnswerWhen(request => request.RequestUri!.AbsolutePath == "/keys", HttpStatusCode.OK, """{"value": [{"kid": "https://kv-app.vault.azure.net/keys/off", "attributes": {"enabled": false, "exp": 1797552000}}]}""");
        ExpiryStep step = Step(["kv-app"], days: 30);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("3 expired or expiring within 30 days: 1 expired, 2 expiring.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Ends DaysLeft Kind Name Owner Source Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "2026-12-10T00:00:00Z -7 secret Old Payroll app-registration 11111111-1111-1111-1111-111111111111|" +
            "2026-12-20T00:00:00Z 3 secret db kv-app key-vault https://kv-app.vault.azure.net/secrets/db|" +
            "2026-12-25T00:00:00Z 8 secret Kx9 Payroll app-registration 11111111-1111-1111-1111-111111111111",
            string.Join('|', outcome.Table.Rows.Select(row => string.Join(' ', row))));
        Assert.IsEmpty(outcome.Facts);
        Assert.AreEqual((StepKind.Query, 30, false, "kv-app"), (step.Kind, step.Days, step.ServicePrincipals, string.Join(' ', step.Vaults)));
    }

    // Nothing named, nothing read: a profile with no vaults asks Key Vault nothing.
    [TestMethod]
    public async Task Nothing_ending_is_fine_and_the_enterprise_apps_are_read_when_asked()
    {
        network.Answer(HttpStatusCode.OK, Empty).Answer(HttpStatusCode.OK, """{"value": [{"id": "p1", "appId": "a", "displayName": "", "keyCredentials": [{"keyId": "saml", "endDateTime": "2026-12-20T00:00:00Z"}]}]}""");

        StepOutcome outcome = await Step([], days: 7, servicePrincipals: true).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("1 expired or expiring within 7 days: 0 expired, 1 expiring.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("certificate saml a enterprise-app", string.Join(' ', outcome.Table!.Rows.Single().Skip(2).Take(4)));
        Assert.AreEqual("/v1.0/applications /v1.0/servicePrincipals", string.Join(' ', network.Sent.Select(sent => sent.Url.AbsolutePath)));
    }

    [TestMethod]
    public async Task Nothing_within_the_days_says_so_and_needs_no_look()
    {
        network.Answer(HttpStatusCode.OK, Apps);

        StepOutcome outcome = await Step([], days: 1).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("1 expired or expiring within 1 day: 1 expired, 0 expiring.", outcome.Summary.ToString());

        network.Answer(HttpStatusCode.OK, Empty);
        StepOutcome none = await Step([], days: 1).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Nothing expired or expiring within 1 day.", false, false), (none.Summary.ToString(), none.NeedsAttention, none.Incomplete));
        Assert.IsEmpty(none.Table!.Rows);
        Assert.IsTrue(new StepCondition("expiry", StepTest.FoundNone).MetBy(none));
    }

    [TestMethod]
    public async Task A_vault_that_cannot_be_read_is_said_beside_the_rest_and_needs_a_look()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host == "graph.microsoft.com", HttpStatusCode.OK, Empty)
            .AnswerWhen(request => request.RequestUri!.Host == "kv-locked.vault.azure.net", HttpStatusCode.Forbidden, Refused);

        StepOutcome outcome = await Step(["kv-locked"], days: 30).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        StepFact failed = outcome.Facts.Single();
        Assert.AreEqual(("expiry.step.vault.failed.label", true), (failed.Label.Code, outcome.NeedsAttention));
        StringAssert.StartsWith(failed.Value, "kv-locked: ", StringComparison.Ordinal);
        Assert.AreEqual("expiry.step.part.none", outcome.Summary.Code);
        Assert.AreEqual("Nothing expired or expiring within 30 days in what was read. Couldn't read 1 key vault.", outcome.Summary.ToString());

        // The vault not read may hold what is about to expire: it never found none.
        Assert.IsTrue(outcome.Incomplete);
        Assert.IsFalse(new StepCondition("expiry", StepTest.FoundNone).MetBy(outcome));
    }

    // What was found is counted, and the vaults that could not be read beside it: a Jira record
    // carries the summary alone.
    [TestMethod]
    public async Task What_was_found_is_counted_beside_the_vaults_that_could_not_be_read()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host == "graph.microsoft.com", HttpStatusCode.OK, Apps)
            .AnswerWhen(request => request.RequestUri!.Host == "kv-locked.vault.azure.net", HttpStatusCode.Forbidden, Refused)
            .AnswerWhen(request => request.RequestUri!.Host == "kv-shut.vault.azure.net", HttpStatusCode.Forbidden, Refused);

        StepOutcome one = await Step(["kv-locked", "kv-shut"], days: 1).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("expiry.step.part.one", true, 2), (one.Summary.Code, one.NeedsAttention, one.Facts.Count));
        Assert.AreEqual("1 expired or expiring within 1 day: 1 expired, 0 expiring. Couldn't read 2 key vaults.", one.Summary.ToString());

        network
            .AnswerWhen(request => request.RequestUri!.Host == "graph.microsoft.com", HttpStatusCode.OK, Apps)
            .AnswerWhen(request => request.RequestUri!.Host == "kv-locked.vault.azure.net", HttpStatusCode.Forbidden, Refused);

        StepOutcome many = await Step(["kv-locked"], days: 30).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("expiry.step.part.many", true), (many.Summary.Code, many.NeedsAttention));
        Assert.AreEqual("2 expired or expiring within 30 days: 1 expired, 1 expiring. Couldn't read 1 key vault.", many.Summary.ToString());
    }

    [TestMethod]
    public async Task Apps_it_may_not_read_fail_the_step_with_what_reading_them_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");

        ApiException error = await Assert.ThrowsExactlyAsync<ApiException>(() => Step([], days: 30).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("app.credentials.hint.scope", error.Hint?.Code);
    }

    [TestMethod]
    public void Its_plan_says_how_far_ahead_what_it_reads_and_that_it_expects_nothing_ending()
    {
        Assert.AreEqual(
            "expires within 30 days, or already expired|apps app registration secrets and certificates|vaults kv-app, kv-hr|expected none (warning if any expired or expiring)",
            string.Join('|', Step(["kv-app", "kv-hr"], days: 30).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "expires within 1 day, or already expired|apps app registration and enterprise app secrets and certificates|vaults none configured in the profile",
            string.Join('|', Step([], days: 1, servicePrincipals: true).Plan.Take(3).Select(fact => $"{fact.Label} {fact.Value}")));
    }

    private ExpiryStep Step(IReadOnlyList<string> named, int days, bool servicePrincipals = false) =>
        new("expiry", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), apps, vaults, named, clock, [], days, servicePrincipals);
}
