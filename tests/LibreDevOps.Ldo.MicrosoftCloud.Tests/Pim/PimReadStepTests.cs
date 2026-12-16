using System.Net;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimReadStepTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    public async Task Every_area_is_read_and_counted_and_nothing_is_changed()
    {
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        PimReadStep step = Step(sessions.For(DemoTenant.Profile));

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        // The made-up tenant: 14 roles, of which 12 can be activated and 5 are held now.
        Assert.AreEqual(("step.pim.read.all", "Read your roles in every area: 12 eligible, 5 active."), (outcome.Summary.Code, outcome.Summary.ToString()));
        Assert.AreEqual("Azure Entra Groups", string.Join(' ', outcome.Facts.Select(fact => fact.Label.ToString())));
        Assert.IsTrue(outcome.Facts.All(fact => fact.Value.EndsWith(" active", StringComparison.Ordinal)));
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
        Assert.AreEqual((StepKind.Elevate, "sign-in"), (step.Kind, string.Join(' ', step.DependsOn)));
        Assert.AreEqual("reads", step.Plan.Single().Label.ToString());
    }

    [TestMethod]
    public async Task An_area_that_cannot_be_read_fails_the_step_naming_every_such_area()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport network = new();
        for (int answer = 0; answer < 40; answer++)
        {
            _ = network.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges to complete the operation."}}""");
        }

        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(sessions.For(contoso)).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual("step.pim.read.missing", refused.Code);
        Assert.StartsWith("Azure, Entra, Groups could not be read: ", refused.Message);
        Assert.AreEqual(403, refused.Status);
    }

    private static PimReadStep Step(ProfileSession session) =>
        new("pim", Words("Read your PIM roles"), Words("Reads."), ["sign-in"], session);

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);
}
