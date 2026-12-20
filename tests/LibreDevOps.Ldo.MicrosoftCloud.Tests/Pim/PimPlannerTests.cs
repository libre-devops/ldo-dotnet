using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimPlannerTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly FakeCredential credential;
    private readonly ProfileSessions sessions;
    private readonly Steps steps = new();

    public PimPlannerTests()
    {
        credential = new FakeCredential(clock);
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(credential), UserAgent = "ldo-dotnet/test" });
    }

    private ProfileSession Session => sessions.For(Contoso);

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task Roles_are_planned_area_by_area_in_the_order_asked_then_sent_for_the_signed_in_person()
    {
        Dictionary<string, Standing> rows = await ReadAllAsync();
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3", "A5.1", "G2", "G3", "G4", "G9.2", "G5", "G6", "G7", "G10.1");
        PimAsk ask = Ask(PimAction.Activate, rows, "member of Contoso Platform Admins", "Security Reader", "Exchange Administrator", "Security Administrator", "Owner at sub-contoso-platform-prod");

        Plan<PimChange> plan = await Session.PimPlans.PlanAsync(ask, steps, CancellationToken.None);

        Assert.AreEqual(
            "Owner: WillChange 4h | Security Reader: AsAskedAlready | Exchange Administrator: LeftAlone WaitingForApproval | Security Administrator: WillChange 4h | member of Contoso Platform Admins: WillChange 8h",
            string.Join(" | ", plan.Rows.Select(Shown)));
        Assert.AreEqual(3, plan.ToChange);
        Assert.AreEqual(PlanCheck.Ready, plan.Check(clock));
        Assert.Contains("Security Administrator requires approval from Contoso Security Leads, bbbbbbbb-0000-0000-0000-000000000002. The request stays pending until approved.", plan.Rows[3].Notes);
        Assert.IsNotNull(plan.Rows[0].LinkedEligibilityId);

        network.Answer(HttpStatusCode.Created, """{"properties":{"status":"Provisioned"}}""")
            .Answer(HttpStatusCode.Created, """{"status":"PendingApproval"}""")
            .Answer(HttpStatusCode.Created, """{"status":"Provisioned"}""");
        int before = network.Sent.Count;
        ChangeReport<PimChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), Session.PimChanges, new Progress<ChangeProgress>(), CancellationToken.None);

        Assert.AreEqual("Changed WaitingForApproval Changed", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.HasCount(2, report.LeftAlone);
        for (int index = before; index < network.Sent.Count; index++)
        {
            Assert.Contains($"\"principalId\":\"{FakeCredential.ObjectId}\"", Encoding.UTF8.GetString(network.Sent[index].Body!.Value.Span));
        }
    }

    [TestMethod]
    public async Task Each_read_is_told_as_it_starts_and_ends()
    {
        Dictionary<string, Standing> rows = await ReadAllAsync();
        PimFixture.Queue(network, "G2", "G3", "G4", "G9.2");
        clock.Advance(TimeSpan.FromSeconds(1));

        await Session.PimPlans.PlanAsync(Ask(PimAction.Activate, rows, "Security Administrator"), steps, CancellationToken.None);

        Assert.AreEqual(
            "Principal Entra Started | Principal Entra Done | Roles Entra Started | Roles Entra Done | Settings Entra Started | Settings Entra Done",
            string.Join(" | ", steps.Seen.Select(step => $"{step.Kind} {step.Area} {step.State}")));
        Assert.AreEqual(rows["Security Administrator"].Key, steps.Seen[^1].Role);
        Assert.AreEqual(TimeSpan.Zero, steps.Seen[^1].Took);
    }

    [TestMethod]
    public async Task An_area_that_cannot_be_read_blocks_its_roles_with_the_reason_and_leaves_the_others()
    {
        Dictionary<string, Standing> rows = await ReadAllAsync();
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3", "A5.1", "F1");

        Plan<PimChange> plan = await Session.PimPlans.PlanAsync(Ask(PimAction.Activate, rows, "Owner at sub-contoso-platform-prod", "Security Administrator", "Global Reader"), steps, CancellationToken.None);

        Assert.AreEqual("WillChange CannotPlan CannotPlan", string.Join(' ', plan.Rows.Select(row => row.State)));
        Assert.AreEqual("pim.hint.scopes.entra", plan.Rows[1].Problem?.HintCode);
        Assert.AreEqual(ReadStepState.Failed, steps.Seen[^1].State);
        Assert.AreNotEqual(PlanCheck.Ready, plan.Check(clock));
    }

    [TestMethod]
    public async Task An_apps_sign_in_reads_nothing_and_plans_nothing()
    {
        credential.Payload = """{"oid":"0b0b0b0b-0000-0000-0000-00000000000a","idtyp":"app"}""";
        PimAsk ask = new(PimAction.Deactivate, [RoleKey.Of(PimArea.Groups, "member", "eeeeeeee-0000-0000-0000-000000000001")], string.Empty, null, null, null);

        Plan<PimChange> plan = await Session.PimPlans.PlanAsync(ask, steps, CancellationToken.None);

        Assert.AreEqual(("pim.principal.app", PlannedState.CannotPlan), (plan.Rows.Single().Problem?.Code, plan.Rows.Single().State));
        Assert.IsEmpty(network.Sent);
        Assert.AreEqual("Principal Groups Started | Principal Groups Failed", string.Join(" | ", steps.Seen.Select(step => $"{step.Kind} {step.Area} {step.State}")));
    }

    [TestMethod]
    public async Task A_role_no_longer_held_or_eligible_cannot_be_planned_and_one_asked_twice_is_planned_once()
    {
        PimFixture.Queue(network, "G2", "G1", "G1b", "G3", "G4");
        RoleKey gone = RoleKey.Of(PimArea.Entra, "dddddddd-0000-0000-0000-0000000000ff", "/");

        Plan<PimChange> plan = await Session.PimPlans.PlanAsync(new PimAsk(PimAction.Deactivate, [gone, gone], string.Empty, null, null, null), steps, CancellationToken.None);

        PimChange row = plan.Rows.Single();
        Assert.AreEqual(PlannedState.CannotPlan, row.State);
        Assert.AreEqual("dddddddd-0000-0000-0000-0000000000ff is no longer active or eligible for you.", row.Problem?.Text);
        Assert.AreEqual("Refresh your roles.", row.Problem?.Hint);
    }

    [TestMethod]
    public async Task A_deactivation_reads_no_settings()
    {
        Dictionary<string, Standing> rows = await ReadAllAsync();
        PimFixture.Queue(network, "G2", "G3", "G4");
        int before = network.Sent.Count;

        Plan<PimChange> plan = await Session.PimPlans.PlanAsync(Ask(PimAction.Deactivate, rows, "Security Reader", "Global Reader"), steps, CancellationToken.None);

        Assert.AreEqual(3, network.Sent.Count - before);
        Assert.AreEqual(PlannedState.AsAskedAlready, plan.Rows[1].State);
        Assert.DoesNotContain(PlanReadKind.Settings, steps.Seen.Select(step => step.Kind));
    }

    [TestMethod]
    public async Task An_ask_that_has_not_been_checked_is_refused()
    {
        PimAsk ask = new(PimAction.Activate, [], " ", null, null, null);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => Session.PimPlans.PlanAsync(ask, steps, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => Session.PimPlans.PlanAsync(null!, steps, CancellationToken.None));
    }

    [TestMethod]
    public void A_preview_shows_the_whole_address_and_the_body_with_its_start_left_to_the_send()
    {
        RequestPreview preview = Session.PimPlans.Preview(PimRoles.Change(PimRoles.Azure(), PimAction.Activate, TimeSpan.FromHours(1), linked: PimRoles.Schedule));

        Assert.AreEqual("PUT", preview.Method);
        Assert.AreEqual($"https://management.azure.com{PimRoles.Prod}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/00000000-0000-0000-0000-000000000000?api-version=2020-10-01", preview.Url.AbsoluteUri);
        Assert.Contains("\"startDateTime\":\"(set when sent)\"", preview.Json);
        Assert.IsEmpty(network.Sent);
    }

    private async Task<Dictionary<string, Standing>> ReadAllAsync()
    {
        PimFixture.Queue(network, "A1", "A1b", "A2", "A3", "G2", "G1", "G1b", "G3", "G4", "G5", "G8.3", "G8.1", "G8.2", "G6", "G7");
        Dictionary<string, Standing> rows = [];
        foreach (PimArea area in new[] { PimArea.Azure, PimArea.Entra, PimArea.Groups })
        {
            foreach (Standing role in (await Session.Pim.ReadAreaAsync(area, CancellationToken.None)).Roles)
            {
                rows[area == PimArea.Azure ? $"{role.Role} at {role.Scope}" : role.Name] = role;
            }
        }

        return rows;
    }

    private static PimAsk Ask(PimAction action, Dictionary<string, Standing> rows, params string[] names) =>
        new(action, [.. names.Select(name => rows[name].Key)], action == PimAction.Activate ? "Incident 42" : string.Empty, null, null, null);

    private static string Shown(PimChange row) =>
        $"{row.Name}: {row.State}" + (row.Why == LeftAloneWhy.None ? string.Empty : $" {row.Why}") + (row.Duration is { } span ? " " + Durations.Compact(span) : string.Empty);

    private sealed class Steps : IProgress<PlanReadStep>
    {
        private readonly Lock gate = new();

        public List<PlanReadStep> Seen { get; } = [];

        public void Report(PlanReadStep value)
        {
            lock (gate)
            {
                Seen.Add(value);
            }
        }
    }
}
