using System.Net;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraCommentsTests : IDisposable
{
    private const string Said = /*lang=json,strict*/ """{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"Checked"}]},{"type":"paragraph","content":[{"type":"text","text":"All fine"}]}]}""";

    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void A_comment_is_its_lines_with_something_in_them_each_trimmed_and_may_hold_a_tab() =>
        Assert.AreEqual("Checked\nAll\tfine", JiraComments.Clean("  Checked \r\n\n All\tfine "));

    [TestMethod]
    public void An_empty_comment_or_one_with_control_characters_is_refused()
    {
        Assert.AreEqual("jira.comment.empty", Assert.ThrowsExactly<InputException>(() => JiraComments.Clean(" \n ")).Code);
        Assert.AreEqual("jira.comment.control", Assert.ThrowsExactly<InputException>(() => JiraComments.Clean("bell\u0007")).Code);
    }

    [TestMethod]
    public async Task Every_comment_is_read_a_page_at_a_time_oldest_first()
    {
        network
            .Answer(HttpStatusCode.OK, $$"""{"startAt":0,"maxResults":1,"total":2,"comments":[{"id":"1","body":{{Said}}}]}""")
            .Answer(HttpStatusCode.OK, """{"startAt":1,"maxResults":1,"total":2,"comments":[{"id":"2","body":{"type":"doc","version":1,"content":[]}}]}""");

        IReadOnlyList<string> comments = await Sites.Session(network, Sites.WithToken()).Jira.CommentsAsync("ops-7", CancellationToken.None);

        Assert.AreEqual("Checked\nAll fine|", string.Join('|', comments));
        Assert.AreEqual(
            "https://contoso.atlassian.net/rest/api/3/issue/OPS-7/comment?startAt=0&maxResults=100 https://contoso.atlassian.net/rest/api/3/issue/OPS-7/comment?startAt=1&maxResults=100",
            string.Join(' ', network.Sent.Select(sent => sent.Url.AbsoluteUri)));
    }

    [TestMethod]
    [DataRow("""{"comments":[{"id":"1"}]}""", DisplayName = "no total")]
    [DataRow("""{"total":5,"comments":[]}""", DisplayName = "an empty page")]
    public async Task Reading_stops_at_a_page_that_says_no_more(string page)
    {
        network.Answer(HttpStatusCode.OK, page);

        _ = await Sites.Session(network, Sites.WithToken()).Jira.CommentsAsync("OPS-7", CancellationToken.None);

        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_key_that_is_not_one_is_refused_before_anything_is_sent()
    {
        _ = await Assert.ThrowsExactlyAsync<InputException>(() => Sites.Session(network, Sites.WithToken()).Jira.CommentsAsync("OPS-7/../x", CancellationToken.None));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_comment_that_says_the_same_already_is_left_alone_and_any_other_will_be_added()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"1","body":{{Said}}}]}""");
        network.Answer(HttpStatusCode.OK, $$"""{"total":1,"comments":[{"id":"1","body":{{Said}}}]}""");

        Plan<JiraCommentChange> same = await session.Comments.PlanAsync("ops-7", " Checked \n\n All fine", CancellationToken.None);
        Plan<JiraCommentChange> other = await session.Comments.PlanAsync("OPS-7", "Checked\nOne finding", CancellationToken.None);

        Assert.AreEqual(("OPS-7", "OPS-7", PlannedState.AsAskedAlready, 0), (same.Rows[0].Key, same.Rows[0].Name, same.Rows[0].State, same.ToChange));
        Assert.AreEqual((PlannedState.WillChange, "Checked\nOne finding", 1), (other.Rows[0].State, other.Rows[0].Text, other.ToChange));
        Assert.AreEqual((1, 0), (same.Rows[0].Existing, other.Rows[0].Existing));
    }

    // A runbook adds its record every time it runs: planned to repeat, a comment that says the same
    // already will be added again, and the row counts the comments that say it.
    [TestMethod]
    public async Task Planned_to_repeat_a_comment_that_says_the_same_already_will_be_added_and_they_are_counted()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, $$"""{"total":3,"comments":[{"id":"1","body":{{Said}}}, {"id":"2","body":{"type":"doc","version":1,"content":[]} }, {"id":"3","body":{{Said}}}]}""");

        Plan<JiraCommentChange> again = await session.Comments.PlanAsync("OPS-7", "Checked\nAll fine", repeat: true, CancellationToken.None);

        Assert.AreEqual((PlannedState.WillChange, 2, 1), (again.Rows[0].State, again.Rows[0].Existing, again.ToChange));
    }

    [TestMethod]
    public async Task A_planned_comment_is_sent_once_as_a_document_and_gives_the_comments_id()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.Created, """{"id":"10042"}""");
        Plan<JiraCommentChange> plan = await session.Comments.PlanAsync("OPS-7", "Checked\nOne finding", CancellationToken.None);

        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual((ChangeResult.Changed, "10042"), (report.Rows[0].Outcome.Result, report.Rows[0].Outcome.ServiceStatus));
        SentRequest sent = network.Sent[1];
        Assert.AreEqual(("POST", "https://contoso.atlassian.net/rest/api/3/issue/OPS-7/comment"), (sent.Method, sent.Url.AbsoluteUri));
        Assert.AreEqual(
            """{"body":{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"Checked"}]},{"type":"paragraph","content":[{"type":"text","text":"One finding"}]}]}}""",
            sent.BodyText);
    }

    [TestMethod]
    public async Task A_refused_comment_fails_with_jiras_reason_and_one_with_no_answer_is_never_sent_again()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Answer(HttpStatusCode.BadRequest, """{"errorMessages":[],"errors":{"comment":"Comment body can not be empty!"}}""");
        network.Answer(HttpStatusCode.OK, """{"total":0,"comments":[]}""").Fail(HttpRequestError.SecureConnectionError);

        ChangeOutcome refused = await SendAsync(session, clock);
        ChangeOutcome unanswered = await SendAsync(session, clock);

        Assert.AreEqual((ChangeResult.Failed, 400), (refused.Result, refused.Problem?.Status));
        Assert.Contains("comment: Comment body can not be empty!", refused.Problem?.Text ?? string.Empty);
        Assert.AreEqual(ChangeResult.Failed, unanswered.Result);
        Assert.AreEqual(2, network.Sent.Count(sent => sent.Method == "POST"));
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task The_sender_takes_no_nulls()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());

        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => session.Comments.SendOneAsync(null!, null!));
    }

    private static async Task<ChangeOutcome> SendAsync(AtlassianSession session, TimeProvider clock)
    {
        Plan<JiraCommentChange> plan = await session.Comments.PlanAsync("OPS-7", "Checked", CancellationToken.None);
        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), CancellationToken.None);
        return report.Rows[0].Outcome;
    }
}
