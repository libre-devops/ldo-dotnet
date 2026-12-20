using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Http;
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

        Assert.AreEqual(("3 requests pending your approval.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Area Role Scope Who Reason Ticket Asked For Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "Azure Jordan Blake|Entra Sam Okafor|Groups Priya Natarajan",
            string.Join('|', outcome.Table.Rows.Select(row => $"{row[0]} {row[3]}").Order(StringComparer.Ordinal)));
        Assert.IsTrue(outcome.Table.Rows.Select(row => row[6]).SequenceEqual(outcome.Table.Rows.Select(row => row[6]).OrderDescending(StringComparer.Ordinal)), "Newest first.");
        Assert.IsEmpty(outcome.Facts);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
        Assert.AreEqual(StepKind.Query, step.Kind);
    }

    // Every area read: the summary is the count alone.
    [TestMethod]
    [DataRow(true, "approvals.step.none", "No requests pending your approval.", false, DisplayName = "none waiting")]
    [DataRow(false, "approvals.step.found.one", "1 request pending your approval.", true, DisplayName = "one waiting")]
    public async Task A_whole_read_says_how_many_are_waiting_and_no_more(bool azureWithdrawn, string code, string said, bool look)
    {
        using DemoNetwork network = new(clock, strict: true);
        network.Approvals.Withdraw(DemoApprovals.EntraAsker);
        network.Approvals.Withdraw(DemoApprovals.GroupAsker);
        if (azureWithdrawn)
        {
            network.Approvals.Withdraw(DemoApprovals.AzureAsker);
        }

        using ProfileSessions sessions = new(DemoTenant.Parts(clock, network));

        StepOutcome outcome = await Step(sessions.For(DemoTenant.Profile).Pim).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((code, said, look, false), (outcome.Summary.Code, outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Incomplete));
        Assert.IsEmpty(outcome.Facts);
    }

    // Every area refused: the summary says nothing could be read, and each area is said with why.
    [TestMethod]
    public async Task No_area_read_says_so_and_each_area_it_could_not_read_is_said_beside_it_and_needs_a_look()
    {
        TenantProfile contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
        using FakeTransport network = new();
        for (int answer = 0; answer < 12; answer++)
        {
            _ = network.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"Authorization_RequestDenied","message":"Insufficient privileges."}}""");
        }

        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        StepOutcome outcome = await Step(sessions.For(contoso).Pim).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("approvals.step.unread", true, true), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Incomplete));
        Assert.AreEqual("Couldn't read requests pending your approval in Azure roles, Entra roles and PIM for Groups.", outcome.Summary.ToString());
        Assert.IsTrue(outcome.Facts.All(fact => fact.Label.Code == "approvals.step.failed.label"));
        Assert.AreEqual("Azure Entra Groups", string.Join(' ', outcome.Facts.Select(fact => fact.Value[..fact.Value.IndexOf(':', StringComparison.Ordinal)])));
        Assert.IsEmpty(outcome.Table!.Rows);
    }

    // Azure refused and nothing waiting elsewhere: a Jira record carries the summary alone, so it
    // must not read as a clean check.
    [TestMethod]
    public async Task Nothing_waiting_where_it_could_read_names_where_it_looked_and_what_it_could_not_read()
    {
        using DemoNetwork demo = new(clock, strict: true);
        demo.Approvals.Withdraw(DemoApprovals.EntraAsker);
        demo.Approvals.Withdraw(DemoApprovals.GroupAsker);
        using Refused network = new(demo, "management.azure.com");
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, demo) with { Transport = network });

        StepOutcome outcome = await Step(sessions.For(DemoTenant.Profile).Pim).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("approvals.step.part.none", true, true), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Incomplete));
        Assert.AreEqual("No requests pending your approval in Entra roles and PIM for Groups. Couldn't read Azure roles.", outcome.Summary.ToString());
        StringAssert.StartsWith(outcome.Facts.Single().Value, "Azure: ", StringComparison.Ordinal);
        Assert.IsEmpty(outcome.Table!.Rows);

        // An all clear that runs only if none are waiting does not run: Azure may hold some.
        Assert.IsFalse(new StepCondition("approvals", StepTest.FoundNone).MetBy(outcome));
    }

    [TestMethod]
    [DataRow("management.azure.com", "approvals.step.part.many", "2 requests pending your approval in Entra roles and PIM for Groups. Couldn't read Azure roles.", 2, DisplayName = "Azure refused")]
    [DataRow("graph.microsoft.com", "approvals.step.part.one", "1 request pending your approval in Azure roles. Couldn't read Entra roles and PIM for Groups.", 1, DisplayName = "Entra and groups refused")]
    public async Task Requests_waiting_where_it_could_read_are_counted_beside_what_it_could_not_read(string refused, string code, string said, int rows)
    {
        using DemoNetwork demo = new(clock, strict: true);
        using Refused network = new(demo, refused);
        using ProfileSessions sessions = new(DemoTenant.Parts(clock, demo) with { Transport = network });

        StepOutcome outcome = await Step(sessions.For(DemoTenant.Profile).Pim).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((code, true, rows), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Table!.Rows.Count));
        Assert.AreEqual(said, outcome.Summary.ToString());
    }

    [TestMethod]
    public void Its_plan_says_what_it_reads_and_that_it_expects_nothing_waiting()
    {
        using FakeTransport network = new();
        using ProfileSessions sessions = new(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

        Assert.AreEqual(
            "reads PIM requests pending your approval in Azure, Entra and groups|expected none (warning if any pending)",
            string.Join('|', Step(sessions.For(DemoTenant.Profile).Pim).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    private static ApprovalsStep Step(PimReader reader) =>
        new("approvals", CoreTexts.Written.With(new TextValue("text", "Q")), CoreTexts.Written.With(new TextValue("text", "P")), reader, []);

    // The made-up tenant, with one host refusing every request as it does a sign-in without access.
    private sealed class Refused(DemoNetwork demo, string host) : ITransportSource, IDisposable
    {
        private readonly HttpMessageInvoker invoker = new(new Handler(demo, host));

        public HttpMessageInvoker GetInvoker() => invoker;

        public void Dispose() => invoker.Dispose();

        private sealed class Handler(DemoNetwork demo, string host) : HttpMessageHandler
        {
#pragma warning disable CA2000 // A handler hands its response to the caller, which disposes it.
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                request.RequestUri?.Host == host
                    ? Task.FromResult(Refusal(request))
                    : demo.GetInvoker().SendAsync(request, cancellationToken);
#pragma warning restore CA2000

            private static HttpResponseMessage Refusal(HttpRequestMessage request) => new(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("""{"error":{"code":"AuthorizationFailed","message":"The client does not have authorization to perform this action."}}""", Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
