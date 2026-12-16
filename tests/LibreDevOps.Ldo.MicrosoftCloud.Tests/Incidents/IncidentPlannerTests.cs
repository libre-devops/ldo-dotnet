using System.Net;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Incidents;

[TestClass]
public sealed class IncidentPlannerTests : IDisposable
{
    private const string Found = """{"id": "7", "title": "Spray", "severity": "high", "status": "active", "assignedTo": "", "comments": [], "customTags": []}""";
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly IncidentPlanner planner;

    private static readonly Incident Read = new("7", "Spray", "high", "active", null, null, "Avery.Quinn@contoso.example", "unknown", "unknown", null, ["BEC", "Defender Experts"], [])
    {
        CustomTags = ["BEC"],
        Comments = ["Looking."],
    };

    public IncidentPlannerTests()
    {
        ApiClient graph = new(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock);
        planner = new IncidentPlanner(new IncidentReader(graph), graph, clock);
    }

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Me_is_read_once_and_each_incident_is_read_once_before_anything_is_planned()
    {
        network.Answer(HttpStatusCode.OK, """{"userPrincipalName": "avery@contoso.example"}""");
        network.Answer(HttpStatusCode.OK, Found);
        network.Answer(HttpStatusCode.NotFound, """{"error": {"code": "NotFound", "message": "No."}}""");

        Plan<IncidentChange> plan = await planner.PlanAsync(["7", " 7 ", "8"], new IncidentAsk { OwnerIsMe = true }, CancellationToken.None);

        Assert.AreEqual("/v1.0/me /v1.0/security/incidents/7 /v1.0/security/incidents/8", string.Join(' ', network.Sent.Select(sent => sent.Url.AbsolutePath)));
        Assert.AreEqual("7 WillChange avery@contoso.example|8 CannotPlan ", string.Join('|', plan.Rows.Select(row => $"{row.Key} {row.State} {row.Owner}")));
        Assert.AreEqual(PlanCheck.HasProblems, plan.Check(clock));
    }

    [TestMethod]
    [DataRow(HttpStatusCode.NotFound, "{}", "incident.no.me")]
    [DataRow(HttpStatusCode.OK, "{}", "incident.no.me")]
    [DataRow(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "No."}}""", "http.refused")]
    public async Task An_app_sign_in_is_nobody_to_give_an_incident_to_and_nothing_is_read(HttpStatusCode status, string body, string code)
    {
        network.Answer(status, body);

        Plan<IncidentChange> plan = await planner.PlanAsync(["7", "8"], new IncidentAsk { OwnerIsMe = true }, CancellationToken.None);

        Assert.AreEqual("CannotPlan CannotPlan", string.Join(' ', plan.Rows.Select(row => row.State)));
        Assert.StartsWith(code, plan.Rows[0].Problem!.Code);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task An_ask_with_a_problem_is_never_planned() =>
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => planner.PlanAsync(["7"], new IncidentAsk(), CancellationToken.None));

    [TestMethod]
    public void Only_what_differs_is_planned_and_an_incident_already_as_asked_is_left_alone()
    {
        IncidentChange same = IncidentPlanner.Plan(Read, new IncidentAsk { Owner = "avery.quinn@contoso.example", Status = "active", AddTags = ["bec"], Comment = " Looking. " }).Single();
        IReadOnlyList<IncidentChange> rows = IncidentPlanner.Plan(Read, new IncidentAsk { Owner = string.Empty, Status = "resolved", ResolvingComment = " Spray blocked. ", AddTags = ["Spray"], RemoveTags = ["BEC"], Comment = "Closing." });
        IncidentChange some = rows[0];

        Assert.AreEqual((PlannedState.AsAskedAlready, false, false), (same.State, same.ChangesFields, same.IsComment));
        Assert.AreEqual("7 WillChange False|7 comment WillChange True", string.Join('|', rows.Select(row => $"{row.Key} {row.State} {row.IsComment}")));
        Assert.AreEqual(("7 Spray", "7 Spray"), (some.Name, rows[1].Name));
        Assert.AreEqual((string.Empty, "resolved", "Spray blocked.", "Spray", "Closing."), (some.Owner, some.Status, some.ResolvingComment, string.Join(',', some.Tags!), rows[1].Comment));
        Assert.IsNull(some.Classification);
        Assert.IsFalse(rows[1].ChangesFields);
    }

    [TestMethod]
    [DataRow("truePositive", "malware", "truePositive", "malware")]
    [DataRow("unknown", null, null, null)]
    [DataRow("unknown", "unknown", null, null)]
    public void A_classification_is_sent_with_its_determination_when_either_differs(string classification, string? determination, string? sentClassification, string? sentDetermination)
    {
        IncidentChange row = IncidentPlanner.Plan(Read with { Classification = string.Empty }, new IncidentAsk { Classification = classification, Determination = determination }).Single();

        Assert.AreEqual((sentClassification, sentDetermination), (row.Classification, row.Determination));
    }

    [TestMethod]
    public void A_new_determination_under_the_same_classification_sends_both()
    {
        IncidentChange row = IncidentPlanner.Plan(Read with { Classification = "truePositive", Determination = "malware" }, new IncidentAsk { Classification = "truePositive", Determination = "phishing" }).Single();

        Assert.AreEqual(("truePositive", "phishing"), (row.Classification, row.Determination));
    }

    [TestMethod]
    public void A_merged_incident_is_left_alone_saying_which_one_to_change()
    {
        IncidentChange row = IncidentPlanner.Plan(Read with { Status = "redirected", RedirectedTo = "9" }, new IncidentAsk { Comment = "Hello." }).Single();

        Assert.AreEqual((PlannedState.LeftAlone, "Incident 7 was merged into 9: change that one instead."), (row.State, row.Problem?.Text));
    }

    [TestMethod]
    public void Tags_taken_away_that_it_does_not_have_change_nothing()
    {
        IncidentChange row = IncidentPlanner.Plan(Read, new IncidentAsk { RemoveTags = ["Nope"] }).Single();

        Assert.AreEqual((PlannedState.AsAskedAlready, null), (row.State, row.Tags));
    }
}
