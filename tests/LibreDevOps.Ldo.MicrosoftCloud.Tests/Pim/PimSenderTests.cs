using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Clouds;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class PimSenderTests : IDisposable
{
    private static readonly TenantProfile Contoso = new("contoso", FakeCredential.TenantId, SignInMethod.Interactive, Cloud.Public) { ClientId = "c" };
    private readonly FakeTimeProvider clock = new(PimRoles.Noon);
    private readonly FakeTransport network = new();
    private readonly ProfileSessions sessions;

    public PimSenderTests() =>
        sessions = new ProfileSessions(new EngineParts { Clock = clock, Transport = network, Credentials = new FakeCredentials(new FakeCredential(clock)), UserAgent = "ldo-dotnet/test" });

    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }

    [TestMethod]
    public async Task An_activation_is_stamped_when_it_is_sent_not_when_it_was_planned()
    {
        network.Answer(HttpStatusCode.Created, """{"id":"q9","status":"Provisioned"}""");
        Plan<PimChange> plan = Plan(PimRoles.Change(PimRoles.Entra(), PimAction.Activate, TimeSpan.FromHours(1)));
        clock.Advance(TimeSpan.FromSeconds(73));

        ChangeRow<PimChange> row = (await RunAsync(plan)).Rows.Single();

        Assert.AreEqual(new ChangeOutcome(ChangeResult.Changed, "Provisioned", null), row.Outcome);
        Assert.AreEqual("POST https://graph.microsoft.com/v1.0/roleManagement/directory/roleAssignmentScheduleRequests", $"{network.Sent[0].Method} {network.Sent[0].Url}");
        Assert.Contains("\"startDateTime\":\"2026-09-24T12:01:13Z\"", Body(0));
        Assert.StartsWith("Bearer eyJ", network.Sent[0].Authorization ?? string.Empty);
    }

    [TestMethod]
    [DataRow("Denied", ChangeResult.Failed)]
    [DataRow("adminDenied", ChangeResult.Failed)]
    [DataRow("FailedAsResourceIsLocked", ChangeResult.Failed)]
    [DataRow("Canceled", ChangeResult.Failed)]
    [DataRow("Revoked", ChangeResult.Failed)]
    [DataRow("TimedOut", ChangeResult.Failed)]
    [DataRow("Invalid", ChangeResult.Failed)]
    [DataRow("PendingApproval", ChangeResult.WaitingForApproval)]
    [DataRow("pendingadmindecision", ChangeResult.WaitingForApproval)]
    [DataRow("Granted", ChangeResult.Changed)]
    [DataRow("PendingProvisioning", ChangeResult.Changed)]
    [DataRow("", ChangeResult.Changed)]
    public void What_an_activations_status_means(string status, ChangeResult result)
    {
        ChangeOutcome outcome = PimSender.Outcome(PimRoles.Change(PimRoles.Entra(), PimAction.Activate), status);

        Assert.AreEqual(result, outcome.Result);
        Assert.AreEqual(status, outcome.ServiceStatus);
        Assert.AreEqual(result == ChangeResult.Failed ? $"Request for Security Administrator returned status {status}." : null, outcome.Problem?.Text);
    }

    [TestMethod]
    [DataRow("Revoked", ChangeResult.Changed)]
    [DataRow("pendingRevocation", ChangeResult.Changed)]
    [DataRow("Denied", ChangeResult.Failed)]
    [DataRow("Provisioned", ChangeResult.Changed)]
    public void A_deactivation_answered_revoked_worked(string status, ChangeResult result) =>
        Assert.AreEqual(result, PimSender.Outcome(PimRoles.Change(PimRoles.Entra(), PimAction.Deactivate), status).Result);

    [TestMethod]
    public async Task An_azure_request_reads_its_status_from_its_properties_and_has_a_new_name_each_time()
    {
        network.Answer(HttpStatusCode.Created, """{"properties":{"status":"PendingApproval"}}""").Answer(HttpStatusCode.Created, """{"properties":{"status":"Provisioned"}}""");
        PimChange change = PimRoles.Change(PimRoles.Azure(), PimAction.Activate, TimeSpan.FromHours(1), linked: PimRoles.Schedule);

        ChangeReport<PimChange> first = await RunAsync(Plan(change));
        ChangeReport<PimChange> second = await RunAsync(Plan(change));

        Assert.AreEqual(ChangeResult.WaitingForApproval, first.Rows[0].Outcome.Result);
        Assert.AreEqual(ChangeResult.Changed, second.Rows[0].Outcome.Result);
        Assert.AreEqual("PUT", network.Sent[0].Method);
        Assert.StartsWith($"https://management.azure.com{PimRoles.Prod}/providers/Microsoft.Authorization/roleAssignmentScheduleRequests/", network.Sent[0].Url.AbsoluteUri);
        Assert.EndsWith("?api-version=2020-10-01", network.Sent[0].Url.AbsoluteUri);
        Assert.AreNotEqual(network.Sent[0].Url, network.Sent[1].Url);
    }

    [TestMethod]
    public async Task A_refused_status_fails_the_row_and_the_rest_are_not_attempted()
    {
        network.Answer(HttpStatusCode.Created, """{"status":"Denied"}""");

        ChangeReport<PimChange> report = await RunAsync(Plan(PimRoles.Change(PimRoles.Entra(), PimAction.Activate, TimeSpan.FromHours(1)), PimRoles.Change(PimRoles.Group(), PimAction.Activate, TimeSpan.FromHours(1))));

        Assert.AreEqual("Failed NotAttempted", string.Join(' ', report.Rows.Select(row => row.Outcome.Result)));
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_refusal_with_a_marker_gets_its_hint_even_over_the_areas()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error":{"code":"RoleAssignmentRequestPolicyValidationFailed","message":"The following policy rules failed: [\"JustificationRule\"]"}}""");

        Problem problem = (await RunAsync(Plan(PimRoles.Change(PimRoles.Entra(), PimAction.Activate, TimeSpan.FromHours(1))))).Rows[0].Outcome.Problem!;

        Assert.AreEqual("The reason doesn't meet the role's requirements.", problem.Hint);
        Assert.AreEqual("pim.refused.reason", problem.HintCode);
        Assert.AreEqual(403, problem.Status);
    }

    [TestMethod]
    [DataRow("MfaRule", "pim.refused.mfa")]
    [DataRow("acrsvalidationfailed", "pim.refused.context")]
    [DataRow("ActiveDurationTooShort", "pim.refused.too.soon")]
    [DataRow("RoleAssignmentExists", "pim.refused.exists")]
    [DataRow("PendingRoleAssignmentRequest", "pim.refused.pending")]
    [DataRow("TicketingRule", "pim.refused.ticket")]
    [DataRow("ExpirationRule", "pim.refused.expiration")]
    [DataRow("ExpirationRule MfaRule", "pim.refused.mfa")]
    public void The_first_marker_in_the_tables_order_wins(string said, string hint)
    {
        ApiException refused = new(new Phrase(new TextEntry("t", "Graph PIM: HTTP 400 " + said), [])) { Api = "Graph PIM", Status = 400 };

        Assert.AreEqual(hint, PimSender.Explained(PimArea.Entra, refused).HintCode);
    }

    [TestMethod]
    public void A_refusal_with_no_marker_gets_the_areas_hint_or_keeps_its_own()
    {
        ApiException forbidden = new(new Phrase(new TextEntry("t", "HTTP 403 Forbidden"), []), new Phrase(new TextEntry("own", "Its own."), [])) { Api = "x", Status = 403 };

        Assert.AreEqual(CloudTexts.PimHintScopes.Id, PimSender.Explained(PimArea.Groups, forbidden).HintCode);
        Assert.AreEqual("own", PimSender.Explained(PimArea.Azure, forbidden).HintCode);
    }

    [TestMethod]
    [DataRow(PimArea.Entra, SignInMethod.AzureCli, "pim.hint.scopes")]
    [DataRow(PimArea.Groups, SignInMethod.AzureCli, "pim.hint.scopes")]
    [DataRow(PimArea.Entra, SignInMethod.Interactive, "pim.hint.scopes.entra")]
    [DataRow(PimArea.Groups, SignInMethod.Interactive, "pim.hint.scopes.groups")]
    [DataRow(PimArea.Azure, SignInMethod.Interactive, "own")]
    public void A_refusal_gets_the_hint_for_how_the_profile_signs_in(PimArea area, SignInMethod signIn, string hint)
    {
        ApiException forbidden = new(new Phrase(new TextEntry("t", "HTTP 403 Forbidden"), []), new Phrase(new TextEntry("own", "Its own."), [])) { Api = "x", Status = 403 };

        Assert.AreEqual(hint, PimSender.Explained(area, forbidden, signIn).HintCode);
    }

    [TestMethod]
    public async Task A_server_error_is_not_sent_again()
    {
        network.Answer(HttpStatusCode.ServiceUnavailable, """{"error":{"code":"Busy","message":"later"}}""");

        ChangeReport<PimChange> report = await RunAsync(Plan(PimRoles.Change(PimRoles.Group(), PimAction.Deactivate)));

        Assert.AreEqual(ChangeResult.Failed, report.Rows[0].Outcome.Result);
        Assert.HasCount(1, network.Sent);
    }

    [TestMethod]
    public async Task A_request_taken_whose_answer_cannot_be_read_says_so()
    {
        network.Answer(HttpStatusCode.Created, "not json");

        ChangeRow<PimChange> row = (await RunAsync(Plan(PimRoles.Change(PimRoles.Group(), PimAction.Deactivate)))).Rows[0];

        Assert.AreEqual(ChangeResult.AcceptedAnswerUnread, row.Outcome.Result);
    }

    private Plan<PimChange> Plan(params PimChange[] changes) => new(changes, clock.GetUtcNow(), default);

    private Task<ChangeReport<PimChange>> RunAsync(Plan<PimChange> plan) =>
        ChangeRunner.RunAsync(plan.Confirm(clock), sessions.For(Contoso).PimChanges, new Progress<ChangeProgress>(), CancellationToken.None);

    private string Body(int index) => Encoding.UTF8.GetString(network.Sent[index].Body!.Value.Span);
}
