using System.Net;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Demo.Tests.Network;

[TestClass]
public sealed class DemoNetworkTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public DemoNetworkTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    private ProfileSession Session => sessions.For(DemoTenant.Profile);

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task The_real_reader_reads_all_three_areas_of_the_made_up_tenant()
    {
        AreaRead azure = await Session.Pim.ReadAreaAsync(PimArea.Azure, CancellationToken.None);
        AreaRead entra = await Session.Pim.ReadAreaAsync(PimArea.Entra, CancellationToken.None);
        AreaRead groups = await Session.Pim.ReadAreaAsync(PimArea.Groups, CancellationToken.None);

        Assert.AreEqual("4 6 4", $"{azure.Roles.Count} {entra.Roles.Count} {groups.Roles.Count}");
        Assert.IsNull(azure.Warning ?? entra.Warning ?? groups.Warning);
        Assert.AreEqual("Exchange Administrator", entra.Roles[0].Name);
        Assert.IsNotNull(entra.Roles[0].Waiting);
    }

    [TestMethod]
    public async Task The_real_graph_runner_hunts_in_the_made_up_tenant()
    {
        HuntResult answer = await Session.Hunts.RunAsync(DemoTenant.SampleHunt, HuntWindow.LastMonth, CancellationToken.None);
        HuntResult lastHour = await Session.Hunts.RunAsync(DemoHunts.ProcessQuery, HuntWindow.LastHour, CancellationToken.None);

        Assert.AreEqual("AccountName Logons Devices LastSeen", string.Join(' ', answer.Columns));
        Assert.AreEqual("a.fraser 41 3 2026-12-15T09:14:00Z", string.Join(' ', answer.Rows[0]));
        Assert.HasCount(4, answer.Rows);
        Assert.HasCount(88, lastHour.Rows);
        Assert.AreEqual("DateTime String String String String String", string.Join(' ', lastHour.ColumnTypes));
    }

    [TestMethod]
    public async Task The_real_log_analytics_runner_queries_the_made_up_sentinel_workspace_in_the_profile()
    {
        LogAnalyticsHuntRunner workspace = Session.HuntsIn(DemoTenant.Profile.Workspace!);

        HuntResult month = await workspace.RunAsync(DemoTenant.SampleHunt, HuntWindow.LastMonth, CancellationToken.None);
        HuntResult lastHour = await workspace.RunAsync(DemoHunts.ProcessQuery, HuntWindow.LastHour, CancellationToken.None);
        InputException empty = await Assert.ThrowsExactlyAsync<InputException>(() => workspace.RunAsync(" ", HuntWindow.LastHour, CancellationToken.None));

        Assert.AreEqual(DemoTenant.WorkspaceId, DemoTenant.Profile.Workspace!.Value);
        Assert.AreEqual("AccountName Logons Devices LastSeen", string.Join(' ', month.Columns));
        Assert.AreEqual("a.fraser 41 3 2026-12-15T09:14:00Z", string.Join(' ', month.Rows[0]));
        Assert.HasCount(4, month.Rows);
        Assert.HasCount(88, lastHour.Rows);
        Assert.IsNotNull(empty);
    }

    [TestMethod]
    [DataRow("""{"query":"  "}""")]
    [DataRow("{}")]
    public async Task A_log_analytics_query_without_a_query_is_refused_as_the_service_refuses_it(string body)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, $"https://api.loganalytics.io/v1/workspaces/{DemoTenant.WorkspaceId}/query") { Content = new StringContent(body) };

        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [TestMethod]
    [DataRow("""{"Query":"  "}""")]
    [DataRow("{}")]
    public async Task A_hunt_without_a_query_is_refused_as_graph_refuses_it(string body)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "https://graph.microsoft.com/v1.0/security/runHuntingQuery") { Content = new StringContent(body) };

        using HttpResponseMessage answer = await network.GetInvoker().SendAsync(request, CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [TestMethod]
    public async Task An_activation_without_approval_makes_the_role_active_and_a_second_is_left_alone()
    {
        Standing reader = await RoleAsync(PimArea.Entra, "Global Reader");

        ChangeReport<PimChange> report = await ChangeAsync(PimAction.Activate, reader.Key, "2h");
        Standing after = await RoleAsync(PimArea.Entra, "Global Reader");
        Plan<PimChange> again = await PlanAsync(PimAction.Activate, reader.Key, null);

        Assert.AreEqual(new ChangeOutcome(ChangeResult.Changed, "Provisioned", null), report.Rows.Single().Outcome);
        Assert.IsNotNull(after.Active);
        Assert.AreEqual(clock.GetUtcNow().AddHours(2), after.Active.Ends);
        Assert.AreEqual(PlannedState.AsAskedAlready, again.Rows.Single().State);
    }

    [TestMethod]
    public async Task A_role_that_wants_approval_waits_and_is_then_left_alone()
    {
        Standing admin = await RoleAsync(PimArea.Entra, "Security Administrator");

        ChangeReport<PimChange> report = await ChangeAsync(PimAction.Activate, admin.Key, null);
        Plan<PimChange> again = await PlanAsync(PimAction.Activate, admin.Key, null);

        Assert.AreEqual(ChangeResult.WaitingForApproval, report.Rows.Single().Outcome.Result);
        Assert.AreEqual(LeftAloneWhy.WaitingForApproval, again.Rows.Single().Why);
        Assert.IsNotNull((await RoleAsync(PimArea.Entra, "Security Administrator")).Waiting);
    }

    [TestMethod]
    public async Task A_deactivation_is_answered_revoked_which_is_success_and_the_role_is_eligible_again()
    {
        Standing reader = await RoleAsync(PimArea.Entra, "Security Reader");

        ChangeReport<PimChange> report = await ChangeAsync(PimAction.Deactivate, reader.Key, null);

        Assert.AreEqual(new ChangeOutcome(ChangeResult.Changed, "Revoked", null), report.Rows.Single().Outcome);
        Standing after = await RoleAsync(PimArea.Entra, "Security Reader");
        Assert.IsNull(after.Active);
        Assert.IsNotNull(after.Eligible);
    }

    [TestMethod]
    public async Task A_group_and_an_azure_role_go_through_their_own_apis()
    {
        Standing member = await RoleAsync(PimArea.Groups, "member of Contoso Platform Admins");
        Standing contributor = await RoleAsync(PimArea.Azure, "Contributor");

        ChangeReport<PimChange> groupReport = await ChangeAsync(PimAction.Activate, member.Key, null);
        ChangeReport<PimChange> azureReport = await ChangeAsync(PimAction.Activate, contributor.Key, "1h", "CHG-1001");

        Assert.AreEqual(ChangeResult.Changed, groupReport.Rows.Single().Outcome.Result);
        Assert.AreEqual(ChangeResult.Changed, azureReport.Rows.Single().Outcome.Result);
        Assert.AreEqual(TimeSpan.FromHours(8), (await RoleAsync(PimArea.Groups, "member of Contoso Platform Admins")).Active?.Ends - clock.GetUtcNow());
        PimAssignment? active = (await RoleAsync(PimArea.Azure, "Contributor")).Active;
        Assert.IsTrue(active?.Activated);
        Assert.AreEqual(contributor.Eligible?.EligibilityScheduleId, active?.LinkedEligibilityScheduleId);
    }

    [TestMethod]
    public async Task A_role_activated_minutes_ago_cannot_be_deactivated_until_five_have_passed()
    {
        Standing reader = await RoleAsync(PimArea.Entra, "Global Reader");
        await ChangeAsync(PimAction.Activate, reader.Key, "1h");
        clock.Advance(TimeSpan.FromMinutes(4));

        Plan<PimChange> early = await PlanAsync(PimAction.Deactivate, reader.Key, null);
        clock.Advance(TimeSpan.FromMinutes(1));
        ChangeReport<PimChange> report = await ChangeAsync(PimAction.Deactivate, reader.Key, null);

        Assert.AreEqual(LeftAloneWhy.ActivatedTooRecently, early.Rows.Single().Why);
        Assert.AreEqual(ChangeResult.Changed, report.Rows.Single().Outcome.Result);
    }

    [TestMethod]
    public async Task What_pim_refuses_the_made_up_tenant_refuses_too()
    {
        HttpMessageInvoker invoker = network.GetInvoker();

        string exists = await PostAsync(invoker, """{"action":"selfActivate","principalId":"p","roleDefinitionId":"dddddddd-0000-0000-0000-000000000005","directoryScopeId":"/"}""");
        string noRole = await PostAsync(invoker, """{"action":"selfActivate","principalId":"p","roleDefinitionId":"dddddddd-0000-0000-0000-0000000000ff","directoryScopeId":"/"}""");
        string notActive = await PostAsync(invoker, """{"action":"selfDeactivate","principalId":"p","roleDefinitionId":"dddddddd-0000-0000-0000-000000000001","directoryScopeId":"/"}""");
        string waiting = await PostAsync(invoker, """{"action":"selfActivate","principalId":"p","roleDefinitionId":"dddddddd-0000-0000-0000-000000000004","directoryScopeId":"/"}""");

        Assert.Contains("RoleAssignmentExists", exists);
        Assert.Contains("RoleEligibilityScheduleNotFound", noRole);
        Assert.Contains("RoleAssignmentDoesNotExist", notActive);
        Assert.Contains("PendingRoleAssignmentRequest", waiting);
    }

    [TestMethod]
    public async Task A_request_it_has_no_answer_for_throws_in_the_tests_and_is_a_404_in_the_app()
    {
        using DemoNetwork lenient = new(clock, strict: false);
        using HttpRequestMessage first = new(HttpMethod.Get, "https://graph.microsoft.com/v1.0/organization");
        using HttpRequestMessage second = new(HttpMethod.Get, "https://graph.microsoft.com/v1.0/organization");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => network.GetInvoker().SendAsync(first, CancellationToken.None));
        using HttpResponseMessage answer = await lenient.GetInvoker().SendAsync(second, CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Contains("/v1.0/organization", await answer.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Its_dates_move_to_the_clocks_day()
    {
        FakeTimeProvider later = new(new DateTimeOffset(2027, 1, 4, 9, 30, 0, TimeSpan.Zero));
        using DemoNetwork moved = new(later, strict: true);
        using ProfileSessions movedSessions = new(DemoTenant.Parts(later, moved));

        AreaRead entra = await movedSessions.For(DemoTenant.Profile).Pim.ReadAreaAsync(PimArea.Entra, CancellationToken.None);

        PimAssignment? active = entra.Roles.Single(role => role.Name == "Security Reader").Active;
        Assert.AreEqual(new DateTimeOffset(2027, 1, 4, 8, 50, 0, TimeSpan.Zero), active?.Starts);
    }

    private async Task<Standing> RoleAsync(PimArea area, string name)
    {
        AreaRead read = await Session.Pim.ReadAreaAsync(area, CancellationToken.None);
        return read.Roles.First(role => role.Name == name || role.Role == name);
    }

    private Task<Plan<PimChange>> PlanAsync(PimAction action, RoleKey key, string? duration, string? ticket = null) =>
        Session.PimPlans.PlanAsync(new PimAsk(action, [key], action == PimAction.Activate ? "Demo" : string.Empty, duration, ticket, null), new Progress<PlanReadStep>(), CancellationToken.None);

    private async Task<ChangeReport<PimChange>> ChangeAsync(PimAction action, RoleKey key, string? duration, string? ticket = null)
    {
        Plan<PimChange> plan = await PlanAsync(action, key, duration, ticket);
        Assert.AreEqual(string.Empty, string.Join(" | ", plan.Rows.Select(row => row.Problem?.Text)).Trim(' ', '|'), "Every row should be planned.");
        return await ChangeRunner.RunAsync(plan.Confirm(clock), Session.PimChanges, new Progress<ChangeProgress>(), CancellationToken.None);
    }

    private static async Task<string> PostAsync(HttpMessageInvoker invoker, string json)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "https://graph.microsoft.com/v1.0/roleManagement/directory/roleAssignmentScheduleRequests") { Content = new StringContent(json) };
        using HttpResponseMessage answer = await invoker.SendAsync(request, CancellationToken.None);
        return $"{(int)answer.StatusCode} {await answer.Content.ReadAsStringAsync()}";
    }
}
