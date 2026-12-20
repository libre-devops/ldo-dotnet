using System.Globalization;
using System.Net;
using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Detections;
using LibreDevOps.Ldo.MicrosoftCloud.Graph;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Detections;

[TestClass]
public sealed class DetectionsStepTests : IDisposable
{
    // One rule in each state, and one in the legacy shape that a person turned off.
    private const string Rules = """
        {"value": [
          {"id": "7506", "displayName": "Certutil download", "status": "enabled", "lastModifiedBy": "avery.quinn@contoso.example", "lastModifiedDateTime": "2026-12-04T09:30:00Z",
           "detectionAction": {"alertTemplate": {"title": "Certutil download", "severity": "medium"}}},
          {"id": "7514", "displayName": "Encoded command from an Office app", "status": "autoDisabled", "lastModifiedBy": "jordan.blake@contoso.example", "lastModifiedDateTime": "2026-12-13T09:30:00Z",
           "detectionAction": {"alertTemplate": {"title": "Office spawned encoded PowerShell", "severity": "high"}}},
          {"id": "7523", "displayName": "RDP from outside the estate", "status": "disabled", "lastModifiedBy": "sam.okafor@contoso.example", "lastModifiedDateTime": "2026-11-26T09:30:00Z",
           "detectionAction": {"alertTemplate": {"title": "RDP from outside", "severity": "low"}}},
          {"id": "6120", "displayName": "Kiosk USB mass storage", "isEnabled": false, "lastModifiedBy": "priya.natarajan@contoso.example",
           "detectionAction": {"alertTemplate": {"title": "USB storage on a kiosk", "severity": "medium"}}}]}
        """;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();
    private readonly DetectionRuleReader reader;

    public DetectionsStepTests() =>
        reader = new DetectionRuleReader(new ApiClient(GraphApi.Options(GraphApi.PublicCloud, "ldo-dotnet/0.1.0"), network, new FakeTokens(clock), clock));

    public void Dispose() => network.Dispose();

    // Graph no longer says why Defender turned a rule off: the step says what that usually means.
    [TestMethod]
    public async Task It_lists_the_rules_defender_turned_off_itself_and_says_what_that_means()
    {
        network.Answer(HttpStatusCode.OK, Rules);
        DetectionsStep step = Step("auto-disabled");

        StepOutcome outcome = await step.RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("/beta/security/rules/detectionRules", network.Sent.Single().Url.AbsolutePath);
        Assert.AreEqual(("1 auto-disabled rule found, expected none.", true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual("Rule Status Severity Alert Modified Modified by Id", string.Join(' ', outcome.Table!.Columns));
        Assert.AreEqual(
            "Encoded command from an Office app|auto-disabled|high|Office spawned encoded PowerShell|2026-12-13T09:30:00Z|jordan.blake@contoso.example|7514",
            string.Join('|', outcome.Table.Rows.Single()));
        StepFact note = outcome.Facts.Single();
        Assert.AreEqual((CloudTexts.DetectionsStepNoteLabel.Id, CloudTexts.DetectionsStepAutoNote.Format()), (note.Label.Code, note.Value));
        Assert.AreEqual((StepKind.Query, "auto-disabled"), (step.Kind, step.Status));
    }

    // Disabled takes the legacy rules a person turned off too; any is either, never an enabled
    // rule. The rules are listed by name, as the Detections page lists them.
    [TestMethod]
    [DataRow("disabled", "6120 7523", "2 disabled rules found, expected none.", false)]
    [DataRow("any", "7514 6120 7523", "3 auto-disabled or disabled rules found, expected none.", true)]
    public async Task It_lists_only_the_rules_in_the_state_asked_for(string status, string listed, string said, bool noted)
    {
        network.Answer(HttpStatusCode.OK, Rules);

        StepOutcome outcome = await Step(status).RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual((listed, said, true, noted), (string.Join(' ', outcome.Table!.Rows.Select(row => row[6])), outcome.Summary.ToString(), outcome.NeedsAttention, outcome.Facts.Count > 0));
        IReadOnlyList<string> legacy = outcome.Table.Rows.Single(row => row[6] == "6120");
        Assert.AreEqual(("disabled", string.Empty), (legacy[1], legacy[4]), "A legacy rule turned off is disabled, and with no date, none is shown.");
    }

    [TestMethod]
    public async Task No_rule_in_the_state_asked_for_is_said_and_needs_no_look()
    {
        network.Answer(HttpStatusCode.OK, """{"value": [{"id": "1", "displayName": "On", "status": "enabled"}, {"id": "2", "displayName": "Unknown"}]}""");

        StepOutcome outcome = await Step("any").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual(("No auto-disabled or disabled rules.", false), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.IsEmpty(outcome.Table!.Rows);
        Assert.IsEmpty(outcome.Facts);
    }

    [TestMethod]
    public void Its_plan_says_which_rules_and_what_it_expects()
    {
        Assert.AreEqual("status auto-disabled|expected none (warning if any found)", string.Join('|', Step("auto-disabled").Plan.Select(fact => $"{fact.Label} {fact.Value}")));
        Assert.AreEqual("status disabled", $"{Step("disabled").Plan[0].Label} {Step("disabled").Plan[0].Value}");
        Assert.AreEqual("status auto-disabled or disabled", $"{Step("any").Plan[0].Label} {Step("any").Plan[0].Value}");
        Assert.AreEqual("auto-disabled", new DetectionsStep("rules", Words("Q"), Words("P"), reader, []).Status);
    }

    [TestMethod]
    public void A_status_it_doesnt_take_is_refused() =>
        Assert.AreEqual("status", Assert.ThrowsExactly<ArgumentException>(() => Step("enabled")).ParamName);

    // As the Detections page says it: what the sign-in needs.
    [TestMethod]
    public async Task A_refusal_says_what_the_sign_in_needs_as_the_detections_page_does()
    {
        network.Answer(HttpStatusCode.Forbidden, """{"error": {"code": "Forbidden", "message": "Missing role permissions on the request."}}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step("auto-disabled").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None));

        Assert.AreEqual(("detections.hint.scope", 403), (refused.Hint?.Code, refused.Status));
    }

    // More rules than it lists: all are counted, the first listed, and it says so.
    [TestMethod]
    public async Task More_rules_than_it_lists_are_counted_and_it_says_so()
    {
        StringBuilder rules = new();
        for (int place = 0; place <= DetectionsStep.MostRows; place++)
        {
            rules.Append(place == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"id": "r{{place}}", "displayName": "Rule {{place}}", "status": "disabled"}""");
        }

        network.Answer(HttpStatusCode.OK, $$"""{"value": [{{rules}}]}""");

        StepOutcome outcome = await Step("disabled").RunAsync(new Dictionary<string, StepOutcome>(), CancellationToken.None);

        Assert.AreEqual("501 disabled rules found, expected none.", outcome.Summary.ToString());
        Assert.HasCount(DetectionsStep.MostRows, outcome.Table!.Rows);
        Assert.AreEqual("showing first 500 of 501 rules, by name", $"{outcome.Facts.Single().Label} {outcome.Facts.Single().Value}");
    }

    private DetectionsStep Step(string status) => new("rules", Words("Q"), Words("P"), reader, [], status);

    private static Phrase Words(string text) => CoreTexts.Written.With(new TextValue("text", text));
}
