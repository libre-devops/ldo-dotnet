using System.Net;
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
public sealed class ApprovalsStepTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));

    [TestMethod]
    public async Task Every_request_waiting_on_the_person_is_listed_newest_first_with_who_asked_and_needs_a_look()
    {
        using DemoNetwork network = new(clock, strict: true);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));
        ApprovalsStep step = Step(sessions.For(DemoTenant.Profile).Pim);

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("3 requests waiting on you to approve them.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Area Role Scope Who Reason Ticket Asked For Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "Azure Jordan Blake|Entra Sam Okafor|Groups Priya Natarajan",
            string.Join('|', outcome.Table.Rows.Select(row => $"{row[0]} {row[3]}").Order(StringComparer.Ordinal)));
        Assert.IsTrue(outcome.Table.Rows.Select(row => row[6]).SequenceEqual(outcome.Table.Rows.Select(row => row[6]).OrderDescending(StringComparer.Ordinal)), "Newest first.");
        Assert.IsEmpty(outcome.Facts);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
        Assert.AreEqual(StepKind.Query, step.Kind);
    }

    // Every area refused: nothing is waiting that it could see, and each area is said with why.
    [TestMethod]
    public async Task Nothing_waiting_says_so_and_each_area_it_could_not_read_is_said_beside_it_and_needs_a_look()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport network = new();
        for (int answer = 0; answer < 12; answer++)
        {
            _ = network.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        }

        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        StepOutcome outcome = await Step(sessions.For(contoso).Pim).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No requests waiting on you.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.IsTrue(outcome.Facts.All(fact => fact.Label.Code == "approvals.step.failed.label"));
        Assert.AreEqual("Azure Entra Groups", string.Join(' ', outcome.Facts.Select(fact => fact.Value[..fact.Value.IndexOf(':', StringComparison.Ordinal)])));
        Assert.IsEmpty(outcome.Table!.Rows);
    }

    [TestMethod]
    public void Its_plan_says_what_it_reads_and_that_it_expects_nothing_waiting()
    {
        using FakeTransport network = new();
        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        Assert.AreEqual(
            "reads the PIM requests waiting on you to approve them, in Azure, Entra and groups|expects none: any request waiting needs a look",
            string.Join('|', Step(sessions.For(DemoTenant.Profile).Pim).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    private static ApprovalsStep Step(PimReader reader) =>
        new("approvals", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, []);
}
