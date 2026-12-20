using System.Net;
using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraNewIssuesTests : IDisposable
{
    private const string Project = /*lang=json,strict*/ """{"key":"SOC","id":"10000","issueTypes":[{"id":"1","name":"Task","subtask":false},{"id":"2","name":"Bug"},{"id":"5","name":"Sub-task","subtask":true}]}""";
    private const string NoneRaised = /*lang=json,strict*/ """{"issues":[],"isLast":true}""";
    private const string Me = /*lang=json,strict*/ """{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a1","displayName":"Avery Quinn"}""";
    private const string Created = /*lang=json,strict*/ """{"id":"20052","key":"SOC-1052"}""";

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    [DataRow("device-review", true)]
    [DataRow("SOC_2026", true)]
    [DataRow("two words", false)]
    [DataRow("", false)]
    [DataRow("tab\there", false)]
    public void A_label_is_one_word_with_no_spaces(string label, bool taken) =>
        Assert.AreEqual(taken, JiraNewIssues.IsLabel(label));

    [TestMethod]
    public void A_label_of_more_than_255_letters_is_not_one() =>
        Assert.IsFalse(JiraNewIssues.IsLabel(new string('a', 256)));

    [TestMethod]
    public void A_summary_is_one_line_cut_to_the_longest_jira_takes()
    {
        Assert.AreEqual("Look into a device (pc-01), 2026-12-16", JiraNewIssues.Summary("  Look into a device\r\n(pc-01),\t2026-12-16 "));
        Assert.HasCount(JiraNewIssues.LongestSummary, JiraNewIssues.Summary(new string('x', 300)));
    }

    [TestMethod]
    public async Task The_plan_reads_the_project_its_create_screen_and_what_the_app_raised_there_and_raises_one_when_none_has_the_summary()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);

        Plan<JiraIssueChange> plan = await Plan("task", ["device-review", "ldo-runbook", "device-review"]);

        JiraIssueChange row = plan.Rows[0];
        Assert.AreEqual((PlannedState.WillChange, "SOC", "SOC Daily, 2026-12-16", 1), (row.State, row.Name, row.Key, plan.ToChange));
        Assert.AreEqual(new JiraIssueType("1", "Task"), row.Type);
        Assert.AreEqual("ldo-runbook device-review", string.Join(' ', row.Labels));
        Assert.AreEqual("Found\nOne row", row.Text);
        Assert.AreEqual((null, null), (row.Priority, row.Assignee));
        Assert.AreEqual(
            "https://contoso.atlassian.net/rest/api/3/project/SOC https://contoso.atlassian.net/rest/api/3/issue/createmeta/SOC/issuetypes/1?startAt=0&maxResults=50 https://contoso.atlassian.net/rest/api/3/search/jql?jql=project%20%3D%20SOC%20AND%20labels%20%3D%20ldo-runbook%20ORDER%20BY%20created%20DESC&fields=summary%2Cstatus%2Cissuetype%2Cpriority%2Cassignee%2Creporter%2Ccreated%2Cupdated%2Clabels%2Cproject&maxResults=100",
            string.Join(' ', network.Sent.Select(sent => sent.Url.AbsoluteUri)));
    }

    [TestMethod]
    public async Task One_raised_with_the_same_summary_already_is_left_alone_and_named()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, """{"issues":[{"key":"SOC-1","fields":{"summary":"Daily, 2026-12-15"}},{"key":"SOC-2","fields":{"summary":"Daily, 2026-12-16"}}],"isLast":true}""");

        Plan<JiraIssueChange> plan = await Plan("Task", []);

        Assert.AreEqual((PlannedState.AsAskedAlready, "SOC-2", 0), (plan.Rows[0].State, plan.Rows[0].Name, plan.ToChange));
    }

    // Only if none is open: the search leaves out what is done, and a done issue it gives anyway is no reason to leave it.
    [TestMethod]
    public async Task Only_if_none_is_open_an_open_issue_with_the_summary_is_left_alone_and_a_done_one_is_not()
    {
        const string Open = /*lang=json,strict*/ """{"issues":[{"key":"SOC-3","fields":{"summary":"Daily","status":{"statusCategory":{"key":"indeterminate"}}}}],"isLast":true}""";
        const string Done = /*lang=json,strict*/ """{"issues":[{"key":"SOC-2","fields":{"summary":"Daily","status":{"statusCategory":{"key":"done"}}}}],"isLast":true}""";
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, Open);
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, Done);
        JiraNewIssue asked = new("SOC", "Task", "Daily", "Found", []) { Once = JiraOnce.WhileOpen };

        Plan<JiraIssueChange> open = await session.NewIssues.PlanAsync(asked, CancellationToken.None);
        Plan<JiraIssueChange> done = await session.NewIssues.PlanAsync(asked, CancellationToken.None);

        Assert.AreEqual((PlannedState.AsAskedAlready, "SOC-3"), (open.Rows[0].State, open.Rows[0].Name));
        Assert.AreEqual((PlannedState.WillChange, "SOC"), (done.Rows[0].State, done.Rows[0].Name));
        StringAssert.Contains(Uri.UnescapeDataString(network.Sent[2].Url.Query), "labels = ldo-runbook AND statusCategory != Done ORDER BY", StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task Once_a_day_a_done_issue_with_the_summary_is_left_alone_too()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, """{"issues":[{"key":"SOC-2","fields":{"summary":"Daily, 2026-12-16","status":{"statusCategory":{"key":"done"}}}}],"isLast":true}""");

        Plan<JiraIssueChange> plan = await Plan("Task", []);

        Assert.AreEqual((PlannedState.AsAskedAlready, "SOC-2"), (plan.Rows[0].State, plan.Rows[0].Name));
        Assert.DoesNotContain("statusCategory", Uri.UnescapeDataString(network.Sent[2].Url.Query), StringComparison.Ordinal);
    }

    // What the screen can't take is refused before the search, with what to do: each refusal of its own is JiraCreateScreen's.
    [TestMethod]
    public async Task An_issue_the_create_screen_cannot_take_is_refused_before_anything_else_is_read()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task);
        JiraNewIssue asked = new("SOC", "Task", "Daily", "Found", []) { Priority = "Urgent" };

        ConfigException refused = await Assert.ThrowsExactlyAsync<ConfigException>(() => Sites.Session(network, Sites.WithToken()).NewIssues.PlanAsync(asked, CancellationToken.None));

        Assert.AreEqual(("jira.raise.priority.missing", "jira.raise.priority.missing.hint"), (refused.Code, refused.Hint?.Code));
        Assert.Contains("Available priorities: High, Medium, Low.", refused.Message);
        Assert.HasCount(2, network.Sent);
    }

    // The priority is sent by its id, as the screen has it, whatever case it was written in.
    [TestMethod]
    public async Task A_priority_is_found_by_its_name_and_an_assignee_by_their_id()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);
        JiraNewIssue asked = new("SOC", "Task", "Daily", "Found", []) { Priority = " high ", Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a2", AssigneeName = "Sam Patel" };

        JiraIssueChange row = (await Sites.Session(network, Sites.WithToken()).NewIssues.PlanAsync(asked, CancellationToken.None)).Rows[0];

        Assert.AreEqual(new JiraFieldValue("2", "High"), row.Priority);
        Assert.AreEqual(new JiraAssignee("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel"), row.Assignee);
    }

    // Me is the account the token is for, read only when there is an issue to create.
    [TestMethod]
    public async Task Me_is_the_account_the_token_is_for_read_only_when_an_issue_is_to_be_created()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.OK, Me);
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, """{"issues":[{"key":"SOC-2","fields":{"summary":"Daily"}}],"isLast":true}""");
        JiraNewIssue asked = new("SOC", "Task", "Daily", "Found", []) { Assignee = JiraNewIssue.Myself };

        JiraIssueChange creating = (await session.NewIssues.PlanAsync(asked, CancellationToken.None)).Rows[0];
        JiraIssueChange there = (await session.NewIssues.PlanAsync(asked, CancellationToken.None)).Rows[0];

        Assert.AreEqual(new JiraAssignee("712020:aaaaaaaa-0000-0000-0000-0000000000a1", "Avery Quinn"), creating.Assignee);
        Assert.IsNull(there.Assignee);
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Url.AbsolutePath == "/rest/api/3/myself"));
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task A_kind_of_issue_the_project_does_not_have_is_refused_and_those_it_has_are_named()
    {
        network.Answer(HttpStatusCode.OK, Project);

        ConfigException refused = await Assert.ThrowsExactlyAsync<ConfigException>(() => Plan("Sub-task", []));

        Assert.AreEqual("jira.raise.no.type", refused.Code);
        Assert.Contains("Available issue types: Task, Bug.", refused.Message);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_project_a_summary_a_description_a_label_or_an_assignee_that_is_not_one_is_refused_before_anything_is_sent()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        JiraNewIssue daily = new("SOC", "Task", "Daily", "Found", []);

        Assert.AreEqual("jira.project.key.bad", (await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Project = "SOC/../x" }, CancellationToken.None))).Code);
        Assert.AreEqual("jira.raise.summary.empty", (await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Summary = " \t " }, CancellationToken.None))).Code);
        Assert.AreEqual("jira.comment.control", (await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Text = "Found\u0007" }, CancellationToken.None))).Code);
        Assert.AreEqual("jira.raise.label.bad", (await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Labels = ["two words"] }, CancellationToken.None))).Code);
        Assert.AreEqual("jira.raise.assignee.bad", (await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Assignee = "someone@contoso.example" }, CancellationToken.None))).Code);
        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_planned_issue_is_sent_once_with_its_fields_and_gives_its_key()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, Created);
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Bug", "Daily, 2026-12-16", "Found\nOne row", ["device-review"]), CancellationToken.None);

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual((ChangeResult.Changed, "SOC-1052"), (report.Rows[0].Outcome.Result, report.Rows[0].Outcome.ServiceStatus));
        SentRequest sent = network.Sent[3];
        Assert.AreEqual(("POST", "https://contoso.atlassian.net/rest/api/3/issue"), (sent.Method, sent.Url.AbsoluteUri));
        using JsonDocument body = JsonDocument.Parse(sent.BodyText!);
        JsonElement fields = body.RootElement.GetProperty("fields");
        Assert.AreEqual(
            ("SOC", "2", "Daily, 2026-12-16", "doc", "ldo-runbook device-review"),
            (fields.GetProperty("project").GetProperty("key").GetString(), fields.GetProperty("issuetype").GetProperty("id").GetString(), fields.GetProperty("summary").GetString(), fields.GetProperty("description").GetProperty("type").GetString(), string.Join(' ', fields.GetProperty("labels").EnumerateArray().Select(label => label.GetString()))));

        // What the step leaves to the project is not sent at all.
        Assert.IsFalse(fields.TryGetProperty("priority", out _));
        Assert.IsFalse(fields.TryGetProperty("assignee", out _));
    }

    // A priority goes by its id and a person by their account ID; nobody is a null assignee; no text, no description.
    [TestMethod]
    [DataRow("712020:aaaaaaaa-0000-0000-0000-0000000000a2", """{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a2"}""", DisplayName = "a person")]
    [DataRow(JiraNewIssue.Nobody, "null", DisplayName = "nobody")]
    public async Task The_body_sends_the_priority_by_its_id_the_assignee_and_no_description_when_there_is_none(string assignee, string sent)
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, Created);
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Task", "Daily", " \n ", []) { Priority = "Low", Assignee = assignee }, CancellationToken.None);

        _ = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);

        using JsonDocument body = JsonDocument.Parse(network.Sent.Single(request => request.Method == "POST").BodyText!);
        JsonElement fields = body.RootElement.GetProperty("fields");
        Assert.AreEqual("""{"id":"4"}""", fields.GetProperty("priority").GetRawText());
        Assert.AreEqual(sent, fields.GetProperty("assignee").GetRawText());
        Assert.IsFalse(fields.TryGetProperty("description", out _));
        Assert.AreEqual(string.Empty, plan.Rows[0].Text);
    }

    // A runbook's description, laid out with the results' heading and tables, is sent as it is, in
    // place of the text; one with nothing in it is no description, and one with a control character
    // is refused as a text with one is.
    [TestMethod]
    public async Task A_description_laid_out_as_a_document_is_sent_as_it_is_in_place_of_the_text()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        AdfDocument laidOut = new([new AdfHeading("Daily, 2026-12-16", 3), new AdfParagraph("Fixes: 1 row", 5), new AdfTable(["DeviceName", "Owner"], [["pc-01", string.Empty]])]);
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, Created);
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);
        JiraNewIssue daily = new("SOC", "Task", "Daily, 2026-12-16", "Ignored", []) { Description = laidOut };

        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(daily, CancellationToken.None);
        _ = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);
        Plan<JiraIssueChange> none = await session.NewIssues.PlanAsync(daily with { Description = AdfDocument.Empty }, CancellationToken.None);

        Assert.AreEqual(("Daily, 2026-12-16\nFixes: 1 row\nDeviceName\nOwner\npc-01", string.Empty), (plan.Rows[0].Text, none.Rows[0].Text));
        using JsonDocument body = JsonDocument.Parse(network.Sent.Single(request => request.Method == "POST").BodyText!);
        Assert.AreEqual(Encoding.UTF8.GetString(laidOut.Json().Span), body.RootElement.GetProperty("fields").GetProperty("description").GetRawText());
        InputException control = await Assert.ThrowsExactlyAsync<InputException>(() => session.NewIssues.PlanAsync(daily with { Description = new AdfDocument([new AdfParagraph("bell\u0007")]) }, CancellationToken.None));
        Assert.AreEqual("jira.comment.control", control.Code);
    }

    [TestMethod]
    public async Task A_refused_issue_fails_with_jiras_reason_and_one_with_no_answer_is_never_sent_again()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to create issues in this project."],"errors":{}}""");
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Fail(HttpRequestError.SecureConnectionError);

        ChangeOutcome refused = await SendAsync(session);
        ChangeOutcome unanswered = await SendAsync(session);

        Assert.AreEqual((ChangeResult.Failed, 403), (refused.Result, refused.Problem?.Status));
        Assert.Contains("You do not have permission to create issues in this project.", refused.Problem?.Text ?? string.Empty);
        Assert.AreEqual((ChangeResult.Failed, null), (unanswered.Result, unanswered.ServiceStatus));
        Assert.AreEqual(2, network.Sent.Count(sent => sent.Method == "POST"));
        Assert.AreEqual(0, network.Left);
    }

    [TestMethod]
    public async Task An_answer_with_no_key_gives_none()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, "{}");

        ChangeOutcome made = await SendAsync(session);

        Assert.AreEqual((ChangeResult.Changed, null), (made.Result, made.ServiceStatus));
    }

    [TestMethod]
    public async Task It_takes_no_nulls()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());

        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => session.NewIssues.SendOneAsync(null!, null!));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => session.NewIssues.PlanAsync(null!, CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => session.NewIssues.PlanAsync(new JiraNewIssue("SOC", null!, "Daily", "Found", []), CancellationToken.None));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Task", "Daily", "Found", null!), CancellationToken.None));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => JiraNewIssues.Summary(null!));
    }

    private Task<Plan<JiraIssueChange>> Plan(string type, IReadOnlyList<string> labels) =>
        Sites.Session(network, Sites.WithToken()).NewIssues.PlanAsync(new JiraNewIssue("soc", type, "Daily, 2026-12-16", " Found \n\n One row ", labels), CancellationToken.None);

    private async Task<ChangeOutcome> SendAsync(AtlassianSession session)
    {
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Task", "Daily", "Found", []), CancellationToken.None);
        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);
        return report.Rows[0].Outcome;
    }
}
