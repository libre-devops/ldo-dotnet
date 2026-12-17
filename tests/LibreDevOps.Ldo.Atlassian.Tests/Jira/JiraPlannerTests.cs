using System.Net;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Testing.Http;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraPlannerTests : IDisposable
{
    private static readonly JiraIssue InReview = new("OPS-7", "s", "In Review", false, null, null);

    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void The_one_person_named_exactly_is_chosen_from_several()
    {
        JiraPerson[] found = [Person("Sam Patel", "sam.patel@contoso.example"), Person("Sam Patelson", null)];

        Assert.AreEqual("Sam Patel", JiraPlanner.Chosen(found, "sam patel", "SOC").Person?.DisplayName);
        Assert.AreEqual("Sam Patel", JiraPlanner.Chosen(found, " SAM.PATEL@contoso.example ", "SOC").Person?.DisplayName);
    }

    [TestMethod]
    public void The_only_one_found_is_chosen_and_an_account_that_cannot_sign_in_never_is()
    {
        JiraPerson gone = Person("Sam Gone", null) with { Active = false };

        Assert.AreEqual("Sam Patel", JiraPlanner.Chosen([Person("Sam Patel", null), gone], "sa", "SOC").Person?.DisplayName);
        (JiraPerson? person, Problem? problem) = JiraPlanner.Chosen([gone], "sam", "SOC");
        Assert.IsNull(person);
        Assert.AreEqual(("jira.person.none", "jira.person.none.hint"), (problem?.Code, problem?.HintCode));
        Assert.AreEqual("Nobody who can be given issues in SOC matches sam.", problem?.Text);
    }

    [TestMethod]
    public void Several_found_are_named_ten_at_most()
    {
        JiraPerson[] found = [.. Enumerable.Range(1, 12).Select(n => Person($"Sam {n:00}", null))];

        Problem? problem = JiraPlanner.Chosen(found, "sam", "SOC").Problem;

        Assert.AreEqual("12 people who can be given issues in SOC match sam.", problem?.Text);
        Assert.AreEqual("Give more of the name, or the email: Sam 01, Sam 02, Sam 03, Sam 04, Sam 05, Sam 06, Sam 07, Sam 08, Sam 09, Sam 10, and 2 more.", problem?.Hint);
        Assert.AreEqual("Give more of the name, or the email: Sam 01, Sam 02.", JiraPlanner.Chosen(found[..2], "sam", "SOC").Problem?.Hint);
    }

    [TestMethod]
    public void Two_people_with_the_same_name_exactly_are_still_two()
    {
        Problem? problem = JiraPlanner.Chosen([Person("Sam Patel", "a@contoso.example"), Person("Sam Patel", "b@contoso.example"), Person("Sam Patelson", null)], "Sam Patel", "SOC").Problem;

        Assert.AreEqual("2 people who can be given issues in SOC match Sam Patel.", problem?.Text);
    }

    [TestMethod]
    public void The_one_move_to_the_status_is_taken_whatever_the_case_of_its_letters()
    {
        JiraTransition approve = new("51", "Approve", "Done", []);

        Assert.AreEqual(approve, JiraPlanner.Move(InReview, "done", null, [new("21", "Start work", "In Progress", []), approve]).Move);
    }

    [TestMethod]
    public void Several_moves_to_the_status_ask_which_and_the_one_named_is_taken()
    {
        JiraTransition[] moves = [new("51", "Approve", "Done", []), new("61", "Resolve", "Done", ["Resolution"])];

        Problem? several = JiraPlanner.Move(InReview, "Done", null, moves).Problem;

        Assert.AreEqual("2 transitions take OPS-7 from In Review to Done.", several?.Text);
        Assert.AreEqual("Say which to take: Approve, Resolve.", several?.Hint);
        Assert.AreEqual("51", JiraPlanner.Move(InReview, "Done", "approve", moves).Move?.Id);
    }

    [TestMethod]
    public void A_move_whose_screen_needs_a_field_is_left_to_jira()
    {
        Problem? needs = JiraPlanner.Move(InReview, "Done", "Resolve", [new("61", "Resolve", "Done", ["Resolution", "Fix versions"])]).Problem;

        Assert.AreEqual("OPS-7: Resolve will not go without Resolution, Fix versions.", needs?.Text);
        Assert.AreEqual("jira.move.needs.hint", needs?.HintCode);
    }

    [TestMethod]
    public void No_move_to_the_status_names_where_it_can_go_or_that_it_can_go_nowhere()
    {
        Problem? none = JiraPlanner.Move(InReview, "Closed", null, [new("21", "Start work", "In Progress", [])]).Problem;
        Problem? notBy = JiraPlanner.Move(InReview, "In Progress", "Approve", [new("21", "Start work", "In Progress", [])]).Problem;
        Problem? nowhere = JiraPlanner.Move(InReview, "Done", null, []).Problem;

        Assert.AreEqual(("OPS-7 cannot go from In Review to Closed.", "From there it can go to: In Progress (by Start work)."), (none?.Text, none?.Hint));
        Assert.AreEqual("OPS-7 cannot go from In Review to In Progress by Approve.", notBy?.Text);
        Assert.AreEqual("jira.move.nowhere", nowhere?.HintCode);
    }

    [TestMethod]
    public async Task Rows_come_in_the_order_they_are_sent_each_keyed_by_the_issue_and_the_change()
    {
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-7"), HttpStatusCode.OK, """
            {"key":"OPS-7","fields":{"summary":"Printer","status":{"name":"In Review"},"project":{"key":"OPS"},"labels":["old","keep"],"assignee":{"accountId":"a1","displayName":"Ada"}}}
            """);
        network.AnswerWhen(Path("/rest/api/3/user/assignable/search"), HttpStatusCode.OK, """[{"accountId":"a2","displayName":"Sam Patel","active":true}]""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-7/transitions"), HttpStatusCode.OK, """{"transitions":[{"id":"51","name":"Approve","to":{"name":"Done"}},{"id":"9","name":"Hidden","to":{"name":"Done"},"isAvailable":false}]}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-7/comment"), HttpStatusCode.OK, """{"comments":[],"total":0}""");
        JiraAsk ask = new() { Assignee = " sam ", Status = "done", AddLabels = ["new", "keep"], RemoveLabels = ["old", "absent"], Comment = " Seen. \n\n Checked. " };

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["ops-7", "OPS-7 "], ask, CancellationToken.None);

        Assert.AreEqual("OPS-7 assignee|OPS-7 labels|OPS-7 status|OPS-7 comment", string.Join('|', plan.Rows.Select(row => row.Key)));
        Assert.IsTrue(plan.Rows.All(row => row.State == PlannedState.WillChange && row.Asked == "OPS-7" && row.Name == "OPS-7 Printer"));
        Assert.AreEqual(("a2", "Sam Patel"), (plan.Rows[0].AccountId, plan.Rows[0].AssigneeName));
        Assert.AreEqual(("new", "old"), (string.Join(',', plan.Rows[1].LabelsAdded), string.Join(',', plan.Rows[1].LabelsRemoved)));
        Assert.AreEqual("51", plan.Rows[2].Transition?.Id);
        Assert.AreEqual("Seen.\nChecked.", plan.Rows[3].Comment);
        Assert.Contains("project=OPS&query=sam&maxResults=50", network.Sent.Single(sent => sent.Url.AbsolutePath.EndsWith("/search", StringComparison.Ordinal)).Url.Query);
        Assert.AreEqual("?expand=transitions.fields", network.Sent.Single(sent => sent.Url.AbsolutePath.EndsWith("/transitions", StringComparison.Ordinal)).Url.Query);
    }

    [TestMethod]
    public async Task An_issue_already_as_asked_has_one_row_saying_so_and_only_what_was_needed_is_read()
    {
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-7"), HttpStatusCode.OK, """{"key":"OPS-7","fields":{"summary":"s","status":{"name":"Done"},"labels":["a"],"assignee":null}}""");

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-7"], new JiraAsk { Assignee = string.Empty, Status = "DONE", AddLabels = ["a"], RemoveLabels = ["b"] }, CancellationToken.None);

        JiraChange row = plan.Rows.Single();
        Assert.AreEqual(("OPS-7", PlannedState.AsAskedAlready, null), (row.Key, row.State, row.Kind));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task An_issue_goes_to_whoever_the_token_is_for_once_and_to_nobody_by_an_empty_account()
    {
        network.AnswerWhen(Path("/rest/api/3/myself"), HttpStatusCode.OK, """{"accountId":"me1","displayName":"Ada Fraser"}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1"), HttpStatusCode.OK, """{"key":"OPS-1","fields":{"summary":"s","status":{"name":"To Do"},"assignee":{"accountId":"other"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-2"), HttpStatusCode.OK, """{"key":"OPS-2","fields":{"summary":"s","status":{"name":"To Do"},"assignee":{"accountId":"me1"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-3"), HttpStatusCode.OK, """{"key":"OPS-3","fields":{"summary":"s","status":{"name":"To Do"},"assignee":{"accountId":"other"}}}""");

        Plan<JiraChange> mine = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-1", "OPS-2"], new JiraAsk { AssigneeIsMe = true }, CancellationToken.None);
        Plan<JiraChange> nobody = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-3"], new JiraAsk { Assignee = " " }, CancellationToken.None);

        Assert.AreEqual(("me1", "Ada Fraser"), (mine.Rows[0].AccountId, mine.Rows[0].AssigneeName));
        Assert.AreEqual(PlannedState.AsAskedAlready, mine.Rows[1].State);
        Assert.AreEqual((string.Empty, null, JiraChangeKind.Assignee), (nobody.Rows[0].AccountId, nobody.Rows[0].AssigneeName, nobody.Rows[0].Kind));
    }

    [TestMethod]
    public async Task Who_the_token_is_for_that_cannot_be_read_stops_every_issue()
    {
        // A refused token is asked for again once, then the refusal stands.
        network.AnswerWhen(Path("/rest/api/3/myself"), HttpStatusCode.Unauthorized, """{"errorMessages":["Client must be authenticated to access this resource."]}""");
        network.AnswerWhen(Path("/rest/api/3/myself"), HttpStatusCode.Unauthorized, """{"errorMessages":["Client must be authenticated to access this resource."]}""");

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-1", "OPS-2"], new JiraAsk { AssigneeIsMe = true }, CancellationToken.None);

        Assert.AreEqual("OPS-1 OPS-2", string.Join(' ', plan.Rows.Select(row => row.Key)));
        Assert.IsTrue(plan.Rows.All(row => row.State == PlannedState.CannotPlan && row.Problem?.Status == 401));
        Assert.AreEqual(PlanCheck.HasProblems, plan.Check(new Microsoft.Extensions.Time.Testing.FakeTimeProvider(plan.PlannedAt)));
    }

    [TestMethod]
    public async Task People_are_searched_once_a_project_and_a_project_with_nobody_stops_only_its_issues()
    {
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1"), HttpStatusCode.OK, """{"key":"OPS-1","fields":{"summary":"s","status":{"name":"To Do"},"project":{"key":"OPS"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-2"), HttpStatusCode.OK, """{"key":"OPS-2","fields":{"summary":"s","status":{"name":"To Do"},"project":{"key":"OPS"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/SOC-1"), HttpStatusCode.OK, """{"key":"SOC-1","fields":{"summary":"s","status":{"name":"To Do"},"project":{"key":"SOC"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/SOC-2"), HttpStatusCode.OK, """{"key":"SOC-2","fields":{"summary":"s","status":{"name":"To Do"},"project":{"key":"SOC"}}}""");
        network.AnswerWhen(request => request.RequestUri!.Query.Contains("project=OPS", StringComparison.Ordinal), HttpStatusCode.OK, """[{"accountId":"j1","displayName":"Jordan Lee"}]""");
        network.AnswerWhen(request => request.RequestUri!.Query.Contains("project=SOC", StringComparison.Ordinal), HttpStatusCode.OK, "[]");

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-1", "SOC-1", "OPS-2", "SOC-2"], new JiraAsk { Assignee = "jordan" }, CancellationToken.None);

        Assert.AreEqual("WillChange CannotPlan WillChange CannotPlan", string.Join(' ', plan.Rows.Select(row => row.State)));
        Assert.AreEqual("jira.person.none", plan.Rows[1].Problem?.Code);
        Assert.HasCount(2, network.Sent.Where(sent => sent.Url.AbsolutePath.EndsWith("/search", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task An_issue_that_cannot_be_read_or_moved_says_why_on_its_row()
    {
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-404"), HttpStatusCode.NotFound, """{"errorMessages":["Issue does not exist or you do not have permission to see it."]}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1"), HttpStatusCode.OK, """{"key":"OPS-1","fields":{"summary":"Printer","status":{"name":"To Do"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1/transitions"), HttpStatusCode.OK, """{"transitions":[]}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-2"), HttpStatusCode.OK, """{"key":"OPS-2","fields":{"summary":"s","status":{"name":"To Do"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-2/transitions"), HttpStatusCode.Forbidden, """{"errorMessages":["No."]}""");

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-404", "OPS-1", "OPS-2"], new JiraAsk { Status = "Done" }, CancellationToken.None);

        Assert.AreEqual((404, "OPS-404", "OPS-404"), (plan.Rows[0].Problem?.Status, plan.Rows[0].Name, plan.Rows[0].Issue.Key));
        Assert.AreEqual(("jira.move.nowhere", "OPS-1 Printer"), (plan.Rows[1].Problem?.HintCode, plan.Rows[1].Name));
        Assert.AreEqual(403, plan.Rows[2].Problem?.Status);
    }

    [TestMethod]
    public async Task A_comment_that_says_exactly_this_already_is_not_added_again()
    {
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1"), HttpStatusCode.OK, """{"key":"OPS-1","fields":{"summary":"s","status":{"name":"To Do"}}}""");
        network.AnswerWhen(Path("/rest/api/3/issue/OPS-1/comment"), HttpStatusCode.OK, """
            {"comments":[{"body":{"type":"doc","version":1,"content":[{"type":"paragraph","content":[{"type":"text","text":"Seen."}]}]}}],"total":1}
            """);

        Plan<JiraChange> plan = await Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-1"], new JiraAsk { Comment = "  Seen.  " }, CancellationToken.None);

        Assert.AreEqual(PlannedState.AsAskedAlready, plan.Rows.Single().State);
    }

    [TestMethod]
    public async Task An_ask_with_a_problem_is_never_planned() =>
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() => Sites.Session(network, Sites.WithToken()).Plans.PlanAsync(["OPS-1"], new JiraAsk(), CancellationToken.None));

    private static JiraPerson Person(string name, string? email) => new("id-" + name, name, email);

    private static Func<HttpRequestMessage, bool> Path(string path) => request => request.RequestUri!.AbsolutePath == path;
}
