using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Entra;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Entra;

[TestClass]
public sealed class ConditionalAccessStepTests : IDisposable
{
    // Changed in the last day, the last week, the last month, long ago, and never dated, in each state.
    private const string Policies = """
        {"value": [
          {"id": "p1", "displayName": "Block legacy authentication", "state": "enabled", "createdDateTime": "2025-01-01T00:00:00Z", "modifiedDateTime": "2026-12-16T08:00:00Z"},
          {"id": "p2", "displayName": "Require MFA for admins", "state": "enabledForReportingButNotEnforced", "createdDateTime": "2026-12-12T09:00:00Z"},
          {"id": "p3", "displayName": "Guests accept the terms of use", "state": "disabled", "createdDateTime": "2025-06-01T00:00:00Z", "modifiedDateTime": "2026-11-30T09:00:00Z"},
          {"id": "p4", "displayName": "Block sign-ins from outside the UK", "state": "enabled", "createdDateTime": "2024-01-01T00:00:00Z", "modifiedDateTime": "2025-02-01T00:00:00Z"},
          {"id": "p5", "displayName": "Undated", "state": "enabled"}]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly ConditionalAccessReader reader;

    public ConditionalAccessStepTests() =>
        reader = new ConditionalAccessReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    // A policy never modified counts from when it was made; one with neither date is in no window.
    [TestMethod]
    public async Task It_lists_the_policies_created_or_modified_in_its_window_the_latest_first()
    {
        network.Answer(HttpStatusCode.OK, Policies);
        ConditionalAccessStep step = Step(HuntWindow.LastWeek, "any");

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("/v1.0/identity/conditionalAccess/policies", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual(("2 policies created or modified in the last 7 days, expected none.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Policy State Modified Created Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual("Block legacy authentication|enabled|2026-12-16T08:00:00Z|2025-01-01T00:00:00Z|p1", string.Join('|', outcome.Table.Rows[0]));
        Assert.AreEqual("Require MFA for admins|report-only||2026-12-12T09:00:00Z|p2", string.Join('|', outcome.Table.Rows[1]));
        Assert.IsEmpty(outcome.Facts);
        Assert.AreEqual((StepKind.Query, HuntWindow.LastWeek, "any"), (step.Kind, step.Window, step.State));
    }

    [TestMethod]
    [DataRow(HuntWindow.LastMonth, "any", "p1 p2 p3", "3 policies created or modified in the last 30 days, expected none.")]
    [DataRow(HuntWindow.LastMonth, "disabled", "p3", "1 disabled policy created or modified in the last 30 days, expected none.")]
    [DataRow(HuntWindow.LastMonth, "enabled", "p1", "1 enabled policy created or modified in the last 30 days, expected none.")]
    [DataRow(HuntWindow.LastWeek, "report-only", "p2", "1 report-only policy created or modified in the last 7 days, expected none.")]
    [DataRow(HuntWindow.LastDay, "any", "p1", "1 policy created or modified in the last 24 hours, expected none.")]
    [DataRow(HuntWindow.LastHour, "any", "", "No policies created or modified in the last hour.")]
    [DataRow(HuntWindow.LastDay, "disabled", "", "No disabled policies created or modified in the last 24 hours.")]
    public async Task It_lists_only_the_policies_in_the_state_and_window_asked_for(HuntWindow window, string state, string listed, string said)
    {
        network.Answer(HttpStatusCode.OK, Policies);

        StepOutcome outcome = await Step(window, state).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((listed, said, listed.Length > 0), (string.Join(' ', outcome.Table!.Rows.Select(row => row[4])), outcome.Summary.ToString(), outcome.NeedsAttention));
    }

    [TestMethod]
    public void Its_plan_says_how_far_back_which_state_and_what_it_expects()
    {
        Assert.AreEqual(
            "time range created or modified in the last 7 days|state all|expected none (warning if any found)",
            string.Join('|', Step(HuntWindow.LastWeek, "any").Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("state report-only", $"{Step(HuntWindow.LastWeek, "report-only").Plan[1].Label} {Step(HuntWindow.LastWeek, "report-only").Plan[1].Value}");
    }

    [TestMethod]
    public void A_state_it_doesnt_take_is_refused() =>
        Assert.AreEqual("state", Assert.ThrowsExactly<ArgumentException>(() => Step(HuntWindow.LastWeek, "on")).ParamName);

    // As the Conditional Access page says it: what the sign-in needs.
    [TestMethod]
    public async Task A_refusal_says_what_the_sign_in_needs_as_the_conditional_access_page_does()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Authorization_RequestDenied", "message": "Insufficient privileges to complete the operation."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step(HuntWindow.LastWeek, "any").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("ca.hint.scope", 403), (refused.Hint?.Code, refused.Status));
    }

    // More policies than it lists: all are counted, the latest listed, and it says so.
    [TestMethod]
    public async Task More_policies_than_it_lists_are_counted_and_the_latest_are_listed()
    {
        StringBuilder policies = new();
        for (int place = 0; place <= ConditionalAccessStep.MostRows; place++)
        {
            string changed = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero).AddSeconds(place).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            policies.Append(place == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"id": "p{{place}}", "displayName": "Policy {{place}}", "state": "enabled", "createdDateTime": "{{changed}}"}""");
        }

        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{policies}}]}""");

        StepOutcome outcome = await Step(HuntWindow.LastWeek, "any").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("501 policies created or modified in the last 7 days, expected none.", outcome.Summary.ToString());
        Assert.HasCount(ConditionalAccessStep.MostRows, outcome.Table!.Rows);
        Assert.AreEqual("p500", outcome.Table.Rows[0][4]);
        Assert.AreEqual("showing first 500 of 501 policies, most recent first", $"{outcome.Facts.Single().Label} {outcome.Facts.Single().Value}");
    }

    private ConditionalAccessStep Step(HuntWindow window, string state) =>
        new("policies", Words("Q"), Words("P"), reader, clock, [], window, state);

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));
}
