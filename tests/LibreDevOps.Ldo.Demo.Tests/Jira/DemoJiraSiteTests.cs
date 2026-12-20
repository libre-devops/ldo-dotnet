using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.SignIn;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Demo.Jira;
using LibreDevOps.Ldo.Demo.Network;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Jira;

[TestClass]
public sealed class DemoJiraSiteTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;

    public DemoJiraSiteTests() => network = new DemoNetwork(clock, strict: true);

    public void Dispose() => network.Dispose();

    [TestMethod]
    public async Task The_demo_starts_signed_in_as_its_made_up_account()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        AtlassianStatus status = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual((AtlassianState.SignedIn, "Avery Quinn", DemoJiraSite.Email), (status.State, status.Who?.DisplayName, status.Who?.Email));
    }

    [TestMethod]
    public async Task Its_issues_are_read_as_jira_gives_them_and_changed_three_hours_ago()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraIssue issue = await session.Jira.IssueAsync(DemoJiraSite.ChecksIssue, CancellationToken.None);

        Assert.AreEqual((DemoJiraSite.ChecksIssue, "In Progress", false, "Avery Quinn"), (issue.Key, issue.Status, issue.IsDone, issue.Assignee));
        Assert.AreEqual(clock.GetUtcNow().AddHours(-3), issue.Updated);
        Assert.IsTrue((await session.Jira.IssueAsync("SOC-1001", CancellationToken.None)).IsDone);
    }

    [TestMethod]
    public async Task An_issue_it_does_not_have_is_answered_as_jira_answers_it()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.IssueAsync("SOC-9", CancellationToken.None));

        Assert.AreEqual(404, missing.Status);
        Assert.Contains("Issue does not exist", missing.Message);
    }

    [TestMethod]
    public async Task Any_other_token_is_refused_and_forgotten()
    {
        MemorySecretStore secrets = new();
        secrets.Write(DemoTenant.JiraProfile.SecretName, DemoTenant.JiraProfile.Email, "a-guess");
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network) with { Secrets = secrets });

        AtlassianStatus status = await session.SignIn.CheckAsync(CancellationToken.None);

        Assert.AreEqual(AtlassianState.Refused, status.State);
        Assert.IsNull(secrets.Read(DemoTenant.JiraProfile.SecretName));
    }

    [TestMethod]
    public async Task A_request_it_has_no_answer_for_is_not_answered_for_it()
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"https://{DemoJiraSite.Host}/rest/api/3/filter/search");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{DemoJiraSite.Email}:{DemoJiraSite.Token}")));

        // A strict network throws for what nothing answers: the site did not claim it.
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(request, CancellationToken.None));
    }

    [TestMethod]
    public async Task Its_first_read_of_comments_is_refused_as_a_lapsed_token_would_be_and_the_next_works()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException lapsed = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));

        Assert.AreEqual(401, lapsed.Status);
        Assert.IsEmpty(await session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));
    }

    [TestMethod]
    public async Task A_comment_added_is_kept_and_read_back_a_page_at_a_time()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        _ = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None));
        for (int comment = 1; comment <= 55; comment++)
        {
            Plan<JiraCommentChange> plan = await session.Comments.PlanAsync(DemoJiraSite.ChecksIssue, $"Comment {comment}", CancellationToken.None);
            ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), CancellationToken.None);
            Assert.AreEqual(ChangeResult.Changed, report.Rows[0].Outcome.Result);
        }

        IReadOnlyList<string> read = await session.Jira.CommentsAsync(DemoJiraSite.ChecksIssue, CancellationToken.None);

        Assert.AreEqual((55, "Comment 1", "Comment 55"), (read.Count, read[0], read[^1]));
        Assert.HasCount(55, network.Jira.CommentsOn(DemoJiraSite.ChecksIssue));
        Assert.IsEmpty(network.Jira.CommentsOn("SOC-1001"));
    }

    [TestMethod]
    public async Task Comments_on_an_issue_it_does_not_have_or_without_a_document_are_refused()
    {
        using HttpRequestMessage missing = Request(HttpMethod.Get, "/rest/api/3/issue/SOC-9/comment", null);
        using HttpRequestMessage nowhere = Request(HttpMethod.Post, "/rest/api/3/issue/SOC-9/comment", "{}");
        using HttpRequestMessage empty = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", """{"body":"just text"}""");
        using HttpRequestMessage none = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", null);
        using HttpRequestMessage broken = Request(HttpMethod.Post, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", "{not json");
        using HttpRequestMessage other = Request(HttpMethod.Delete, $"/rest/api/3/issue/{DemoJiraSite.ChecksIssue}/comment", null);

        Assert.AreEqual(404, (int)(await Send(missing)).StatusCode);
        Assert.AreEqual(404, (int)(await Send(nowhere)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(empty)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(none)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(broken)).StatusCode);
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Send(other));
    }

    [TestMethod]
    public async Task Its_search_gives_the_issues_not_done_newest_change_first()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(null, 50, CancellationToken.None);

        Assert.AreEqual("SOC-1051 SOC-1042 SOC-1050 OPS-212 SOC-1047 SOC-1049 OPS-210", string.Join(' ', found.Issues.Select(issue => issue.Key)));
        Assert.IsFalse(found.More);
        JiraIssue first = found.Issues[0];
        Assert.AreEqual(("Incident", "Highest", "Sam Patel", "Avery Quinn", "SOC", "indeterminate"), (first.Type, first.Priority, first.Assignee, first.Reporter, first.Project, first.StatusCategory));
        Assert.AreEqual("phishing finance", string.Join(' ', first.Labels));
        Assert.AreEqual((clock.GetUtcNow().AddDays(-2), clock.GetUtcNow().AddHours(-1)), (first.Created, first.Updated));
        Assert.IsNull(found.Issues.Single(issue => issue.Key == "SOC-1050").Assignee);
    }

    [TestMethod]
    [DataRow("project = OPS AND statusCategory != Done ORDER BY updated DESC", "OPS-212 OPS-210")]
    [DataRow("assignee = currentUser() order by updated", "SOC-1042 SOC-1049 SOC-1040 SOC-1001")]
    [DataRow("assignee = EMPTY", "SOC-1050 OPS-210")]
    [DataRow("labels = \"Finance\"", "SOC-1051")]
    [DataRow("status = \"In Review\"", "SOC-1047")]
    [DataRow("statusCategory = Done and project != soc", "OPS-205")]
    [DataRow("labels = nothing-has-this", "")]
    public async Task Its_search_reads_the_clauses_a_person_would_try(string jql, string keys)
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(jql, 50, CancellationToken.None);

        Assert.AreEqual(keys, string.Join(' ', found.Issues.Select(issue => issue.Key)));
    }

    [TestMethod]
    [DataRow("colour = red", "Field 'colour' does not exist")]
    [DataRow("summary ~ phishing", "Expecting operator")]
    public async Task A_query_it_cannot_read_is_refused_as_jira_refuses_it(string jql, string said)
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.SearchAsync(jql, 50, CancellationToken.None));

        Assert.AreEqual(400, refused.Status);
        Assert.Contains(said, refused.Message);
    }

    [TestMethod]
    public async Task Its_search_reads_no_more_than_asked_and_says_there_are_more()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraSearch found = await session.Jira.SearchAsync(null, 3, CancellationToken.None);

        Assert.AreEqual(("SOC-1051 SOC-1042 SOC-1050", true), (string.Join(' ', found.Issues.Select(issue => issue.Key)), found.More));
    }

    [TestMethod]
    public async Task Its_search_pages_by_token_and_refuses_a_query_with_no_restriction()
    {
        using HttpRequestMessage second = Request(HttpMethod.Get, "/rest/api/3/search/jql?jql=project%20%3D%20SOC&maxResults=4&nextPageToken=4", null);
        using HttpRequestMessage unbounded = Request(HttpMethod.Get, "/rest/api/3/search/jql?maxResults=4", null);

        using HttpResponseMessage page = await Send(second);
        string body = await page.Content.ReadAsStringAsync();

        Assert.Contains("\"isLast\":true", body);
        Assert.Contains("SOC-1040", body);
        Assert.DoesNotContain("nextPageToken", body);
        Assert.AreEqual(400, (int)(await Send(unbounded)).StatusCode);
    }

    [TestMethod]
    public async Task Its_projects_are_its_two()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        IReadOnlyList<JiraProject> projects = await session.Jira.ProjectsAsync(CancellationToken.None);

        Assert.AreEqual("OPS IT Operations service_desk, SOC Security Operations software", string.Join(", ", projects.Select(project => $"{project.Key} {project.Name} {project.Type}")));
    }

    [TestMethod]
    public async Task An_issue_is_given_to_someone_moved_labelled_and_commented_on_and_reads_so_afterwards()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        JiraAsk ask = new() { Assignee = "robin", Status = "In Progress", AddLabels = ["triaged"], RemoveLabels = ["expiry"], Comment = "Picked up." };

        ChangeReport<JiraChange> report = await SendAsync(session, ["SOC-1050"], ask);

        Assert.AreEqual("Changed Changed Changed Changed", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        JiraIssue issue = await session.Jira.IssueAsync("SOC-1050", CancellationToken.None);
        Assert.AreEqual(("Robin Shaw", "In Progress", "triaged"), (issue.Assignee, issue.Status, string.Join(',', issue.Labels)));
        Assert.AreEqual(clock.GetUtcNow(), issue.Updated);
        Assert.AreEqual("SOC-1050", (await session.Jira.SearchAsync(null, 50, CancellationToken.None)).Issues[0].Key);
        Assert.AreEqual(PlannedState.AsAskedAlready, (await session.Plans.PlanAsync(["SOC-1050"], ask with { Status = "in progress" }, CancellationToken.None)).Rows.Single().State);
    }

    [TestMethod]
    public async Task An_issue_goes_to_whoever_the_token_is_for_and_back_to_nobody()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        _ = await SendAsync(session, ["OPS-210"], new JiraAsk { AssigneeIsMe = true });
        Assert.AreEqual("Avery Quinn", (await session.Jira.IssueAsync("OPS-210", CancellationToken.None)).Assignee);
        _ = await SendAsync(session, ["OPS-210"], new JiraAsk { Assignee = string.Empty });

        Assert.IsNull((await session.Jira.IssueAsync("OPS-210", CancellationToken.None)).Assignee);
    }

    [TestMethod]
    [DataRow("sam", "jira.person.several")]
    [DataRow("morgan", "jira.person.none")]
    [DataRow("jordan", "jira.person.none")]
    public async Task A_person_who_is_one_of_two_cannot_sign_in_or_is_not_in_the_project_is_not_given_it(string person, string code)
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        Plan<JiraChange> plan = await session.Plans.PlanAsync(["SOC-1049"], new JiraAsk { Assignee = person }, CancellationToken.None);

        Assert.AreEqual((PlannedState.CannotPlan, code), (plan.Rows.Single().State, plan.Rows.Single().Problem?.Code));
    }

    [TestMethod]
    public async Task A_person_found_by_their_email_or_the_start_of_a_later_name_is_found()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        Plan<JiraChange> byEmail = await session.Plans.PlanAsync(["SOC-1049"], new JiraAsk { Assignee = "sam.patel@" }, CancellationToken.None);
        Plan<JiraChange> bySurname = await session.Plans.PlanAsync(["SOC-1049"], new JiraAsk { Assignee = "khan" }, CancellationToken.None);

        Assert.AreEqual(("Sam Patel", "Samira Khan"), (byEmail.Rows.Single().AssigneeName, bySurname.Rows.Single().AssigneeName));
    }

    [TestMethod]
    public async Task In_review_two_moves_lead_to_done_so_one_is_named_and_the_one_needing_a_resolution_is_left_to_jira()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        Plan<JiraChange> several = await session.Plans.PlanAsync(["SOC-1047"], new JiraAsk { Status = "Done" }, CancellationToken.None);
        Plan<JiraChange> needs = await session.Plans.PlanAsync(["SOC-1047"], new JiraAsk { Status = "Done", Via = "Resolve with a reason" }, CancellationToken.None);
        ChangeReport<JiraChange> approved = await SendAsync(session, ["SOC-1047"], new JiraAsk { Status = "Done", Via = "approve" });

        Assert.AreEqual("Enter the transition to use: Approve, Resolve with a reason.", several.Rows.Single().Problem?.Hint);
        Assert.AreEqual("jira.move.needs", needs.Rows.Single().Problem?.Code);
        Assert.AreEqual(ChangeResult.Changed, approved.Rows.Single().Outcome.Result);
        Assert.IsTrue((await session.Jira.IssueAsync("SOC-1047", CancellationToken.None)).IsDone);
        Assert.AreEqual("Reopen", (await session.Jira.TransitionsAsync("SOC-1047", CancellationToken.None)).Single().Name);
    }

    [TestMethod]
    public async Task The_ops_project_will_not_let_the_account_edit_labels_and_says_what_that_takes()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        ChangeReport<JiraChange> report = await SendAsync(session, ["OPS-212", "SOC-1051"], new JiraAsk { AddLabels = ["weekend"] });

        Assert.AreEqual((ChangeResult.Failed, ChangeResult.NotAttempted), (report.Rows[0].Outcome.Result, report.Rows[1].Outcome.Result));
        Assert.AreEqual((403, "jira.hint.write"), (report.Rows[0].Outcome.Problem?.Status, report.Rows[0].Outcome.Problem?.HintCode));
        Assert.DoesNotContain("weekend", (await session.Jira.IssueAsync("SOC-1051", CancellationToken.None)).Labels);
    }

    [TestMethod]
    public async Task Changes_it_will_not_take_are_refused_as_jira_refuses_them()
    {
        using HttpRequestMessage badMove = Request(HttpMethod.Post, "/rest/api/3/issue/SOC-1050/transitions", """{"transition":{"id":"71"}}""");
        using HttpRequestMessage noReason = Request(HttpMethod.Post, "/rest/api/3/issue/SOC-1047/transitions", """{"transition":{"id":"61"}}""");
        using HttpRequestMessage withReason = Request(HttpMethod.Post, "/rest/api/3/issue/SOC-1047/transitions", """{"transition":{"id":"61"},"fields":{"resolution":{"name":"Done"}}}""");
        using HttpRequestMessage gone = Request(HttpMethod.Put, "/rest/api/3/issue/SOC-1050/assignee", """{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a7"}""");
        using HttpRequestMessage outside = Request(HttpMethod.Put, "/rest/api/3/issue/SOC-1050/assignee", """{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a5"}""");
        using HttpRequestMessage broken = Request(HttpMethod.Put, "/rest/api/3/issue/SOC-1050", "{not json");
        using HttpRequestMessage missing = Request(HttpMethod.Put, "/rest/api/3/issue/SOC-9/assignee", """{"accountId":null}""");
        using HttpRequestMessage moves = Request(HttpMethod.Get, "/rest/api/3/issue/SOC-9/transitions", null);
        using HttpRequestMessage other = Request(HttpMethod.Delete, "/rest/api/3/issue/SOC-1050/transitions", null);

        Assert.AreEqual(400, (int)(await Send(badMove)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(noReason)).StatusCode);
        Assert.AreEqual(204, (int)(await Send(withReason)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(gone)).StatusCode);
        Assert.AreEqual(400, (int)(await Send(outside)).StatusCode);
        Assert.AreEqual(204, (int)(await Send(broken)).StatusCode);
        Assert.AreEqual(404, (int)(await Send(missing)).StatusCode);
        Assert.AreEqual(404, (int)(await Send(moves)).StatusCode);
        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Send(other));
    }

    [TestMethod]
    public async Task An_issue_is_raised_in_soc_with_the_next_key_and_found_again_by_its_label()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "task", "Look into a device (pc-01), 2026-12-16", "Found\nOne row", ["device-review"]), CancellationToken.None);

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);
        Plan<JiraIssueChange> again = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Task", "Look into a device (pc-01), 2026-12-16", "Found", []), CancellationToken.None);

        Assert.AreEqual((ChangeResult.Changed, "SOC-1052"), (report.Rows[0].Outcome.Result, report.Rows[0].Outcome.ServiceStatus));
        Assert.AreEqual((PlannedState.AsAskedAlready, "SOC-1052"), (again.Rows[0].State, again.Rows[0].Name));
        (string key, string summary, IReadOnlyList<string> labels) = network.Jira.Raised().Single();
        Assert.AreEqual(("SOC-1052", "Look into a device (pc-01), 2026-12-16", "ldo-runbook device-review"), (key, summary, string.Join(' ', labels)));
        JiraIssue raised = await session.Jira.IssueAsync("SOC-1052", CancellationToken.None);
        Assert.AreEqual(("Task", "To Do", "Medium"), (raised.Type, raised.Status, raised.Priority));
        Assert.IsNull(raised.Assignee);
    }

    // The fields a step can set: a priority, someone to give it to, and no description at all.
    [TestMethod]
    public async Task An_issue_is_raised_with_its_priority_and_assignee_and_without_a_description()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        JiraNewIssue asked = new("SOC", "Bug", "Investigate pc-01", string.Empty, []) { Priority = "High", Assignee = DemoJiraPeople.SamId, AssigneeName = "Sam Patel" };
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(asked, CancellationToken.None);

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual((ChangeResult.Changed, "SOC-1052"), (report.Rows[0].Outcome.Result, report.Rows[0].Outcome.ServiceStatus));
        JiraIssue raised = await session.Jira.IssueAsync("SOC-1052", CancellationToken.None);
        Assert.AreEqual(("Bug", "High", "Sam Patel"), (raised.Type, raised.Priority, raised.Assignee));
        Assert.IsNull(network.Jira.DescriptionOf("SOC-1052"));
    }

    [TestMethod]
    public async Task An_issue_raised_for_me_goes_to_the_signed_in_account_and_its_description_is_kept()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("SOC", "Task", "Daily", "Found", []) { Assignee = JiraNewIssue.Myself }, CancellationToken.None);

        _ = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual("Avery Quinn", (await session.Jira.IssueAsync("SOC-1052", CancellationToken.None)).Assignee);
        StringAssert.Contains(network.Jira.DescriptionOf("SOC-1052"), "\"text\":\"Found\"", StringComparison.Ordinal);
        Assert.IsNull(network.Jira.DescriptionOf("SOC-9"));
    }

    // Every type's screen takes what a runbook sets, priorities with Medium the default; SOC's Incident also requires a team.
    [TestMethod]
    public async Task Each_issue_type_has_a_create_screen_and_socs_incident_requires_a_field_a_runbook_cannot_set()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraCreateScreen task = new(await session.Jira.CreateFieldsAsync("SOC", "10001", CancellationToken.None));
        JiraCreateScreen incident = new(await session.Jira.CreateFieldsAsync("SOC", "10004", CancellationToken.None));
        JiraCreateScreen opsIncident = new(await session.Jira.CreateFieldsAsync("OPS", "10004", CancellationToken.None));

        Assert.AreEqual("Highest High Medium Low Lowest", string.Join(' ', task.Priorities.Select(priority => priority.Name)));
        Assert.AreEqual(new JiraFieldValue("3", "Medium"), task.DefaultPriority);
        Assert.IsNull(task.Refuses("SOC", "Task", "High", assigns: true, describes: true));
        Assert.AreEqual("jira.raise.unsettable", incident.Refuses("SOC", "Incident", null, assigns: false, describes: true)?.Code);
        Assert.AreEqual("Team", string.Join(' ', incident.Unsettable));
        Assert.IsEmpty(opsIncident.Unsettable);
    }

    [TestMethod]
    public async Task A_create_screen_comes_in_pages_and_one_for_a_project_or_type_it_does_not_have_is_not_found()
    {
        using HttpRequestMessage page = Request(HttpMethod.Get, "/rest/api/3/issue/createmeta/SOC/issuetypes/10001?startAt=10&maxResults=5", null);
        using HttpRequestMessage project = Request(HttpMethod.Get, "/rest/api/3/issue/createmeta/HR/issuetypes/10001", null);
        using HttpRequestMessage type = Request(HttpMethod.Get, "/rest/api/3/issue/createmeta/SOC/issuetypes/99", null);

        using HttpResponseMessage paged = await Send(page);
        System.Text.Json.Nodes.JsonNode answer = System.Text.Json.Nodes.JsonNode.Parse(await paged.Content.ReadAsStringAsync())!;

        Assert.AreEqual((10, 5, 11, 1), ((int)answer["startAt"]!, (int)answer["maxResults"]!, (int)answer["total"]!, answer["fields"]!.AsArray().Count));
        Assert.AreEqual(404, (int)(await Send(project)).StatusCode);
        Assert.AreEqual(404, (int)(await Send(type)).StatusCode);
    }

    // With no search, everyone who can be given SOC's issues: the app and the closed account are Jira's to give and the app's to leave out.
    [TestMethod]
    public async Task Everyone_who_can_be_given_socs_issues_is_listed_without_the_app_or_the_closed_account()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        JiraPeople people = await session.Jira.AssignableAsync("SOC", CancellationToken.None);
        IReadOnlyList<JiraPerson> found = await session.Jira.AssignableAsync("SOC", "a", CancellationToken.None);

        Assert.AreEqual(("Avery Quinn Sam Patel Samira Khan Robin Shaw", false), (string.Join(' ', people.People.Select(person => person.DisplayName)), people.More));
        Assert.IsFalse(found.Any(person => person.DisplayName == "Automation for Jira"));
    }

    [TestMethod]
    public async Task The_list_of_people_comes_in_pages()
    {
        using HttpRequestMessage request = Request(HttpMethod.Get, "/rest/api/3/user/assignable/search?project=SOC&startAt=2&maxResults=2", null);

        using HttpResponseMessage answer = await Send(request);

        Assert.AreEqual("Samira Khan Robin Shaw", string.Join(' ', System.Text.Json.Nodes.JsonNode.Parse(await answer.Content.ReadAsStringAsync())!.AsArray().Select(person => person!["displayName"]!.GetValue<string>())));
    }

    [TestMethod]
    public async Task A_projects_kinds_of_issue_are_given_and_a_project_it_does_not_have_is_not()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));

        IReadOnlyList<JiraIssueType> types = await session.Jira.IssueTypesAsync("OPS", CancellationToken.None);
        ApiException missing = await Assert.ThrowsExactlyAsync<ApiException>(() => session.Jira.IssueTypesAsync("HR", CancellationToken.None));

        Assert.AreEqual("Task Bug Story Incident", string.Join(' ', types.Select(type => type.Name)));
        Assert.AreEqual(404, missing.Status);
    }

    [TestMethod]
    public async Task The_ops_project_will_not_let_the_account_raise_an_issue()
    {
        AtlassianSession session = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, network));
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(new JiraNewIssue("OPS", "Task", "Daily", "Found", []), CancellationToken.None);

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual((ChangeResult.Failed, 403), (report.Rows[0].Outcome.Result, report.Rows[0].Outcome.Problem?.Status));
        Assert.IsEmpty(network.Jira.Raised());
    }

    [TestMethod]
    [DataRow("""{"fields":{"project":{"key":"HR"},"issuetype":{"id":"10001"},"summary":"S","description":{"type":"doc","version":1,"content":[]}}}""", DisplayName = "a project it does not have")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10005"},"summary":"S","description":{"type":"doc","version":1,"content":[]}}}""", DisplayName = "a sub-task with no issue above it")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":" ","description":{"type":"doc","version":1,"content":[]}}}""", DisplayName = "an empty summary")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":"S","description":"text"}}""", DisplayName = "a description that is not a document")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10004"},"summary":"S"}}""", DisplayName = "an incident with no team")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":"S","priority":{"id":"9"}}}""", DisplayName = "a priority it does not have")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":"S","assignee":{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a5"}}}""", DisplayName = "an assignee outside the project")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":"S","assignee":{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a7"}}}""", DisplayName = "an assignee who can't sign in")]
    [DataRow("""{"fields":{"project":{"key":"SOC"},"issuetype":{"id":"10001"},"summary":"S","assignee":{"accountId":"557058:bbbbbbbb-0000-0000-0000-0000000000b1"}}}""", DisplayName = "an app as the assignee")]
    [DataRow("{not json", DisplayName = "not json")]
    public async Task An_issue_it_cannot_raise_is_refused_as_jira_refuses_it(string body)
    {
        using HttpRequestMessage request = Request(HttpMethod.Post, "/rest/api/3/issue", body);

        Assert.AreEqual(400, (int)(await Send(request)).StatusCode);
        Assert.IsEmpty(network.Jira.Raised());
    }

    private async Task<ChangeReport<JiraChange>> SendAsync(AtlassianSession session, IReadOnlyList<string> keys, JiraAsk ask)
    {
        Plan<JiraChange> plan = await session.Plans.PlanAsync(keys, ask, CancellationToken.None);
        return await ChangeRunner.RunAsync(plan.Confirm(clock), session.Changes, new Progress<ChangeProgress>(), CancellationToken.None);
    }

    private Task<HttpResponseMessage> Send(HttpRequestMessage request) => network.GetInvoker().SendAsync(request, CancellationToken.None);

    private static HttpRequestMessage Request(HttpMethod method, string path, string? body)
    {
        HttpRequestMessage request = new(method, $"https://{DemoJiraSite.Host}{path}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{DemoJiraSite.Email}:{DemoJiraSite.Token}")));
        if (body is not null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        return request;
    }
}
