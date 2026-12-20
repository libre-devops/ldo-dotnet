using System.Diagnostics;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using LibreDevOps.Ldo.Testing.Tracing;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepTrialsTests : IDisposable
{
    // A step of each kind, each waiting for one before it, as a runbook's cards hold them.
    private const string Every = /*lang=json,strict*/ """
        {
          "every": {
            "name": "Every kind",
            "inputs": [{ "as": "device", "kind": "device" }, { "as": "user", "kind": "user" }, { "as": "incident", "kind": "incident", "optional": true }],
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "pim", "kind": "pim", "after": ["sign-in"], "area": "entra", "role": "Security Reader", "reason": "Daily checks" },
              { "id": "roles", "kind": "pim-read", "after": ["pim"] },
              { "id": "processes", "kind": "hunt", "after": ["pim"], "name": "Processes on the device", "window": "24h", "query": "DeviceProcessEvents | where DeviceName =~ device" },
              { "id": "queue", "kind": "incidents", "after": ["pim"] },
              { "id": "alerts", "kind": "alerts", "after": ["pim"] },
              { "id": "quiet", "kind": "devices", "after": ["pim"], "older_than": "30d" },
              { "id": "secrets", "kind": "expiry", "after": ["pim"] },
              { "id": "requests", "kind": "approvals", "after": ["pim"] },
              { "id": "tables", "kind": "ingestion", "after": ["pim"] },
              { "id": "posture", "kind": "defender-for-cloud", "after": ["pim"] },
              { "id": "check", "kind": "jira-check", "after": ["pim"] },
              { "id": "mailbox", "kind": "manual", "after": ["pim"], "instructions": "Open the SOC mailbox." },
              { "id": "comment", "kind": "jira", "after": ["processes"], "only_if": { "step": "processes", "found": "some" }, "issue": "SOC-1051", "comment": "Checked {user}'s device {device} on {date}." },
              { "id": "raise", "kind": "jira-issue", "after": ["queue"], "project": "SOC", "summary": "Look at {incident}" },
              { "id": "raise-all", "kind": "jira-issue", "after": ["queue"], "project": "SOC" }
            ]
          }
        }
        """;

    private readonly TryTenant tenant = new();

    public void Dispose() => tenant.Dispose();

    // Decided by what the step does, not by its kind: a kind added later that only reads is run.
    [TestMethod]
    public void A_step_that_only_reads_is_run_one_that_changes_something_previewed_and_a_manual_check_or_the_sign_in_neither()
    {
        RunbookSettings every = TryTenant.Runbook(Every);

        string ways = string.Join(' ', every.Steps.Select(step => $"{step.Basics.Id}:{tenant.Trials.WayOf(every, step)}"));

        Assert.AreEqual(
            "sign-in:None pim:Preview roles:Run processes:Run queue:Run alerts:Run quiet:Run secrets:Run requests:Run tables:Run posture:Run check:Run mailbox:None comment:Preview raise:Preview raise-all:Preview",
            ways);
        Assert.AreEqual(
            (TrialWay.Run, TrialWay.Preview, TrialWay.None),
            (StepTrials.WayOf(FakeStep.Passing("new-kind")), StepTrials.WayOf(new Kind(changes: true)), StepTrials.WayOf(new Kind(asks: true))));
    }

    // Without a Jira site, a Jira step only says where to add one: it sends nothing, so it is run.
    [TestMethod]
    public void Without_a_jira_site_a_jira_step_is_run_to_say_where_to_add_one()
    {
        StepTrials trials = new(tenant.Session, null, tenant.Clock);
        RunbookSettings every = TryTenant.Runbook(Every);

        Assert.AreEqual((TrialWay.Run, TrialWay.Run), (trials.WayOf(every, every.Steps.Single(step => step.Basics.Id == "comment")), trials.WayOf(every, every.Steps.Single(step => step.Basics.Id == "raise"))));
    }

    // The runbook's own sign-in, then the step as the card has it: what it waits for and runs only if
    // are left out, as none of those steps runs in a try.
    [TestMethod]
    public void A_try_is_the_runbooks_own_sign_in_then_the_step_waiting_for_it_alone()
    {
        RunbookSettings every = TryTenant.Runbook(Every);

        Runbook runbook = tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "processes"));

        Assert.AreEqual(("try.every.processes", "Every kind"), (runbook.Id, runbook.Name.ToString()));
        Assert.AreEqual("sign-in | step", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.AreEqual(("Sign in to Azure", "Processes on the device"), (runbook.Steps[0].Name.ToString(), runbook.Steps[1].Name.ToString()));
        Assert.AreEqual(StepTrials.SignInId, runbook.Steps[1].DependsOn.Single());
        Assert.IsNull(runbook.OnlyIf(StepTrials.StepId));
    }

    // A runbook with no sign-in yet is tried after one all the same: every step needs the profile signed in.
    [TestMethod]
    public void A_runbook_with_no_sign_in_yet_is_tried_after_one()
    {
        RunbookSettings alone = TryTenant.Runbook("""{"d":{"name":"D","steps":[{"id":"queue","kind":"incidents"}]}}""");

        Runbook runbook = tenant.Trials.Build(alone, alone.Steps[0]);

        Assert.AreEqual("sign-in step", string.Join(' ', runbook.Steps.Select(step => step.Id)));
        Assert.AreEqual((StepKind.SignIn, StepKind.Query), (runbook.Steps[0].Kind, runbook.Steps[1].Kind));
    }

    // A record runs once the checks it records have: none run in a try, so it waits for nothing.
    [TestMethod]
    public void A_jira_step_that_records_checks_waits_for_nothing_and_records_none()
    {
        RunbookSettings every = TryTenant.Runbook(Every);

        Runbook runbook = tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "comment"));

        Assert.AreEqual("sign-in step", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.IsEmpty(runbook.Steps[1].DependsOn);
        Assert.IsTrue(runbook.Steps[1].Records);
        Assert.IsNull(runbook.OnlyIf(StepTrials.StepId));
    }

    // Only what the step names is asked for, in the runbook's order: what a hunt's query calls, what a
    // Jira step's text holds in braces, and everything for a new issue whose summary names nothing.
    [TestMethod]
    public void Only_what_the_runbook_asks_for_that_the_step_uses_is_asked_for()
    {
        RunbookSettings every = TryTenant.Runbook(Every);

        string Used(string id) => string.Join(' ', StepTrials.Used(every, every.Steps.Single(step => step.Basics.Id == id)).Select(input => input.Name));

        Assert.AreEqual("device", Used("processes"));
        Assert.AreEqual("device user", Used("comment"));
        Assert.AreEqual("incident", Used("raise"));
        Assert.AreEqual("device user incident", Used("raise-all"));
        Assert.AreEqual(string.Empty, Used("queue"));
        Assert.AreEqual("device", string.Join(' ', tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "processes")).Inputs.Asked.Select(input => input.Name)));
        Assert.IsEmpty(tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "queue")).Inputs.Asked);
    }

    [TestMethod]
    public void The_lists_a_step_is_given_are_read_from_its_settings_and_a_step_with_none_has_none()
    {
        RunbookSettings given = TryTenant.Runbook(Given);

        Assert.AreEqual("flagged:alerts seen:queue", string.Join(' ', StepTrials.Lists(given.Steps[^1]).Select(list => $"{list.Name}:{list.Step}")));
        Assert.IsEmpty(StepTrials.Lists(given.Steps[1]));
    }

    // A hunt on the made-up tenant, after its sign-in: its rows, every one, as a run gives them. The
    // try is traced as a run is, under its own name.
    [TestMethod]
    public async Task A_hunt_tried_on_its_own_signs_in_and_runs_on_the_made_up_tenant_traced_as_a_run()
    {
        using SpanRecorder spans = new(RunbookRunner.SourceName);
        RunbookSettings daily = TryTenant.Runbook(RunbookSettingsTests.DailyChecks);
        Runbook runbook = tenant.Trials.Build(daily, daily.Steps.Single(step => step.Basics.Id == "updates"));
        List<StepReport> told = [];

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, report => { lock (told) { told.Add(report); } }, CancellationToken.None));

        Assert.AreEqual("Succeeded Succeeded", string.Join(' ', ended.Select(report => report.State)));
        Assert.AreEqual("Signed in as Avery Quinn.", ended[0].Outcome!.Summary.ToString());
        StepOutcome found = ended[1].Outcome!;
        Assert.AreEqual(("LT-CON-0142 LT-CON-0087 WS-CON-0019", true, false), (string.Join(' ', found.Table!.Rows.Select(row => row[0])), found.NeedsAttention, found.Planned));
        Assert.IsTrue(told.Any(report => report is { StepId: StepTrials.StepId, State: StepState.Running }), "Told as it started.");
        Activity root = spans.Named("try.windows-11-daily-checks.updates");
        Assert.AreEqual((root.SpanId, root.SpanId), (spans.Named(StepTrials.SignInId).ParentSpanId, spans.Named(StepTrials.StepId).ParentSpanId));
        Assert.IsNull(root.GetTagItem("ldo.preview"));
    }

    // Run step on an HTTP request's card: it only reads, so it is run, waiting for no sign-in, as
    // it signs in to its own API; what it is given is only what its path and query name.
    [TestMethod]
    public async Task An_http_request_tried_on_its_own_waits_for_no_sign_in_and_lists_its_rows()
    {
        RunbookSettings review = TryTenant.Runbook("""
            {"review":{"name":"Change review","inputs":[{"as":"site","kind":"text"},{"as":"device","kind":"device"}],"steps":[
              {"id":"sign-in","kind":"sign-in"},
              {"id":"queue","kind":"incidents","after":["sign-in"]},
              {"id":"changes","kind":"http","after":["queue"],"only_if":{"step":"queue","found":"some"},"api":"cmdb","path":"v1/changes","query":{"site":"{site}"},"rows":"items","columns":["id","device"]}]}}
            """);
        StepSettings changes = review.Steps[^1];

        Runbook runbook = tenant.Trials.Build(review, changes);
        runbook.Inputs.Give(new Dictionary<string, string> { ["site"] = "NYC" });
        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, CancellationToken.None));

        Assert.AreEqual(TrialWay.Run, tenant.Trials.WayOf(review, changes));
        Assert.AreEqual("sign-in step", string.Join(" | ", runbook.Stages.Select(stage => string.Join(' ', stage.Select(step => step.Id)))));
        Assert.IsEmpty(runbook.Steps[1].DependsOn);
        Assert.IsNull(runbook.OnlyIf(StepTrials.StepId));
        Assert.AreEqual("site", string.Join(' ', StepTrials.Used(review, changes).Select(input => input.Name)));
        Assert.AreEqual(StepState.Succeeded, ended[1].State, ended[1].Error?.Message);
        Assert.AreEqual("CHG0041023:kiosk-07.contoso.example CHG0041024:mac-con-0005.contoso.example", string.Join(' ', ended[1].Outcome!.Table!.Rows.Select(row => $"{row[0]}:{row[1]}")));
        Assert.Contains("GET cmdb.contoso.example/api/v1/changes?site=NYC", tenant.Network.Asked);
    }

    // As in a run where the step it comes from didn't run: the list is empty, and the hunt says so.
    [TestMethod]
    public async Task A_hunt_given_lists_by_steps_before_it_runs_with_them_empty_and_says_so()
    {
        RunbookSettings given = TryTenant.Runbook(Given);
        Runbook runbook = tenant.Trials.Build(given, given.Steps[^1]);

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, CancellationToken.None));

        StepOutcome outcome = ended[1].Outcome!;
        Assert.AreEqual(StepState.Succeeded, ended[1].State);
        Assert.AreEqual(
            "flagged: empty list (alerts didn't run)|seen: empty list (queue didn't run)",
            string.Join('|', outcome.Facts.Select(fact => fact.Value).Where(said => said.Contains("empty list", StringComparison.Ordinal))));
        Assert.AreEqual(CloudTexts.HuntingUsedNothing.Format(new TextValue("name", "flagged"), new TextValue("step", "alerts")), outcome.Facts.First(fact => fact.Value.StartsWith("flagged", StringComparison.Ordinal)).Value);
    }

    // A comment is previewed: the site is read as a run reads it, and the comment shown as it would be
    // sent, with what was typed for it. Nothing is added to the issue.
    [TestMethod]
    public async Task A_jira_comment_tried_on_its_own_is_previewed_with_what_was_typed_and_nothing_is_sent()
    {
        using SpanRecorder spans = new(RunbookRunner.SourceName);
        RunbookSettings every = TryTenant.Runbook(Every);
        Runbook runbook = tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "comment"));
        runbook.Inputs.Give(new Dictionary<string, string> { ["device"] = "LT-CON-0142", ["user"] = "avery.quinn@contoso.example" });

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, CancellationToken.None));

        StepOutcome planned = ended[1].Outcome!;
        Assert.AreEqual((StepState.Succeeded, true), (ended[1].State, planned.Planned));
        Assert.Contains("Checked avery.quinn@contoso.example's device LT-CON-0142 on 2026-12-15.", planned.Draft!.Text);
        Assert.IsEmpty(tenant.Network.Jira.CommentsOn("SOC-1051"));
        Assert.IsTrue(spans.Named("try.every.comment").GetTagItem("ldo.preview") is true);
    }

    // An activation is previewed: the role's policy and eligibility are read, and nothing is asked of PIM.
    [TestMethod]
    public async Task A_pim_activation_tried_on_its_own_is_previewed_and_asks_pim_for_nothing()
    {
        RunbookSettings every = TryTenant.Runbook(Every);
        Runbook runbook = tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "pim"));

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, CancellationToken.None));

        Assert.AreEqual((StepState.Succeeded, true), (ended[1].State, ended[1].Outcome!.Planned));
        Assert.IsTrue(tenant.Network.Asked.Any(asked => asked.StartsWith("GET", StringComparison.Ordinal)), "Read as a run reads.");
        Assert.IsFalse(tenant.Network.Asked.Any(asked => !asked.StartsWith("GET", StringComparison.Ordinal)), string.Join('\n', tenant.Network.Asked));
    }

    // A runbook set to run on another profile stops at its sign-in in a try, as its run would.
    [TestMethod]
    public async Task A_runbook_set_to_another_profile_stops_at_its_sign_in()
    {
        RunbookSettings elsewhere = TryTenant.Runbook("""{"d":{"name":"D","steps":[{"id":"sign-in","kind":"sign-in","profile":"contoso-soc"},{"id":"queue","kind":"incidents","after":["sign-in"]}]}}""");
        Runbook runbook = tenant.Trials.Build(elsewhere, elsewhere.Steps[1]);

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, CancellationToken.None));

        Assert.AreEqual("Failed Skipped", string.Join(' ', ended.Select(report => report.State)));
        Assert.AreEqual(CloudTexts.StepOtherProfile.Id, ((LdoException)ended[0].Error!).What.Code);
    }

    // Each change is told as it happens, and the token stops the step: nothing more is read.
    [TestMethod]
    public async Task A_try_cancelled_stops_where_it_is()
    {
        RunbookSettings every = TryTenant.Runbook(Every);
        Runbook runbook = tenant.Trials.Build(every, every.Steps.Single(step => step.Basics.Id == "queue"));
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        IReadOnlyList<StepReport> ended = await tenant.Until(tenant.Trials.RunAsync(runbook, _ => { }, stop.Token));

        Assert.IsFalse(ended.Any(report => report.State == StepState.Succeeded));
    }

    // A card that can't be built as it is has no way to be tried yet, and building it says why.
    [TestMethod]
    public void A_step_that_cant_be_built_as_it_is_has_no_way_to_be_tried_yet()
    {
        RunbookSettings every = TryTenant.Runbook(Every);
        ManualStepSettings blank = new(new StepBasics("look", null, null, [], string.Empty), string.Empty);
        JiraIssueStepSettings nowhere = new(new StepBasics("raise", null, null, [], string.Empty), string.Empty);

        Assert.AreEqual((null, null), (tenant.Trials.WayOf(every, blank), tenant.Trials.WayOf(every, nowhere)));
        Assert.IsNull(tenant.Trials.Built(every, blank));
        Assert.IsTrue(StepTrials.IsUnbuilt(Assert.ThrowsExactly<ArgumentException>(() => tenant.Trials.Build(every, blank))));
        Assert.IsTrue(StepTrials.IsUnbuilt(Assert.ThrowsExactly<InputException>(() => tenant.Trials.Build(every, nowhere))));
        Assert.IsFalse(StepTrials.IsUnbuilt(new OperationCanceledException()));
    }

    // A hunt given two lists, by steps before it.
    internal const string Given = /*lang=json,strict*/ """
        {
          "given": {
            "name": "Given lists",
            "steps": [
              { "id": "sign-in", "kind": "sign-in" },
              { "id": "alerts", "kind": "alerts", "after": ["sign-in"] },
              { "id": "queue", "kind": "incidents", "after": ["sign-in"] },
              { "id": "seen", "kind": "hunt", "after": ["alerts", "queue"], "name": "Seen on flagged devices", "window": "24h",
                "query": "DeviceInfo | where DeviceName in (flagged) or DeviceName in (seen) | take 5",
                "use": [{ "step": "alerts", "column": "Device", "as": "flagged" }, { "step": "queue", "column": "Devices", "as": "seen" }] }
            ]
          }
        }
        """;

    // A kind of step no list names, as another change may add: it does as it is told.
    private sealed class Kind(bool changes = false, bool asks = false) : RunbookStep("made-up", StepKind.Query, Words.With(), Words.With(), [])
    {
        private static readonly TextEntry Words = new("test.step.made.up", "A made-up step");

        public override bool Changes => changes;

        public override bool AsksPerson => asks;

        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromResult(new StepOutcome(Words.With(), []));
    }
}
