using System.Net;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraSenderTests : IDisposable
{
    private static readonly JiraIssue Issue = new("OPS-7", "Printer", "In Review", false, null, null);

    private readonly FakeTransport network = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task Each_change_is_its_own_request_in_the_order_planned()
    {
        network.Answer(HttpStatusCode.NoContent).Answer(HttpStatusCode.NoContent).Answer(HttpStatusCode.NoContent).Answer(HttpStatusCode.Created, """{"id":"10500"}""");

        ChangeReport<JiraChange> report = await SendAsync(
            Row(JiraChangeKind.Assignee) with { AccountId = "a2", AssigneeName = "Sam Patel" },
            Row(JiraChangeKind.Labels) with { LabelsRemoved = ["old"], LabelsAdded = ["new", "two"] },
            Row(JiraChangeKind.Status) with { Transition = new JiraTransition("51", "Approve", "Done", []) },
            Row(JiraChangeKind.Comment) with { Comment = "Seen.\nChecked." });

        Assert.AreEqual("Changed Changed Changed Changed", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.AreEqual("10500", report.Rows[3].Outcome.ServiceStatus);
        Assert.AreEqual(
            "PUT /rest/api/3/issue/OPS-7/assignee|PUT /rest/api/3/issue/OPS-7|POST /rest/api/3/issue/OPS-7/transitions|POST /rest/api/3/issue/OPS-7/comment",
            string.Join('|', network.Sent.Select(sent => $"{sent.Method} {sent.Url.AbsolutePath}")));
        Assert.AreEqual("""{"accountId":"a2"}""", network.Sent[0].BodyText);
        Assert.AreEqual("""{"update":{"labels":[{"remove":"old"},{"add":"new"},{"add":"two"}]}}""", network.Sent[1].BodyText);
        Assert.AreEqual("""{"transition":{"id":"51"}}""", network.Sent[2].BodyText);
        Assert.Contains("\"text\":\"Checked.\"", network.Sent[3].BodyText!);
    }

    [TestMethod]
    public async Task Nobody_is_sent_as_an_empty_account()
    {
        network.Answer(HttpStatusCode.NoContent);

        _ = await SendAsync(Row(JiraChangeKind.Assignee) with { AccountId = string.Empty });

        Assert.AreEqual("""{"accountId":null}""", network.Sent.Single().BodyText);
    }

    [TestMethod]
    public async Task A_refusal_for_want_of_the_projects_permission_says_what_changing_takes_and_the_rest_are_not_tried()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to edit issues in this project."]}""");

        ChangeReport<JiraChange> report = await SendAsync(Row(JiraChangeKind.Labels) with { LabelsAdded = ["a"] }, Row(JiraChangeKind.Comment) with { Comment = "c" });

        Assert.AreEqual((ChangeResult.Failed, ChangeResult.NotAttempted), (report.Rows[0].Outcome.Result, report.Rows[1].Outcome.Result));
        Assert.AreEqual("jira.hint.write", report.Rows[0].Outcome.Problem?.HintCode);
        Assert.Contains("permission to edit issues", report.Rows[0].Outcome.Problem!.Text);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task Any_other_refusal_keeps_what_jira_said()
    {
        network.Answer(HttpStatusCode.BadRequest, """{"errorMessages":[],"errors":{"resolution":"Resolution is required."}}""");

        ChangeReport<JiraChange> report = await SendAsync(Row(JiraChangeKind.Status) with { Transition = new JiraTransition("61", "Resolve", "Done", []) });

        Assert.AreEqual((400, null), (report.Rows[0].Outcome.Problem?.Status, report.Rows[0].Outcome.Problem?.HintCode));
    }

    [TestMethod]
    public async Task A_comment_taken_whose_answer_was_lost_is_not_sent_again()
    {
        network.Answer(HttpStatusCode.Created, "not json");

        ChangeReport<JiraChange> report = await SendAsync(Row(JiraChangeKind.Comment) with { Comment = "c" });

        Assert.AreEqual(ChangeResult.AcceptedAnswerUnread, report.Rows[0].Outcome.Result);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_row_that_changes_nothing_or_lacks_what_it_sends_is_never_sent()
    {
        ChangeReport<JiraChange> report = await SendAsync(
            Row(JiraChangeKind.Status),
            Row(JiraChangeKind.Comment),
            Row(JiraChangeKind.Comment) with { Key = "x", Comment = "c", Kind = (JiraChangeKind)9 });
        ChangeReport<JiraChange> none = await SendAsync(Row(JiraChangeKind.Comment) with { Kind = null });

        Assert.AreEqual("Failed NotAttempted NotAttempted", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.AreEqual(ChangeResult.Failed, none.Rows[0].Outcome.Result);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public void A_row_s_key_names_the_issue_and_the_change()
    {
        Assert.AreEqual("OPS-7 assignee|OPS-7 labels|OPS-7 status|OPS-7 comment", string.Join('|', Enum.GetValues<JiraChangeKind>().Select(kind => JiraChange.KeyOf("OPS-7", kind))));
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => JiraChange.KeyOf("OPS-7", (JiraChangeKind)9));
    }

    private static JiraChange Row(JiraChangeKind kind) => new()
    {
        Key = JiraChange.KeyOf("OPS-7", kind),
        Name = "OPS-7 Printer",
        State = PlannedState.WillChange,
        Asked = "OPS-7",
        Issue = Issue,
        Kind = kind,
    };

    private Task<ChangeReport<JiraChange>> SendAsync(params JiraChange[] rows) =>
        ChangeRunner.RunAsync(new Plan<JiraChange>(rows, clock.GetUtcNow(), default).Confirm(clock), Sites.Session(network, Sites.WithToken()).Changes, new Progress<ChangeProgress>(), CancellationToken.None);
}
