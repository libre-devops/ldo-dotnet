using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PlanRulesTests
{
    private static readonly PimAssignment Eligible = PimRoles.Held(PimState.Eligible, "Assigned") with { EligibilityScheduleId = PimRoles.Prod + "/providers/Microsoft.Authorization/roleEligibilitySchedules/AAAAAAAA-0000-0000-0000-00000000000E" };
    private static readonly PimSettings FourHours = Settings("PT4H");

    [TestMethod]
    public void An_eligible_role_is_activated_for_its_longest_when_no_time_is_asked()
    {
        PimChange change = Activate(PimRoles.Entra(Eligible), null, FourHours with { RequiresMfa = true });

        Assert.AreEqual(PlannedState.WillChange, change.State);
        Assert.AreEqual(TimeSpan.FromHours(4), change.Duration);
        Assert.IsFalse(change.DurationWasChosen);
        Assert.AreEqual("Incident 42", change.Reason);
        Assert.AreEqual(PimRoles.Me, change.PrincipalId);
        Assert.AreEqual("Security Administrator requires MFA. If the request is rejected, sign in again with MFA.", change.Notes.Single());
        Assert.IsNull(change.LinkedEligibilityId);
    }

    [TestMethod]
    public void A_time_asked_within_the_longest_is_kept_with_the_ticket_trimmed()
    {
        PimChange change = PlanRules.Plan(Ask(PimAction.Activate, "90m", " INC-7 ", " "), PimRoles.Entra(Eligible), PimRoles.Me, Read(FourHours), PimRoles.Noon, PimOptions.Default);

        Assert.AreEqual(TimeSpan.FromMinutes(90), change.Duration);
        Assert.IsTrue(change.DurationWasChosen);
        Assert.AreEqual("INC-7", change.Ticket);
        Assert.IsNull(change.TicketSystem);
    }

    [TestMethod]
    public void An_active_role_is_as_asked_and_a_waiting_one_is_left_alone_without_its_settings()
    {
        PimChange active = PlanRules.Plan(Ask(PimAction.Activate), PimRoles.Entra(Eligible, PimRoles.Held(PimState.Active)), PimRoles.Me, null, PimRoles.Noon, PimOptions.Default);
        PimChange waiting = PlanRules.Plan(Ask(PimAction.Activate), PimRoles.Entra(Eligible, waiting: PimRoles.Waits()), PimRoles.Me, null, PimRoles.Noon, PimOptions.Default);

        Assert.AreEqual(PlannedState.AsAskedAlready, active.State);
        Assert.AreEqual((PlannedState.LeftAlone, LeftAloneWhy.WaitingForApproval), (waiting.State, waiting.Why));
    }

    // Granted and still being provisioned: not active yet, and a second request would be one more.
    [TestMethod]
    public void An_activation_still_in_progress_is_left_alone_without_its_settings()
    {
        Standing role = PimRoles.Entra(Eligible) with { InProgress = PimRoles.Waits() with { Status = "PendingProvisioning" } };

        PimChange change = PlanRules.Plan(Ask(PimAction.Activate), role, PimRoles.Me, null, PimRoles.Noon, PimOptions.Default);

        Assert.AreEqual((PlannedState.LeftAlone, LeftAloneWhy.ActivationInProgress), (change.State, change.Why));
    }

    [TestMethod]
    public void Settings_that_could_not_be_read_stop_the_role_with_their_problem()
    {
        Problem problem = new("x", "Graph PIM: HTTP 403", null, 403, null, null);

        PimChange change = PlanRules.Plan(Ask(PimAction.Activate), PimRoles.Entra(Eligible), PimRoles.Me, new SettingsRead(PimRoles.Entra().Key, null, problem), PimRoles.Noon, PimOptions.Default);

        Assert.AreEqual((PlannedState.CannotPlan, problem), (change.State, change.Problem));
        Assert.ThrowsExactly<ArgumentException>(() => PlanRules.Plan(Ask(PimAction.Activate), PimRoles.Entra(Eligible), PimRoles.Me, null, PimRoles.Noon, PimOptions.Default));
    }

    [TestMethod]
    [DataRow("", "PT0S", "The PIM settings for Security Administrator set a maximum activation duration of zero.")]
    [DataRow("1h", "PT0S", "The PIM settings for Security Administrator set a maximum activation duration of zero.")]
    [DataRow("", "", "The PIM settings for Security Administrator don't specify a maximum activation duration.")]
    [DataRow("5h", "PT4H", "The maximum activation duration for Security Administrator is 4h.")]
    [DataRow("1d", "PT8H", "The maximum activation duration for Security Administrator is 8h.")]
    public void A_time_the_settings_do_not_allow_cannot_be_planned(string asked, string longest, string problem)
    {
        PimChange change = Activate(PimRoles.Entra(Eligible), asked, Settings(longest));

        Assert.AreEqual(PlannedState.CannotPlan, change.State);
        Assert.AreEqual(problem, change.Problem?.Text);
        Assert.AreEqual(ProblemKind.Input, change.Problem?.Kind);
    }

    [TestMethod]
    public void A_time_asked_is_enough_when_the_settings_do_not_say() =>
        Assert.AreEqual(TimeSpan.FromHours(2), Activate(PimRoles.Entra(Eligible), "2h", Settings(string.Empty)).Duration);

    [TestMethod]
    public void A_role_that_wants_a_ticket_cannot_be_planned_without_one()
    {
        PimChange change = Activate(PimRoles.Entra(Eligible), null, FourHours with { RequiresTicket = true });

        Assert.AreEqual("Security Administrator requires ticket information.", change.Problem?.Text);
        Assert.AreEqual("Enter the ticket number.", change.Problem?.Hint);
    }

    [TestMethod]
    public void The_notes_say_who_approves_and_what_context_is_wanted()
    {
        PimChange named = Activate(PimRoles.Entra(Eligible), null, FourHours with { RequiresApproval = true, Approvers = ["Leads", "Ops"], AuthenticationContext = "c1" });
        PimChange unnamed = Activate(PimRoles.Entra(Eligible), null, FourHours with { RequiresApproval = true });

        Assert.AreEqual(
            "Security Administrator requires approval from Leads, Ops. The request stays pending until approved. | Security Administrator requires the authentication context c1, which this app can't satisfy. If the request is rejected, activate it in the Azure portal.",
            string.Join(" | ", named.Notes));
        Assert.AreEqual("Security Administrator requires approval. The request stays pending until approved.", unnamed.Notes.Single());
    }

    [TestMethod]
    public void An_azure_activation_links_its_eligibility_by_the_last_part_of_its_id_in_lower_case() =>
        Assert.AreEqual(PimRoles.Schedule, Activate(PimRoles.Azure(Eligible), null, FourHours).LinkedEligibilityId);

    [TestMethod]
    public void An_azure_deactivation_of_a_role_no_longer_eligible_links_what_the_active_one_came_from()
    {
        PimAssignment active = PimRoles.Held(PimState.Active) with { LinkedEligibilityScheduleId = " " + PimRoles.Schedule + " " };

        Assert.AreEqual(PimRoles.Schedule, Deactivate(PimRoles.Azure(null, active)).LinkedEligibilityId);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("/providers/x/roleEligibilitySchedules/not-a-guid")]
    [DataRow("/")]
    public void An_azure_role_whose_eligibility_cannot_be_named_cannot_be_planned(string schedule)
    {
        PimChange change = Activate(PimRoles.Azure(Eligible with { EligibilityScheduleId = schedule }), null, FourHours);

        Assert.AreEqual((PlannedState.CannotPlan, "Azure PIM didn't return the eligibility for Owner."), (change.State, change.Problem?.Text));
    }

    [TestMethod]
    public void A_role_that_is_not_active_is_deactivated_already() =>
        Assert.AreEqual(PlannedState.AsAskedAlready, Deactivate(PimRoles.Entra(Eligible)).State);

    [TestMethod]
    public void A_role_held_outright_is_left_alone() =>
        Assert.AreEqual(LeftAloneWhy.AssignedOutright, Deactivate(PimRoles.Entra(Eligible, PimRoles.Held(PimState.Active, "Assigned"))).Why);

    [TestMethod]
    [DataRow(-4, LeftAloneWhy.ActivatedTooRecently)]
    [DataRow(1, LeftAloneWhy.ActivatedTooRecently)]
    [DataRow(-5, LeftAloneWhy.None)]
    public void A_role_activated_in_the_last_five_minutes_is_left_alone(int minutes, LeftAloneWhy why)
    {
        PimChange change = Deactivate(PimRoles.Entra(Eligible, PimRoles.Held(PimState.Active, starts: PimRoles.Noon.AddMinutes(minutes))));

        Assert.AreEqual(why, change.Why);
        Assert.AreEqual(why == LeftAloneWhy.None ? PlannedState.WillChange : PlannedState.LeftAlone, change.State);
        Assert.AreEqual(string.Empty, change.Reason);
    }

    [TestMethod]
    public void A_role_that_cannot_be_planned_keeps_what_was_asked()
    {
        Problem problem = new("x", "no", null, null, null, null);

        PimChange change = PlanRules.CannotPlan(Ask(PimAction.Activate), PimRoles.Group().Key, "member", null, problem);

        Assert.AreEqual((PlannedState.CannotPlan, "groups|member|eeeeeeee-0000-0000-0000-000000000001", "Incident 42", string.Empty), (change.State, change.Key, change.Reason, change.PrincipalId));
    }

    private static PimChange Activate(Standing role, string? asked, PimSettings settings) =>
        PlanRules.Plan(Ask(PimAction.Activate, asked), role, PimRoles.Me, Read(settings), PimRoles.Noon, PimOptions.Default);

    private static PimChange Deactivate(Standing role) =>
        PlanRules.Plan(Ask(PimAction.Deactivate), role, PimRoles.Me, null, PimRoles.Noon, PimOptions.Default);

    private static PimAsk Ask(PimAction action, string? duration = null, string? ticket = null, string? system = null) =>
        new(action, [], action == PimAction.Activate ? " Incident 42 " : string.Empty, duration, ticket, system);

    private static SettingsRead Read(PimSettings settings) => new(settings.Key, settings, null);

    private static PimSettings Settings(string longest) => SettingsRules.Read(PimRoles.Entra().Key, []) with { MaxActivation = longest };
}
