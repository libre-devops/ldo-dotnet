using System.Net;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentSenderTests : IDisposable
{
    private static readonly Incident Read = new("7", "Spray", "high", "active", null, null, string.Empty, "unknown", "unknown", null, [], []);
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ApiClient graph;

    public IncidentSenderTests() =>
        graph = new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void The_patch_holds_only_what_changes_in_graphs_order_and_nobody_is_null()
    {
        IncidentChange change = IncidentPlanner.Plan(Read with { AssignedTo = "x" }, new IncidentAsk { Owner = string.Empty, Status = "resolved", Classification = "falsePositive", Determination = "notMalicious", ResolvingComment = "Fine.", AddTags = ["A"] }).Single();

        Assert.AreEqual(
            """{"assignedTo":null,"status":"resolved","classification":"falsePositive","determination":"notMalicious","resolvingComment":"Fine.","customTags":["A"]}""",
            System.Text.Encoding.UTF8.GetString(IncidentSender.Body(change).Span));
    }

    [TestMethod]
    public async Task It_patches_then_adds_the_comment_each_sent_once()
    {
        network.Answer(HttpStatusCode.OK, """{"id": "7"}""");
        network.Answer(HttpStatusCode.OK, """{"value": [{"comment": "Mine."}]}""");
        Plan<IncidentChange> plan = new(IncidentPlanner.Plan(Read, new IncidentAsk { Status = "inProgress", Comment = "Mine." }), clock.GetUtcNow(), default);

        ChangeReport<IncidentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), new IncidentSender(graph), new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual("Changed Changed", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.AreEqual("PATCH /v1.0/security/incidents/7|POST /v1.0/security/incidents/7/comments", string.Join('|', network.Sent.Select(sent => $"{sent.Method} {sent.Url.AbsolutePath}")));
        Assert.AreEqual("""{"status":"inProgress"}""", network.Sent[0].BodyText);
        Assert.AreEqual("""{"@odata.type":"microsoft.graph.security.alertComment","comment":"Mine."}""", network.Sent[1].BodyText);
    }

    [TestMethod]
    public async Task A_refused_change_leaves_its_comment_unsent_and_says_which_permission()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "No."}}""");
        Plan<IncidentChange> plan = new(IncidentPlanner.Plan(Read, new IncidentAsk { Status = "inProgress", Comment = "Both." }), clock.GetUtcNow(), default);

        ChangeReport<IncidentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), new IncidentSender(graph), new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual("PATCH", string.Join(' ', network.Sent.Select(sent => sent.Method)));
        Assert.AreEqual("Failed NotAttempted", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.AreEqual("incident.hint.write", report.Rows[0].Outcome.Problem!.HintCode);
    }

    [TestMethod]
    public async Task On_a_profile_with_browser_sign_in_a_refused_change_names_what_its_app_registration_needs()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "No."}}""");
        Plan<IncidentChange> plan = new(IncidentPlanner.Plan(Read, new IncidentAsk { Status = "inProgress" }), clock.GetUtcNow(), default);

        ChangeReport<IncidentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), new IncidentSender(graph, SignInMethod.Interactive), new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual("incident.hint.write.app", report.Rows[0].Outcome.Problem!.HintCode);
        Assert.Contains("SecurityIncident.ReadWrite.All", report.Rows[0].Outcome.Problem!.Hint ?? string.Empty);
    }

    [TestMethod]
    public async Task A_row_that_changes_nothing_is_never_sent() =>
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => new IncidentSender(graph).SendOneAsync(IncidentPlanner.Plan(Read, new IncidentAsk { Status = "active" }).Single(), null!));
}
