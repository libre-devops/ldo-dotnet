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

    [TestMethod]
    public async Task A_role_that_cannot_be_planned_says_why()
    {
        PimActivateStep step = Step(new PimStepRole(PimArea.Azure, "Contributor", null, "Deploy", "1h"));

        AuthException refused = await Assert.ThrowsExactlyAsync<AuthException>(() => step.RunAsync(Earlier, CancellationToken.None));

        Assert.AreEqual("step.pim.refused", refused.Code);
        StringAssert.Contains(refused.Message, "Contributor requires ticket information.", StringComparison.Ordinal);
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
    }

    private static Dictionary<string, StepOutcome> Earlier => [];

    private PimActivateStep Step(PimStepRole role) =>
        new("pim", Words.CloudTexts.StepRole.With(), Words.CloudTexts.StepRole.With(), [], role, sessions.For(DemoTenant.Profile), clock);

    private static string Facts(StepOutcome outcome) => string.Join(" | ", outcome.Facts.Select(fact => $"{fact.Label} {fact.Value}"));
}
