using System.Net;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Network;

[TestClass]
public sealed class NetworkStepTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ProfileSessions sessions;

    public NetworkStepTests() =>
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test", Proxy = new WebProxy() });

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public void It_says_the_cloud_and_the_services_it_will_try_and_is_a_network_step()
    {
        NetworkStep step = Step();

        Assert.AreEqual((StepKind.Network, "network"), (step.Kind, step.Id));
        Assert.AreEqual(
            "Cloud=Azure public cloud|Services=Entra ID sign-in, Microsoft Graph, Azure Resource Manager, Defender for Endpoint",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    [TestMethod]
    public async Task Every_service_reached_is_a_quiet_table_without_a_token_sent()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host != "api.securitycenter.microsoft.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host != "api.securitycenter.microsoft.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host != "api.securitycenter.microsoft.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host == "api.securitycenter.microsoft.com", HttpStatusCode.Unauthorized);

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("Reached all 4 services.", false, 0), (outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Facts.Count));
        Assert.AreEqual("Service Via Result Detail", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("Defender for Endpoint|direct|reached|HTTP 401 in 0.00 s (401 without a token is the answer expected)", string.Join('|', outcome.Table.Rows[3]));
        Assert.AreEqual("Microsoft Graph|direct|reached|HTTP 200 in 0.00 s", string.Join('|', outcome.Table.Rows[1]));
        Assert.IsTrue(network.Sent.All(sent => sent.Authorization is null));
    }

    [TestMethod]
    public async Task A_service_not_reached_needs_a_look_and_says_what_to_try_while_the_rest_are_said_too()
    {
        network
            .AnswerWhen(request => request.RequestUri!.Host == "login.microsoftonline.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host == "management.azure.com", HttpStatusCode.OK)
            .AnswerWhen(request => request.RequestUri!.Host == "api.securitycenter.microsoft.com", HttpStatusCode.Unauthorized)
            .AnswerWhen(request => request.RequestUri!.Host == "graph.microsoft.com", HttpStatusCode.Forbidden);

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("3 of 4 services reached: each one not reached says what to try.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Microsoft Graph: Something between answered in its place: a proxy or a firewall may be blocking Microsoft Graph.", string.Join('|', outcome.Facts.Select(fact => $"{fact.Label}: {fact.Value}")));
        Assert.AreEqual("not reached", outcome.Table!.Rows[1][2]);
    }

    private NetworkStep Step() => new("network", new TextEntry("test.network", "Try the way out").With(), new TextEntry("test.network.purpose", "p").With(), [], sessions.For(Contoso));
}
