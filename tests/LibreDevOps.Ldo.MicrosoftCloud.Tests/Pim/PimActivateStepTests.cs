using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimActivateStepTests : IDisposable
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    public PimActivateStepTests()
    {
        network = new DemoNetwork(clock, strict: true);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
    }

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task An_eligible_role_is_activated_once_and_a_second_run_sends_nothing()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "global reader", null, "Morning checks", "1h"));

        StepOutcome first = await step.RunAsync(Earlier, CancellationToken.None);
        StepOutcome second = await step.RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual("Activated Global Reader for 1h.", first.Summary.ToString());
        Assert.AreEqual("ends 10:30 UTC", Facts(first));
        Assert.AreEqual("Global Reader is already active. No request sent.", second.Summary.ToString());
        Assert.AreEqual("ends 10:30 UTC", Facts(second));
        Assert.IsTrue(step.Changes, "An activation changes something, so its runbook never runs by itself.");
    }

    [TestMethod]
    [DataRow("global reader", DisplayName = "a role it activates")]
    [DataRow("Security Reader", DisplayName = "a role active already")]
    public async Task The_roles_read_to_find_the_role_are_the_ones_it_plans_on_so_nothing_is_asked_twice(string role)
    {
        _ = await Step(new PimStepRole(PimArea.Entra, role, null, "Morning checks", "1h")).RunAsync(Earlier, CancellationToken.None);

        string[] twice = [.. network.Asked.GroupBy(asked => asked).Where(same => same.Count() > 1).Select(same => same.Key)];
        Assert.IsEmpty(twice, string.Join(", ", twice));
        Assert.IsNotEmpty(network.Asked);
    }

    [TestMethod]
    public async Task A_role_active_already_is_left_alone_and_says_when_it_ends()
    {
        StepOutcome outcome = await Step(new PimStepRole(PimArea.Entra, "Security Reader", null, "Hunts", "1h")).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual("step.pim.already", outcome.Summary.Code);
        Assert.AreEqual("ends 16:50 UTC", Facts(outcome));
    }

    [TestMethod]
    public async Task A_role_held_outright_has_no_end()
    {
        StepOutcome outcome = await Step(new PimStepRole(PimArea.Azure, "Reader", "sub-contoso-platform-dev", "Hunts", null)).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual("ends permanent", Facts(outcome));
    }

    [TestMethod]
    public async Task A_role_that_wants_approval_is_sent_and_fails_the_step_until_it_is_approved()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "Security Administrator", null, "Hunts", null));

        AuthException sent = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));
        AuthException again = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.waits", "step.pim.waits.hint"), (sent.Code, sent.Hint?.Code));
        Assert.AreEqual("step.pim.waits", again.Code);
    }

    // A step without the ticket number its role requires says so, and where the number goes.
    [TestMethod]
    public async Task A_role_that_requires_a_ticket_and_has_none_says_to_add_one_to_the_step_and_sends_nothing()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", "1h"));

        AuthException refused = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.refused", "step.pim.ticket.hint"), (refused.Code, refused.Hint?.Code));
        Assert.AreEqual("Couldn't activate Contributor: Contributor requires ticket information.", refused.Message);
        Assert.AreEqual("Add a ticket number to this step in the runbook, then run the runbook again.", refused.Hint?.ToString());
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // The step's ticket information goes with the activation, as the PIM page's does.
    [TestMethod]
    public async Task A_role_that_requires_a_ticket_is_activated_with_the_steps_ticket_number()
    {
        StepOutcome outcome = await Step(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", "1h", " OPS-123 ", "Jira")).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual("Activated Contributor for 1h.", outcome.Summary.ToString());
        PimRequest sent = (await sessions.For(DemoTenant.Profile).Pim.ReadAreaAsync(PimArea.Azure, CancellationToken.None)).Requests.First(request => request.Role == "Contributor");
        Assert.AreEqual(("OPS-123", "Jira"), (sent.Ticket, sent.Raw.GetProperty("properties").GetProperty("ticketInfo").GetProperty("ticketSystem").GetString()));
    }

    // Granted and still being provisioned: the step waits a little for the role to be active, so
    // the steps after it have it, and sends nothing more.
    [TestMethod]
    public async Task An_activation_still_being_provisioned_is_read_again_until_the_role_is_active()
    {
        using DemoNetwork slow = new(clock, strict: true, provisioning: TimeSpan.FromSeconds(10));
        using ProfileSessions slowSessions = new(DemoTenant.Parts(clock, slow));
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "Global Reader", null, "Morning checks", "1h"), slowSessions);

        StepOutcome outcome = await Moving(step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.activated", "ends 10:30 UTC"), (outcome.Summary.Code, Facts(outcome)));
        Assert.AreEqual(1, slow.Asked.Count(asked => asked.StartsWith("POST ", StringComparison.Ordinal)));
    }

    // One that is still in progress after the reads again fails the step, so the steps that need
    // the role wait; a re-run finds it in progress and sends nothing, and once it is active says so.
    [TestMethod]
    public async Task An_activation_still_in_progress_fails_the_step_and_a_re_run_sends_no_second_request()
    {
        using DemoNetwork slow = new(clock, strict: true, provisioning: TimeSpan.FromMinutes(2));
        using ProfileSessions slowSessions = new(DemoTenant.Parts(clock, slow));
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "Global Reader", null, "Morning checks", "1h"), slowSessions);

        AuthException first = await Assert.ThrowsExactlyAsync<AuthException>(() => Moving(step.RunAsync(Earlier, CancellationToken.None)));
        AuthException again = await Assert.ThrowsExactlyAsync<AuthException>(() => Moving(step.RunAsync(Earlier, CancellationToken.None)));
        clock.Advance(TimeSpan.FromMinutes(2));
        StepOutcome active = await Moving(step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.in.progress", "step.pim.in.progress.hint"), (first.Code, first.Hint?.Code));
        Assert.AreEqual("Activation of Global Reader is in progress.", first.Message);
        Assert.AreEqual("step.pim.in.progress", again.Code);
        Assert.AreEqual("step.pim.already", active.Summary.Code);
        Assert.AreEqual(1, slow.Asked.Count(asked => asked.StartsWith("POST ", StringComparison.Ordinal)));
    }

    // The end is shown as the pages show a time: in the zone chosen, named, with its date when it
    // isn't today's there.
    [TestMethod]
    [DataRow(1.0, "Global Reader", "1h", "ends 11:30 UTC+01:00")]
    [DataRow(10.0, "Global Reader", "8h", "ends 2026-12-16 03:30 UTC+10:00")]
    [DataRow(-5.0, "Security Reader", "1h", "ends 11:50 UTC-05:00")]
    [DataRow(5.5, "Security Reader", "1h", "ends 22:20 UTC+05:30")]
    public async Task The_end_is_shown_in_the_time_zone_chosen_with_its_offset(double hours, string role, string duration, string ends)
    {
        TimeSpan offset = TimeSpan.FromHours(hours);
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Made-up", offset, "Made-up", "Made-up"));

        StepOutcome outcome = await Step(new PimStepRole(PimArea.Entra, role, null, "Morning checks", duration)).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual(ends, Facts(outcome));
    }

    // Any other reason a role cannot be planned keeps the PIM page's own words, its hint among them.
    [TestMethod]
    public async Task A_role_that_cannot_be_planned_for_another_reason_says_why_and_sends_nothing()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "global reader", null, "Hunts", "23h"));

        AuthException refused = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.refused", null), (refused.Code, refused.Hint?.Code));
        StringAssert.StartsWith(refused.Message, "Couldn't activate Global Reader: The maximum activation duration for Global Reader is 8h.", StringComparison.Ordinal);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // Cancel run lands after the plan is confirmed and before the send: nothing is sent, and the
    // step ends as cancelled, not as failed with no reason.
    [TestMethod]
    public async Task A_cancel_between_the_plan_and_the_send_sends_nothing_and_ends_as_cancelled()
    {
        using CancellationTokenSource run = new();
        PimActivateStep step = new("pim", Words.CloudTexts.StepRole.With(), Words.CloudTexts.StepRole.With(), [], new PimStepRole(PimArea.Entra, "global reader", null, "Morning checks", "1h"), sessions.For(DemoTenant.Profile), new CancelOnConfirm(clock, run));

        OperationCanceledException stopped = await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => step.RunAsync(Earlier, run.Token));

        Assert.AreEqual(run.Token, stopped.CancellationToken);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    [TestMethod]
    public async Task A_role_the_person_does_not_hold_at_all_passes_needing_a_look_and_sends_nothing()
    {
        StepOutcome outcome = await Step(new PimStepRole(PimArea.Entra, "Global Administrator", null, "Hunts", null)).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual(("step.pim.not.held", true), (outcome.Summary.Code, outcome.NeedsAttention));
        Assert.StartsWith("You have no active or eligible Global Administrator assignment in Entra", outcome.Summary.ToString());
        Assert.IsEmpty(outcome.Facts);
    }

    [TestMethod]
    public async Task A_name_held_at_two_scopes_wants_the_scope()
    {
        InputException several = await Assert.ThrowsExactlyAsync<InputException>(() => Step(new PimStepRole(PimArea.Azure, "Reader", null, "Hunts", null)).RunAsync(Earlier, CancellationToken.None));
        StepOutcome chosen = await Step(new PimStepRole(PimArea.Azure, "Reader", "Contoso Landing Zones", "Hunts", null)).RunAsync(Earlier, CancellationToken.None);

        Assert.AreEqual("2 of your roles match Reader.", several.Message);
        Assert.AreEqual("step.pim.already", chosen.Summary.Code);
    }

    [TestMethod]
    [DataRow("", "1h")]
    [DataRow("Hunts", "soon")]
    public async Task What_pim_would_not_take_is_refused_before_anything_is_read(string reason, string duration)
    {
        InputException wrong = await Assert.ThrowsExactlyAsync<InputException>(() => Step(new PimStepRole(PimArea.Entra, "Global Reader", null, reason, duration)).RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual("step.pim.ask", wrong.Code);
    }

    [TestMethod]
    public void The_plan_names_the_role_where_it_is_how_long_and_why()
    {
        Assert.AreEqual(
            "role Security Reader | area Entra | duration 1h | reason Hunts",
            string.Join(" | ", Step(new PimStepRole(PimArea.Entra, "Security Reader", null, "Hunts", "1h")).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "role Reader | area Azure | scope Contoso Landing Zones | duration maximum allowed | reason Hunts",
            string.Join(" | ", Step(new PimStepRole(PimArea.Azure, "Reader", "Contoso Landing Zones", "Hunts", null)).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual(
            "role Contributor | area Azure | duration 1h | reason Deploy | ticket number OPS-123 | ticket system Jira",
            string.Join(" | ", Step(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", "1h", "OPS-123", "Jira")).Plan.Select(fact => $"{fact.Label} {fact.Value}")));
    }

    [TestMethod]
    public async Task Ticket_information_pim_would_refuse_is_refused_before_anything_is_read()
    {
        InputException alone = await Assert.ThrowsExactlyAsync<InputException>(() => Step(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", "1h", null, "Jira")).RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual("step.pim.ask", alone.Code);
        Assert.AreEqual("Invalid PIM request in this step: Ticket system requires a ticket number.", alone.Message);
        Assert.IsEmpty(network.Asked);
    }

    // A preview reads what a run reads and plans as a run plans, then says what a run would send: the
    // duration and reason as planned, and the request itself. Nothing is sent, so a run after it
    // still activates the role.
    [TestMethod]
    public async Task A_preview_of_an_eligible_role_says_what_a_run_would_send_and_sends_nothing()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "global reader", null, " SOC's morning checks + hunts ", "1h"));

        StepOutcome preview = await step.PreviewAsync(Earlier, CancellationToken.None);

        Assert.AreEqual(("Would activate Global Reader for 1h.", true, false), (preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        Assert.AreEqual("duration 1h | reason SOC's morning checks + hunts", Facts(preview));
        Assert.AreEqual("HTTP request", preview.Draft!.Label.ToString());
        string[] request = preview.Draft.Text.Split('\n');
        Assert.AreEqual(("POST https://graph.microsoft.com/v1.0/roleManagement/directory/roleAssignmentScheduleRequests", "{"), (request[0], request[1]));

        // The reason as it reads: the request on the wire escapes its apostrophe and plus for a web page.
        Assert.Contains("  \"justification\": \"SOC's morning checks + hunts\",", request);
        Assert.Contains("\"startDateTime\": \"(set when sent)\"", preview.Draft.Text);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
        Assert.AreEqual("step.pim.activated", (await step.RunAsync(Earlier, CancellationToken.None)).Summary.Code);
    }

    // The reads a preview makes are the ones a run makes before it sends, in the same order.
    [TestMethod]
    [DataRow("global reader", DisplayName = "a role it would activate")]
    [DataRow("Security Administrator", DisplayName = "a role that requires approval")]
    [DataRow("Security Reader", DisplayName = "a role active already")]
    public async Task A_preview_makes_the_reads_a_run_makes_before_it_sends(string role)
    {
        using DemoNetwork other = new(clock, strict: true);
        using ProfileSessions otherSessions = new(DemoTenant.Parts(clock, other));
        PimStepRole asked = new(PimArea.Entra, role, null, "Morning checks", null);

        _ = await Step(asked).PreviewAsync(Earlier, CancellationToken.None);
        try
        {
            _ = await Step(asked, otherSessions).RunAsync(Earlier, CancellationToken.None);
        }
        catch (AuthException)
        {
            // A role that requires approval is sent, then fails the step: its reads are what is compared.
        }

        Assert.IsTrue(network.Asked.All(each => each.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
        Assert.AreEqual(string.Join(", ", other.Asked.TakeWhile(each => each.StartsWith("GET ", StringComparison.Ordinal))), string.Join(", ", network.Asked));
    }

    // A role whose policy requires approval: a run would send the request and stop at the step, so
    // the preview shows the request, says so as a warning, and names who approves it.
    [TestMethod]
    public async Task A_preview_of_a_role_that_requires_approval_shows_the_request_and_says_a_run_stops_there()
    {
        StepOutcome preview = await Step(new PimStepRole(PimArea.Entra, "Security Administrator", null, "Hunts", null)).PreviewAsync(Earlier, CancellationToken.None);

        Assert.AreEqual(("step.pim.would.request", true, true), (preview.Summary.Code, preview.Planned, preview.NeedsAttention));
        StringAssert.Contains(Facts(preview), "note Security Administrator requires approval", StringComparison.Ordinal);
        Assert.IsNotNull(preview.Draft);
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // Active already, or not held at all: a preview says what a run says, and is marked as a preview.
    [TestMethod]
    [DataRow("Security Reader", "step.pim.already", false)]
    [DataRow("Global Administrator", "step.pim.not.held", true)]
    public async Task A_preview_of_a_role_a_run_would_send_nothing_for_says_what_a_run_says(string role, string code, bool warns)
    {
        StepOutcome preview = await Step(new PimStepRole(PimArea.Entra, role, null, "Hunts", "1h")).PreviewAsync(Earlier, CancellationToken.None);

        Assert.AreEqual((code, true, warns, null), (preview.Summary.Code, preview.Planned, preview.NeedsAttention, preview.Draft));
    }

    // Where a run would fail before it sends anything, so does the preview, with the run's words.
    [TestMethod]
    [DataRow(PimArea.Azure, "Contributor", "1h", "step.pim.refused", "step.pim.ticket.hint", DisplayName = "a ticket required")]
    [DataRow(PimArea.Entra, "global reader", "23h", "step.pim.refused", null, DisplayName = "longer than the maximum")]
    public async Task A_preview_fails_where_the_policy_refuses_a_run_and_sends_nothing(PimArea area, string role, string duration, string code, string? hint)
    {
        AuthException refused = await Assert.ThrowsExactlyAsync<AuthException>(() => Step(new PimStepRole(area, role, null, "Deploy", duration)).PreviewAsync(Earlier, CancellationToken.None));

        Assert.AreEqual((code, hint), (refused.Code, refused.Hint?.Code));
        Assert.IsTrue(network.Asked.All(asked => asked.StartsWith("GET ", StringComparison.Ordinal)), string.Join(", ", network.Asked));
    }

    // A request a run sent that still waits for approval: a run would fail here, and so does the
    // preview, without the run's advice to re-run, which a preview doesn't offer.
    [TestMethod]
    public async Task A_preview_of_a_role_pending_approval_fails_as_a_run_would_and_sends_nothing_more()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "Security Administrator", null, "Hunts", null));
        _ = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));

        AuthException waits = await Assert.ThrowsExactlyAsync<AuthException>(() => step.PreviewAsync(Earlier, CancellationToken.None));

        Assert.AreEqual(("step.pim.waits", "step.pim.preview.waits.hint"), (waits.Code, waits.Hint?.Code));
        Assert.AreEqual(1, network.Asked.Count(asked => !asked.StartsWith("GET ", StringComparison.Ordinal)));
    }

    // An activation still being provisioned: a run would read the role again until it is active; a
    // preview says so at once, as a warning, and waits for nothing.
    [TestMethod]
    public async Task A_preview_of_an_activation_in_progress_says_so_at_once_and_sends_nothing_more()
    {
        using DemoNetwork slow = new(clock, strict: true, provisioning: TimeSpan.FromMinutes(2));
        using ProfileSessions slowSessions = new(DemoTenant.Parts(clock, slow));
        PimActivateStep step = Step(new PimStepRole(PimArea.Entra, "Global Reader", null, "Morning checks", "1h"), slowSessions);
        _ = await Assert.ThrowsExactlyAsync<AuthException>(() => Moving(step.RunAsync(Earlier, CancellationToken.None)));

        StepOutcome preview = await step.PreviewAsync(Earlier, CancellationToken.None);

        Assert.AreEqual(("Activation of Global Reader is in progress. No request sent.", true, true), (preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        Assert.AreEqual(1, slow.Asked.Count(asked => asked.StartsWith("POST ", StringComparison.Ordinal)));
    }

    private static Dictionary<string, StepOutcome> Earlier => [];

    private PimActivateStep Step(PimStepRole role, ProfileSessions? on = null) =>
        new("pim", Words.CloudTexts.StepRole.With(), Words.CloudTexts.StepRole.With(), [], role, (on ?? sessions).For(DemoTenant.Profile), clock);

    // The step works on the thread pool, so the made-up clock moves a little at a time and waits
    // for the work to catch up: one move past both reads again would fire them out of order.
    private async Task<T> Moving<T>(Task<T> running)
    {
        for (int tick = 0; tick < 600 && !running.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(0.5));
            await Task.Delay(2);
        }

        return await running;
    }

    private static string Facts(StepOutcome outcome) => string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label} {fact.Value}"));

    // Tells the time as the clock it wraps does, and cancels the run when it is asked: the step asks
    // its own clock first to confirm its plan, after every read and before anything is sent.
    private sealed class CancelOnConfirm(TimeProvider clock, CancellationTokenSource run) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            run.Cancel();
            return clock.GetUtcNow();
        }
    }
}
