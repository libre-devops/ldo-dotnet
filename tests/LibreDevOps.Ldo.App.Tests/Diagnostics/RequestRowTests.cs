using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.App.Tests.Diagnostics;

[TestClass]
public sealed class RequestRowTests
{
    private static readonly HttpExchange Answered = new()
    {
        Api = "graph",
        Method = "GET",
        Url = new Uri("https://graph.microsoft.com/v1.0/me?$select=id"),
        Send = 1,
        SentOnce = false,
        At = new DateTimeOffset(2026, 12, 16, 9, 30, 5, TimeSpan.FromHours(1)),
        Took = TimeSpan.FromMilliseconds(123.6),
        Status = 200,
        RequestId = "rid-1",
    };

    [TestMethod]
    public void An_answered_read_shows_its_time_in_utc_its_status_and_how_long_it_took()
    {
        RequestRow row = new(new RecordedExchange(Answered, []));

        Assert.AreEqual(("08:30:05", "GET", "graph.microsoft.com/v1.0/me?$select=id", "200", "124 ms"), (row.TimeText, row.Method, row.ShortAddress, row.StatusText, row.TookText));
        Assert.AreEqual((false, string.Empty, true, "rid-1", false, string.Empty), (row.Failed, row.AttemptText, row.HasRequestId, row.RequestId, row.HasBody, row.BodyText));
        Assert.AreEqual("Sent on its own, not from a runbook or a run of changes.", row.ReachedByText);
    }

    [TestMethod]
    public void Its_time_is_shown_in_the_zone_chosen_for_times() =>
        Assert.AreEqual("10:30:05", new RequestRow(new RecordedExchange(Answered, []), TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead")).TimeText);

    [TestMethod]
    public void A_request_that_waited_its_turn_says_how_long_and_a_moments_wait_is_not_mentioned()
    {
        RequestRow waited = new(new RecordedExchange(Answered with { Waited = TimeSpan.FromSeconds(12.34), Send = 2 }, []));
        RequestRow moment = new(new RecordedExchange(Answered with { Waited = TimeSpan.FromSeconds(0.4) }, []));

        Assert.AreEqual("attempt 2, waited 12.3 s for the service's limits", waited.AttemptText);
        Assert.AreEqual(string.Empty, moment.AttemptText);
    }

    [TestMethod]
    public void A_change_with_no_answer_says_why_which_attempt_it_was_and_how_it_was_reached()
    {
        HttpExchange change = Answered with { Method = "POST", Status = null, Failure = "timeout", Send = 2, SentOnce = true, RequestId = null, RequestJson = "{}", RequestJsonCut = true };
        SpanStep run = new("windows-11-daily-checks", new CodeSite("LibreDevOps.Ldo.Core.Runbooks.RunbookRunner.RunAsync", "src/LibreDevOps.Ldo.Core/Runbooks/RunbookRunner.cs", 45));

        RequestRow row = new(new RecordedExchange(change, [run, run with { Name = "jira" }]));

        Assert.AreEqual(("no answer: timeout", true, "attempt 2, sent once only"), (row.StatusText, row.Failed, row.AttemptText));
        Assert.AreEqual((false, true, "{}", true), (row.HasRequestId, row.HasBody, row.BodyText, row.BodyCut));
        Assert.AreEqual(
            "windows-11-daily-checks: LibreDevOps.Ldo.Core.Runbooks.RunbookRunner.RunAsync, src/LibreDevOps.Ldo.Core/Runbooks/RunbookRunner.cs line 45\njira: LibreDevOps.Ldo.Core.Runbooks.RunbookRunner.RunAsync, src/LibreDevOps.Ldo.Core/Runbooks/RunbookRunner.cs line 45",
            row.ReachedByText);
    }

    [TestMethod]
    public void It_takes_no_null() =>
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new RequestRow(null!));
}
