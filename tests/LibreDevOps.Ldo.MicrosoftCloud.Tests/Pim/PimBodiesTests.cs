using System.Text;
using System.Text.Json;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimBodiesTests
{
    private static readonly DateTimeOffset Sent = new(2026, 9, 24, 11, 0, 7, 500, TimeSpan.FromHours(1));
    private static readonly Guid Name = new("12345678-0000-4000-8000-000000000001");

    [TestMethod]
    public void An_entra_activation_names_the_role_its_scope_the_person_and_the_moment_it_is_sent()
    {
        WriteRequest request = PimBodies.Build(PimRoles.Change(PimRoles.Entra(), PimAction.Activate, TimeSpan.FromHours(8)), Sent, Name);

        Assert.AreEqual("POST /v1.0/roleManagement/directory/roleAssignmentScheduleRequests", Line(request));
        Assert.AreEqual(
            """{"action":"selfActivate","principalId":"0b0b0b0b-0000-0000-0000-000000000001","roleDefinitionId":"dddddddd-0000-0000-0000-000000000002","directoryScopeId":"/","justification":"Incident 42","scheduleInfo":{"startDateTime":"2026-09-24T10:00:07Z","expiration":{"type":"AfterDuration","duration":"PT8H"}}}""",
            Body(request));
    }

    [TestMethod]
    public void An_entra_deactivation_carries_no_reason_schedule_or_ticket() =>
        Assert.AreEqual(
            """{"action":"selfDeactivate","principalId":"0b0b0b0b-0000-0000-0000-000000000001","roleDefinitionId":"dddddddd-0000-0000-0000-000000000002","directoryScopeId":"/"}""",
            Body(PimBodies.Build(PimRoles.Change(PimRoles.Entra(), PimAction.Deactivate, ticket: "T-1"), Sent, Name)));

    [TestMethod]
    public void A_group_activation_writes_its_expiry_type_with_a_small_a_and_a_ticket_with_its_system()
    {
        WriteRequest request = PimBodies.Build(PimRoles.Change(PimRoles.Group("owner"), PimAction.Activate, TimeSpan.FromMinutes(90), "INC-7", "ServiceNow"), Sent, Name);

        Assert.AreEqual("POST /v1.0/identityGovernance/privilegedAccess/group/assignmentScheduleRequests", Line(request));
        Assert.AreEqual(
            """{"accessId":"owner","principalId":"0b0b0b0b-0000-0000-0000-000000000001","groupId":"eeeeeeee-0000-0000-0000-000000000001","action":"selfActivate","justification":"Incident 42","scheduleInfo":{"startDateTime":"2026-09-24T10:00:07Z","expiration":{"type":"afterDuration","duration":"PT1H30M"}},"ticketInfo":{"ticketNumber":"INC-7","ticketSystem":"ServiceNow"}}""",
            Body(request));
    }

    [TestMethod]
    public void A_group_deactivation_names_only_the_group_the_access_and_the_person() =>
        Assert.AreEqual(
            """{"accessId":"member","principalId":"0b0b0b0b-0000-0000-0000-000000000001","groupId":"eeeeeeee-0000-0000-0000-000000000001","action":"selfDeactivate"}""",
            Body(PimBodies.Build(PimRoles.Change(PimRoles.Group(), PimAction.Deactivate), Sent, Name)));

    [TestMethod]
    public void An_azure_activation_is_put_under_its_scope_with_a_new_name_and_links_its_eligibility()
    {
        WriteRequest request = PimBodies.Build(PimRoles.Change(PimRoles.Azure(), PimAction.Activate, TimeSpan.FromHours(4), "INC-7", linked: PimRoles.Schedule), Sent, Name);

        Assert.AreEqual(
            $"PUT {PimRoles.Prod}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/12345678-0000-4000-8000-000000000001?api-version=2020-10-01",
            Line(request));
        Assert.AreEqual(
            $$$$"""{"properties":{"principalId":"0b0b0b0b-0000-0000-0000-000000000001","roleDefinitionId":"{{{{PimRoles.Owner}}}}","requestType":"SelfActivate","linkedRoleEligibilityScheduleId":"{{{{PimRoles.Schedule}}}}","justification":"Incident 42","scheduleInfo":{"startDateTime":"2026-09-24T10:00:07Z","expiration":{"type":"AfterDuration","duration":"PT4H"}},"ticketInfo":{"ticketNumber":"INC-7"}}}""",
            Body(request));
    }

    [TestMethod]
    public void An_eligibility_given_with_a_condition_is_activated_with_it()
    {
        PimAssignment eligible = PimRoles.Held(PimState.Eligible) with { Condition = "@Resource[x] == 'y'" };

        string activation = Body(PimBodies.Build(PimRoles.Change(PimRoles.Azure(eligible), PimAction.Activate, TimeSpan.FromHours(1), linked: PimRoles.Schedule), Sent, Name));
        string deactivation = Body(PimBodies.Build(PimRoles.Change(PimRoles.Azure(eligible), PimAction.Deactivate, linked: PimRoles.Schedule), Sent, Name));

        JsonElement properties = PimRoles.Json(activation).GetProperty("properties");
        Assert.AreEqual("@Resource[x] == 'y'", properties.GetProperty("condition").GetString());
        Assert.AreEqual(string.Empty, properties.GetProperty("conditionVersion").GetString());
        Assert.AreEqual(
            $$$"""{"properties":{"principalId":"0b0b0b0b-0000-0000-0000-000000000001","roleDefinitionId":"{{{PimRoles.Owner}}}","requestType":"SelfDeactivate","linkedRoleEligibilityScheduleId":"{{{PimRoles.Schedule}}}"}}""",
            deactivation);
    }

    [TestMethod]
    public void A_preview_marks_where_the_start_goes()
    {
        string preview = Body(PimBodies.Build(PimRoles.Change(PimRoles.Entra(), PimAction.Activate, TimeSpan.FromHours(1)), null, Guid.Empty));

        Assert.Contains("\"startDateTime\":\"(set when sent)\"", preview);
    }

    [TestMethod]
    public void A_scope_that_came_back_as_something_else_is_never_put_to()
    {
        Standing odd = PimRoles.Azure() with { Place = "/providers/Microsoft.Web/sites/app1" };

        Assert.ThrowsExactly<InputException>(() => PimBodies.Build(PimRoles.Change(odd, PimAction.Deactivate, linked: PimRoles.Schedule), Sent, Name));
    }

    [TestMethod]
    public void Only_a_planned_change_is_sent() =>
        Assert.ThrowsExactly<ArgumentException>(() => PimBodies.Build(PimRoles.Change(PimRoles.Entra(), PimAction.Deactivate) with { Standing = null }, Sent, Name));

    private static string Line(WriteRequest request) => $"{request.Method} {request.Path}" + (request.Query is null ? string.Empty : "?" + request.Query);

    private static string Body(WriteRequest request) => Encoding.UTF8.GetString(request.Json.Span);
}
