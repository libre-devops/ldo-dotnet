using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Apis;

[TestClass]
public sealed class ApiCheckStepTests : IDisposable
{
    private static readonly HttpApi Cmdb = new("cmdb", "CMDB", new Uri("https://cmdb.contoso.example/api/"), ApiAuth.Basic, "svc-ldo");
    private static readonly HttpApi Tickets = new("tickets", "Tickets", new Uri("https://tickets.contoso.example/v2/"), ApiAuth.Bearer, null);
    private static readonly HttpApi Status = new("status", "Status", new Uri("https://status.contoso.example/"), ApiAuth.None, null);

    private readonly FakeTransport network = new();
    private readonly MemorySecretStore secrets = new();
    private readonly HttpApis apis;

    public ApiCheckStepTests() => apis = new HttpApis([Cmdb, Tickets, Status], network, secrets, new FakeTimeProvider(), "ldo-dotnet/0.7.0");

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task A_password_set_passes_and_sends_nothing()
    {
        secrets.Write(Cmdb.SecretName, "svc-ldo", "pa55-Word!demo");

        StepOutcome outcome = await Check(Cmdb).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("apis.check.password", "CMDB: password set."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.AreEqual("API: CMDB, https://cmdb.contoso.example/api/ | auth: basic, as svc-ldo", string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.IsEmpty(network.Sent);
        Assert.DoesNotContain("pa55", string.Join(' ', outcome.Facts.Select(fact => fact.Value)));
    }

    [TestMethod]
    public async Task A_token_set_passes_and_an_api_with_no_sign_in_needs_none()
    {
        secrets.Write(Tickets.SecretName, "tickets", "tok-0000-demo");

        StepOutcome token = await Check(Tickets).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);
        StepOutcome none = await Check(Status).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("apis.check.token", "apis.check.no.auth"), (token.Summary.Code, none.Summary.Code));
        Assert.AreEqual("auth: none", $"{none.Facts[1].Label}: {none.Facts[1].Value}");
    }

    [TestMethod]
    public async Task One_not_set_fails_saying_where_to_set_it()
    {
        AuthException password = await Assert.ThrowsExactlyAsync<AuthException>(() => Check(Cmdb).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));
        AuthException token = await Assert.ThrowsExactlyAsync<AuthException>(() => Check(Tickets).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("apis.no.password", "apis.no.secret.hint"), (password.Code, password.Hint?.Code));
        Assert.AreEqual("apis.no.token", token.Code);
    }

    [TestMethod]
    public void Its_plan_names_the_api_and_how_it_is_signed_in_to() =>
        Assert.AreEqual("bearer token", Check(Tickets).Plan[1].Value);

    private ApiCheckStep Check(HttpApi api) =>
        new("api-1", CoreTexts.Written.With(new TextValue("text", api.Name)), CoreTexts.Written.With(new TextValue("text", "Checks the API's sign-in.")), apis, api);
}
