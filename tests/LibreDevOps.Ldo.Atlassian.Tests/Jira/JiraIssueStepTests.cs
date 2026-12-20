using System.Globalization;
using System.Net;
using System.Text.Json;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

[TestClass]
public sealed class JiraIssueStepTests : IDisposable
{
    private const string Project = /*lang=json,strict*/ """{"key":"SOC","issueTypes":[{"id":"1","name":"Task"}]}""";
    private const string NoneRaised = /*lang=json,strict*/ """{"issues":[],"isLast":true}""";

    private static readonly Check Fixes = new("fixes", "Missing fixes");
    private static readonly Check Events = new("events", "Recent events");

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport network = new();

    public void Dispose() => network.Dispose();

    [TestMethod]
    public void It_waits_for_the_checks_it_tells_of_and_says_where_the_issue_goes()
    {
        JiraIssueStep step = Step();

        Assert.AreEqual((StepKind.Record, "fixes events", "SOC", true), (step.Kind, string.Join(' ', step.DependsOn), step.Project, step.Changes));
        Assert.AreEqual(
            "site=contoso.atlassian.net|project=SOC|action=create Task with results|summary=Look into a device|labels=ldo-runbook|created=once a day",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    // The plan shows what was written, placeholders and all: they are filled at run.
    [TestMethod]
    [DataRow(JiraNewIssue.Myself, "signed-in account")]
    [DataRow(JiraNewIssue.Nobody, "unassigned")]
    [DataRow("712020:aaaaaaaa-0000-0000-0000-0000000000a2", "Sam Patel")]
    public void The_plan_shows_the_summary_as_written_the_priority_the_assignee_and_when_it_is_created(string assignee, string shown)
    {
        JiraRaise raise = Raise("SOC") with
        {
            Summary = " Investigate\n{device} ",
            Results = false,
            Once = JiraOnce.WhileOpen,
            Priority = "High",
            Assignee = assignee,
            AssigneeName = "Sam Patel",
            Labels = ["device-review", "ldo-runbook", "device-review"],
        };

        JiraIssueStep step = new("raise", Words("Create Jira issue"), Words("Raises."), raise, Sites.Session(network, Sites.WithToken()), clock);

        Assert.AreEqual(
            $"site=contoso.atlassian.net|project=SOC|action=create Task|summary=Investigate {{device}}|priority=High|assignee={shown}|labels=ldo-runbook device-review|created=only if none is open",
            string.Join('|', step.Plan.Select(fact => $"{fact.Label}={fact.Value}")));
    }

    [TestMethod]
    public void An_assignee_with_no_name_is_shown_by_their_account_id()
    {
        JiraRaise raise = Raise("SOC") with { Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a2" };

        JiraIssueStep step = new("raise", Words("Create Jira issue"), Words("Raises."), raise, Sites.Session(network, Sites.WithToken()), clock);

        Assert.AreEqual("712020:aaaaaaaa-0000-0000-0000-0000000000a2", step.Plan.Single(fact => fact.Label.Code == "step.jira.assignee").Value);
    }

    [TestMethod]
    public void A_project_that_is_not_a_key_is_refused_when_the_step_is_made() =>
        Assert.AreEqual("jira.project.key.bad", Assert.ThrowsExactly<InputException>(() => Step(project: "not a key")).Code);

    [TestMethod]
    public void The_summary_is_the_title_and_the_day_and_what_was_given_at_run_when_anything_was()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device), new RunInput("ip", RunInputKind.Ip, Optional: true)]);
        JiraIssueStep step = Step(inputs: inputs);

        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });
        string given = step.SummaryFor("2026-12-16");
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01", ["ip"] = "203.0.113.7" });
        string both = step.SummaryFor("2026-12-16");

        Assert.AreEqual("Look into a device, 2026-12-16", Step().SummaryFor("2026-12-16"));
        Assert.AreEqual("Look into a device (pc-01), 2026-12-16", given);
        Assert.AreEqual("Look into a device (pc-01, 203.0.113.7), 2026-12-16", both);
    }

    [TestMethod]
    public void A_long_value_given_at_run_is_shortened_so_that_the_summary_keeps_its_day()
    {
        RunInputs inputs = new([new RunInput("url", RunInputKind.Text)]);
        string url = "https://contoso.example/" + new string('x', 256 - "https://contoso.example/".Length);
        inputs.Give(new Dictionary<string, string> { ["url"] = url });
        JiraIssueStep step = Step(inputs: inputs);

        string monday = step.SummaryFor("2026-12-14");
        string tuesday = step.SummaryFor("2026-12-15");

        Assert.AreEqual($"Look into a device ({url[..219]}...), 2026-12-14", monday);
        Assert.HasCount(JiraNewIssues.LongestSummary, monday);
        Assert.EndsWith("), 2026-12-15", tuesday);
        Assert.AreNotEqual(monday, tuesday);
    }

    [TestMethod]
    public void A_title_that_leaves_too_little_room_is_shortened_too_and_what_was_given_stays()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });
        string title = new('t', 300);

        string given = Step(inputs: inputs, title: title).SummaryFor("2026-12-16");
        string alone = Step(title: title).SummaryFor("2026-12-16");

        Assert.AreEqual($"{title[..232]}... (pc-01), 2026-12-16", given);
        Assert.AreEqual($"{title[..240]}..., 2026-12-16", alone);
        Assert.HasCount(JiraNewIssues.LongestSummary, given);
        Assert.HasCount(JiraNewIssues.LongestSummary, alone);
    }

    // A written summary: its placeholders filled; nothing in brackets when it names an input; the day unless it has {date}.
    [TestMethod]
    [DataRow("Investigate {device}", JiraOnce.PerDay, "Investigate pc-01, 2026-12-16", DisplayName = "names an input")]
    [DataRow("Investigate", JiraOnce.PerDay, "Investigate (pc-01), 2026-12-16", DisplayName = "names no input")]
    [DataRow("{date}: {device} in {runbook}", JiraOnce.PerDay, "2026-12-16: pc-01 in Look into a device", DisplayName = "has the date")]
    [DataRow("Investigate {device}", JiraOnce.WhileOpen, "Investigate pc-01", DisplayName = "while open")]
    [DataRow("Investigate", JiraOnce.WhileOpen, "Investigate (pc-01)", DisplayName = "while open, names no input")]
    [DataRow("Investigate {unknown}", JiraOnce.WhileOpen, "Investigate {unknown} (pc-01)", DisplayName = "unknown placeholder")]
    [DataRow("  ", JiraOnce.WhileOpen, "Look into a device (pc-01)", DisplayName = "blank")]
    public void A_written_summary_is_filled_in_and_dated_as_its_rules_say(string written, JiraOnce once, string sent)
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });

        string summary = Step(inputs: inputs, raise: Raise("soc") with { Summary = written, Once = once }).SummaryFor("2026-12-16");

        Assert.AreEqual(sent, summary);
    }

    // An input named date is the input, not the day: the summary still gets the day at the end.
    [TestMethod]
    public void An_input_named_date_fills_its_placeholder_and_the_day_still_goes_at_the_end()
    {
        RunInputs inputs = new([new RunInput("date", RunInputKind.Text)]);
        inputs.Give(new Dictionary<string, string> { ["date"] = "last week" });

        string summary = Step(inputs: inputs, raise: Raise("soc") with { Summary = "Review {date}" }).SummaryFor("2026-12-16");

        Assert.AreEqual("Review last week, 2026-12-16", summary);
    }

    [TestMethod]
    public void The_title_is_never_read_for_placeholders() =>
        Assert.AreEqual("Look at {date}, 2026-12-16", Step(title: "Look at {date}").SummaryFor("2026-12-16"));

    // A long value in a written summary is cut, keeping at least 64 of it, so the day stays in.
    [TestMethod]
    public void A_long_value_in_a_written_summary_is_cut_and_the_day_stays()
    {
        RunInputs inputs = new([new RunInput("url", RunInputKind.Text), new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["url"] = new string('u', 256), ["device"] = "pc-01" });

        string summary = Step(inputs: inputs, raise: Raise("soc") with { Summary = "Look at {url} on {device}" }).SummaryFor("2026-12-16");

        Assert.AreEqual($"Look at {new string('u', 223)}... on pc-01, 2026-12-16", summary);
        Assert.HasCount(JiraNewIssues.LongestSummary, summary);
    }

    // Past the least kept of each value, the end is cut; the day written in the summary is never cut, and the day at the end stays.
    [TestMethod]
    public void A_summary_too_long_even_with_its_values_cut_loses_its_end_and_keeps_the_day()
    {
        RunInputs inputs = new([new RunInput("a", RunInputKind.Text), new RunInput("b", RunInputKind.Text), new RunInput("c", RunInputKind.Text), new RunInput("d", RunInputKind.Text)]);
        inputs.Give(new Dictionary<string, string> { ["a"] = new string('a', 100), ["b"] = new string('b', 100), ["c"] = new string('c', 100), ["d"] = new string('d', 100) });

        string summary = Step(inputs: inputs, raise: Raise("soc") with { Summary = "{a} {b} {c} {d}" }).SummaryFor("2026-12-16");

        Assert.HasCount(JiraNewIssues.LongestSummary, summary);
        Assert.StartsWith($"{new string('a', 61)}... {new string('b', 61)}...", summary);
        Assert.EndsWith("..., 2026-12-16", summary);
    }

    [TestMethod]
    public void A_long_title_and_a_long_value_keep_some_of_each_and_the_day()
    {
        RunInputs inputs = new([new RunInput("text", RunInputKind.Text)]);
        inputs.Give(new Dictionary<string, string> { ["text"] = new string('v', 256) });
        string title = new('t', 300);

        string summary = Step(inputs: inputs, title: title).SummaryFor("2026-12-16");

        Assert.AreEqual($"{title[..173]}... ({new string('v', 61)}...), 2026-12-16", summary);
        Assert.HasCount(JiraNewIssues.LongestSummary, summary);
    }

    [TestMethod]
    public async Task The_issue_is_raised_once_and_a_second_run_the_same_day_finds_it_and_sends_nothing()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");
        StepOutcome first = await Step().RunAsync(Earlier(), CancellationToken.None);
        string summary = Sent("summary");
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, $$$"""{"issues":[{"key":"SOC-1052","fields":{"summary":"{{{summary}}}"}}],"isLast":true}""");

        StepOutcome second = await Step().RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Created SOC-1052 in SOC. Checks: 2. Findings: 1.", first.Summary.ToString());
        Assert.AreEqual("issue=SOC-1052 link=https://contoso.atlassian.net/browse/SOC-1052", string.Join(' ', first.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual(("step.jira.raised.already", "SOC-1052"), (second.Summary.Code, second.Facts[0].Value));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
        Assert.AreEqual("Look into a device, 2026-12-16", summary);
        Assert.AreEqual("Look into a device, 2026-12-16\nMissing fixes: 1 row\nDeviceName\npc-01\nRecent events: No rows\nChecks: 2. Findings: 1.", Description());
    }

    // The issue is dated today where the person is, by the clock's time zone: its summary, which
    // makes it once a day, and its description's heading. Never the UTC day.
    [TestMethod]
    [DataRow(10, "2026-12-16T14:30:00Z", "2026-12-17")]
    [DataRow(-8, "2026-12-17T07:30:00Z", "2026-12-16")]
    public async Task The_issue_is_dated_today_in_the_clocks_time_zone(int hours, string utc, string day)
    {
        FakeTimeProvider there = new(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));
        there.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("made-up", TimeSpan.FromHours(hours), "made-up", "made-up"));
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");
        JiraIssueStep step = new("raise", Words("Create Jira issue"), Words("Raises."), Raise("soc") with { Description = "Raised on {date}." }, Sites.Session(network, Sites.WithToken(), there), there);

        _ = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual($"Look into a device, {day}", Sent("summary"));
        Assert.StartsWith($"Raised on {day}.\nLook into a device, {day}\n", Description());
    }

    // The description: what was written, its placeholders filled, above the results; or alone.
    [TestMethod]
    public async Task The_description_is_the_written_text_filled_in_above_the_results()
    {
        RunInputs inputs = new([new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["device"] = "pc-01" });
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        StepOutcome outcome = await Step(inputs: inputs, raise: Raise("soc") with { Description = "{device} needs updates.\nRaised by {runbook} on {date}." }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("step.jira.raised", outcome.Summary.Code);
        Assert.AreEqual(
            string.Join(
                '\n',
                "paragraph: pc-01 needs updates.",
                "paragraph: Raised by Look into a device on 2026-12-16.",
                "heading 3: Look into a device, 2026-12-16",
                "paragraph: **Missing fixes**: 1 row",
                "table: [DeviceName] / pc-01",
                "paragraph: **Recent events**: No rows",
                "paragraph: Checks: 2. Findings: 1."),
            Shape());
    }

    // A note goes in the description as written, a paragraph a line of plain text: no link is made
    // of an address in it, and nothing in it is markup. It is never in the summary, nor among what
    // was given there.
    [TestMethod]
    public async Task A_note_goes_in_the_description_as_plain_text_and_never_in_the_summary()
    {
        RunInputs inputs = new([new RunInput("handover", RunInputKind.Note), new RunInput("device", RunInputKind.Device)]);
        inputs.Give(new Dictionary<string, string> { ["handover"] = "Isolated, see https://contoso.example/kb\n*Waiting* on [OPS-123]", ["device"] = "pc-01" });
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        _ = await Step(inputs: inputs, raise: Raise("soc") with { Description = "Handover:\n{handover}" }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("Look into a device (pc-01), 2026-12-16", Sent("summary"));
        Assert.StartsWith("paragraph: Handover:\nparagraph: Isolated, see https://contoso.example/kb\nparagraph: *Waiting* on [OPS-123]\nheading 3:", Shape());
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        JsonElement[] noted = [.. sent.RootElement.GetProperty("fields").GetProperty("description").GetProperty("content").EnumerateArray().Take(3).SelectMany(block => block.GetProperty("content").EnumerateArray())];
        Assert.IsTrue(noted.All(node => node.GetProperty("type").GetString() == "text" && !node.TryGetProperty("marks", out _)), sent.RootElement.ToString());
    }

    // A summary that names a note, which a file never has, keeps its placeholder as written.
    [TestMethod]
    public void A_summary_never_takes_a_note()
    {
        RunInputs inputs = new([new RunInput("handover", RunInputKind.Note)]);
        inputs.Give(new Dictionary<string, string> { ["handover"] = "Host isolated.\nOPS-123" });

        Assert.AreEqual("Look into a device, 2026-12-16", Step(inputs: inputs).SummaryFor("2026-12-16"));
        Assert.AreEqual("Handover {handover}, 2026-12-16", Step(inputs: inputs, raise: Raise("soc") with { Summary = "Handover {handover}" }).SummaryFor("2026-12-16"));
    }

    // Without the results it records no check: its summary counts none, and it waits for every
    // check as any step does, so a check that fails skips it.
    [TestMethod]
    public async Task Without_the_results_the_description_is_the_written_text_and_its_summary_counts_nothing()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");
        JiraIssueStep step = Step(raise: Raise("soc") with { Description = "Review the device.", Results = false });

        StepOutcome outcome = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("Created SOC-1052 in SOC.", false, false), (outcome.Summary.ToString(), outcome.NeedsAttention, step.Records));
        Assert.AreEqual("Review the device.", Description());
        Assert.IsTrue(Step().Records);
    }

    [TestMethod]
    [DataRow(JiraOnce.PerDay, "step.jira.raised.already.only", "SOC-1040 was already created for this today, so no new issue was created.")]
    [DataRow(JiraOnce.WhileOpen, "step.jira.raised.open.only", "SOC-1040 is still open, so no new issue was created.")]
    public async Task Without_the_results_an_issue_there_already_is_said_without_counts(JiraOnce once, string code, string said)
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, There(once));

        StepOutcome outcome = await Step(raise: Raise("soc") with { Results = false, Once = once }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual((code, said), (outcome.Summary.Code, outcome.Summary.ToString()));
    }

    // One check fails: the issue is still raised with what the other found, a line for the one that
    // failed saying why in the app's own words, and the step ends with a warning that says how many.
    [TestMethod]
    public async Task A_check_that_failed_is_told_in_the_issue_with_its_reason_and_the_step_ends_with_a_warning()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");
        JiraIssueStep step = Step();
        Runbook runbook = new("daily", Words("Daily checks"), Words("Checks devices."), [Fixes, new Broken("events"), step]);
        StepReport[] kept = [new("fixes", StepState.Succeeded, Earlier()["fixes"], null, TimeSpan.Zero)];

        StepReport report = (await new RunbookRunner(clock).RunAsync(runbook, kept, _ => { }, CancellationToken.None))[^1];

        Assert.AreEqual((StepState.Succeeded, true), (report.State, report.Outcome!.NeedsAttention));
        Assert.AreEqual("Created SOC-1052 in SOC. Checks: 1 of 2. Findings: 1. 1 check didn't succeed.", report.Outcome.Summary.ToString());
        Assert.AreEqual("Look into a device, 2026-12-16\nMissing fixes: 1 row\nDeviceName\npc-01\nRecent events: failed. The operation timed out.\nChecks: 1 of 2. Findings: 1.", Description());
        Assert.AreEqual("paragraph: **Recent events**: failed. The operation timed out.", Shape().Split('\n')[^2]);
    }

    // Already raised, or still open, it is said the same way, warning when a check didn't succeed.
    [TestMethod]
    [DataRow(JiraOnce.PerDay, "SOC-1040 was already created for this today, so no new issue was created. Checks: 1 of 2. Findings: 1. 1 check didn't succeed.")]
    [DataRow(JiraOnce.WhileOpen, "SOC-1040 is still open, so no new issue was created. Checks: 1 of 2. Findings: 1. 1 check didn't succeed.")]
    public async Task An_issue_there_already_says_how_many_checks_did_not_succeed(JiraOnce once, string said)
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, There(once));
        StepReport[] waited = [new("fixes", StepState.Succeeded, Earlier()["fixes"], null, TimeSpan.Zero), new("events", StepState.Skipped, null, null, TimeSpan.Zero)];

        StepOutcome outcome = await Step(raise: Raise("soc") with { Once = once }).RecordAsync(waited, CancellationToken.None);

        Assert.AreEqual((said, true), (outcome.Summary.ToString(), outcome.NeedsAttention));
        Assert.AreEqual(0, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task With_neither_text_nor_results_the_issue_has_no_description()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        _ = await Step(raise: Raise("soc") with { Results = false }).RunAsync(Earlier(), CancellationToken.None);

        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(request => request.Method == "POST").BodyText!);
        Assert.IsFalse(sent.RootElement.GetProperty("fields").TryGetProperty("description", out _));
    }

    // Only if none is open: an open issue with the summary stops it, whatever day it was created.
    [TestMethod]
    public async Task Only_if_none_is_open_an_open_issue_with_the_summary_stops_it_and_says_so()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, """{"issues":[{"key":"SOC-1040","fields":{"summary":"Look into a device","status":{"statusCategory":{"key":"new"}}}}],"isLast":true}""");

        StepOutcome outcome = await Step(raise: Raise("soc") with { Once = JiraOnce.WhileOpen }).RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual("SOC-1040 is still open, so no new issue was created. Checks: 2. Findings: 1.", outcome.Summary.ToString());
        Assert.AreEqual(0, network.Sent.Count(sent => sent.Method == "POST"));
    }

    // The priority and the assignee go on the issue; the type that can't take them stops the step before anything is created.
    [TestMethod]
    public async Task The_priority_and_the_assignee_go_on_the_issue()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        _ = await Step(raise: Raise("soc") with { Priority = "high", Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a2" }).RunAsync(Earlier(), CancellationToken.None);

        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(request => request.Method == "POST").BodyText!);
        JsonElement fields = sent.RootElement.GetProperty("fields");
        Assert.AreEqual(("2", "712020:aaaaaaaa-0000-0000-0000-0000000000a2"), (fields.GetProperty("priority").GetProperty("id").GetString(), fields.GetProperty("assignee").GetProperty("accountId").GetString()));
    }

    [TestMethod]
    public async Task A_type_that_requires_a_field_a_runbook_cannot_set_fails_the_step_and_creates_nothing()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.With(CreateScreens.Field("labels", "Labels", type: "array"), CreateScreens.Field("customfield_10001", "Team", required: true, type: "team")));

        ConfigException refused = await Assert.ThrowsExactlyAsync<ConfigException>(() => Step().RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual("jira.raise.unsettable", refused.Code);
        Assert.AreEqual(0, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task An_issue_the_site_refuses_fails_the_step_with_its_reason()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Forbidden, """{"errorMessages":["You do not have permission to create issues in this project."]}""");

        ApiException refused = await Assert.ThrowsExactlyAsync<ApiException>(() => Step().RunAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual(("step.jira.raise.refused", "Jira", 403), (refused.Code, refused.Api, refused.Status));
        Assert.Contains("You do not have permission to create issues in this project.", refused.Message);
    }

    // Jira created the issue, but its key can't be read from the answer: the step doesn't fail, which
    // would invite a second issue, and its warning says to find the first.
    [TestMethod]
    [DataRow("{}", DisplayName = "an answer with no key")]
    [DataRow("not json", DisplayName = "an answer that can't be read")]
    public async Task An_issue_jira_took_without_a_key_it_could_read_ends_with_a_warning_to_find_it(string answer)
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, answer);

        StepOutcome outcome = await Step().RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.raised.unread", true, 0), (outcome.Summary.Code, outcome.NeedsAttention, outcome.Facts.Count));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task A_stopped_run_sends_nothing()
    {
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => Step().RunAsync(Earlier(), stop.Token));

        Assert.IsEmpty(network.Sent);
    }

    [TestMethod]
    public async Task A_run_cancelled_while_the_issue_is_sent_keeps_its_key_and_the_step_succeeds()
    {
        using CancellationTokenSource stop = new();
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""", _ => stop.Cancel());

        StepReport report = await RunAsync(Step(), stop.Token);

        Assert.IsTrue(stop.IsCancellationRequested);
        Assert.AreEqual((StepState.Succeeded, "step.jira.raised", "SOC-1052"), (report.State, report.Outcome?.Summary.Code, report.Outcome?.Facts[0].Value));
        Assert.AreEqual(1, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task A_run_cancelled_before_the_issue_is_sent_sends_nothing_and_the_step_is_cancelled()
    {
        using CancellationTokenSource stop = new();
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised, _ => stop.Cancel());

        StepReport report = await RunAsync(Step(), stop.Token);

        Assert.AreEqual((StepState.Stopped, null), (report.State, report.Error));
        Assert.AreEqual(0, network.Sent.Count(sent => sent.Method == "POST"));
    }

    [TestMethod]
    public async Task An_issue_the_change_runner_stopped_before_sending_ends_the_step_as_cancelled()
    {
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        OperationCanceledException cancelled = Assert.ThrowsExactly<OperationCanceledException>(() => Step().Ended(new ChangeOutcome(ChangeResult.Stopped, null, null), new JiraSaid(true, [], new Dictionary<string, StepReport>(), 0, 0), stop.Token));

        Assert.AreEqual(stop.Token, cancelled.CancellationToken);
    }

    [TestMethod]
    public async Task The_steps_summary_and_the_description_count_only_the_checks_that_ran()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        StepOutcome outcome = await Step().RunAsync(new Dictionary<string, StepOutcome> { ["events"] = Earlier()["events"] }, CancellationToken.None);

        Assert.AreEqual("Created SOC-1052 in SOC. Checks: 1 of 2. Findings: 0.", outcome.Summary.ToString());
        Assert.AreEqual("Look into a device, 2026-12-16\nMissing fixes: not run.\nRecent events: No rows\nChecks: 1 of 2. Findings: 0.", Description());
    }

    [TestMethod]
    public async Task It_takes_no_nulls()
    {
        AtlassianSession session = Sites.Session(network, Sites.WithToken());
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), null!, session, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), Raise("SOC"), null!, clock));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => new JiraIssueStep("raise", Words("n"), Words("p"), Raise("SOC"), session, null!));
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => Step().RunAsync(null!, CancellationToken.None));
    }

    // A preview reads what a run reads and creates nothing: it says what a run would create, each
    // field as it would be sent, and the description from the very document a run sends.
    [TestMethod]
    public async Task A_preview_reads_what_a_run_reads_creates_nothing_and_shows_the_issue_a_run_would_create()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);
        JiraIssueStep step = Step(raise: Raise("soc") with { Priority = "high", Assignee = "712020:aaaaaaaa-0000-0000-0000-0000000000a2", AssigneeName = "Sam Patel", Labels = ["device-review"] });

        StepOutcome preview = await step.PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("step.jira.preview.raise", "Would create an issue in SOC. Checks: 2. Findings: 1.", true, false), (preview.Summary.Code, preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        Assert.AreEqual(
            "project=SOC|issue type=Task|summary=Look into a device, 2026-12-16|priority=High|assignee=Sam Patel|labels=ldo-runbook device-review",
            string.Join('|', preview.Facts.Select(fact => $"{fact.Label}={fact.Value}")));
        Assert.AreEqual(("issue description", "Look into a device, 2026-12-16\nMissing fixes: 1 row\n- DeviceName: pc-01\nRecent events: No rows\nChecks: 2. Findings: 1."), (preview.Draft!.Label.ToString(), preview.Draft.Text));
        Assert.HasCount(3, network.Sent);
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    // The issue a preview shows is the one a run then creates, after the same reads.
    [TestMethod]
    public async Task The_issue_a_preview_shows_is_the_one_a_run_then_creates_after_the_same_reads()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);
        JiraIssueStep step = Step(raise: Raise("soc") with { Description = "Review the device." });
        StepOutcome preview = await step.PreviewAsync(Earlier(), CancellationToken.None);
        string[] previewed = [.. network.Sent.Select(sent => $"{sent.Method} {sent.Url}")];
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised).Answer(HttpStatusCode.Created, """{"id":"20052","key":"SOC-1052"}""");

        _ = await step.RunAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(preview.Facts.Single(fact => fact.Label.Code == "step.jira.summary").Value, Sent("summary"));
        Assert.StartsWith("Review the device.\nLook into a device, 2026-12-16\n", preview.Draft!.Text);
        Assert.AreEqual(Description(), preview.Draft.Text.Replace("- DeviceName: pc-01", "DeviceName\npc-01", StringComparison.Ordinal));
        Assert.AreEqual(string.Join(", ", previewed), string.Join(", ", network.Sent.Skip(previewed.Length).Where(sent => sent.Method == "GET").Select(sent => $"{sent.Method} {sent.Url}")));
    }

    // Given to the signed-in account, a preview reads who that is, as a run does; given to nobody, it says so.
    [TestMethod]
    [DataRow(JiraNewIssue.Myself, "Avery Quinn", 4)]
    [DataRow(JiraNewIssue.Nobody, "unassigned", 3)]
    public async Task A_preview_names_who_the_issue_would_be_given_to(string assignee, string shown, int reads)
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised)
            .Answer(HttpStatusCode.OK, """{"accountId":"712020:aaaaaaaa-0000-0000-0000-0000000000a1","displayName":"Avery Quinn","active":true}""");

        StepOutcome preview = await Step(raise: Raise("soc") with { Assignee = assignee }).PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(shown, preview.Facts.Single(fact => fact.Label.Code == "step.jira.assignee").Value);
        Assert.HasCount(reads, network.Sent);
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    // The issue the once rule leaves alone: a preview says what a run would, and shows no description.
    [TestMethod]
    [DataRow(JiraOnce.PerDay, "step.jira.raised.already")]
    [DataRow(JiraOnce.WhileOpen, "step.jira.raised.open")]
    public async Task A_preview_of_an_issue_there_already_says_what_a_run_would_say(JiraOnce once, string code)
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, There(once));

        StepOutcome preview = await Step(raise: Raise("soc") with { Once = once }).PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual((code, true, null, "SOC-1040"), (preview.Summary.Code, preview.Planned, preview.Draft, preview.Facts[0].Value));
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    // Told what became of each check, as a record is, the preview counts the ones that didn't succeed.
    [TestMethod]
    public async Task A_preview_told_what_became_of_each_check_warns_of_the_ones_that_did_not_succeed()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);
        StepReport[] waited = [new("fixes", StepState.Succeeded, Earlier()["fixes"], null, TimeSpan.Zero), new("events", StepState.Skipped, null, null, TimeSpan.Zero)];

        StepOutcome preview = await Step().PreviewRecordAsync(waited, CancellationToken.None);

        Assert.AreEqual(("Would create an issue in SOC. Checks: 1 of 2. Findings: 1. 1 check didn't succeed.", true, true), (preview.Summary.ToString(), preview.Planned, preview.NeedsAttention));
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    // With neither text nor results a run sends no description, so the preview shows none; nor counts.
    [TestMethod]
    public async Task A_preview_with_neither_text_nor_results_shows_no_description()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.Task).Answer(HttpStatusCode.OK, NoneRaised);

        StepOutcome preview = await Step(raise: Raise("soc") with { Results = false }).PreviewAsync(Earlier(), CancellationToken.None);

        Assert.AreEqual(("Would create an issue in SOC.", null), (preview.Summary.ToString(), preview.Draft));
    }

    // Where a run would fail before it sends, so does a preview, with the run's words.
    [TestMethod]
    public async Task A_preview_fails_where_a_run_would_fail_before_it_creates_anything()
    {
        network.Answer(HttpStatusCode.OK, Project).Answer(HttpStatusCode.OK, CreateScreens.With(CreateScreens.Field("labels", "Labels", type: "array"), CreateScreens.Field("customfield_10001", "Team", required: true, type: "team")));

        ConfigException refused = await Assert.ThrowsExactlyAsync<ConfigException>(() => Step().PreviewAsync(Earlier(), CancellationToken.None));

        Assert.AreEqual("jira.raise.unsettable", refused.Code);
        Assert.IsTrue(network.Sent.All(sent => sent.Method == "GET"));
    }

    private JiraIssueStep Step(string project = "soc", RunInputs? inputs = null, string title = "Look into a device", JiraRaise? raise = null) =>
        new("raise", Words("Create Jira issue"), Words("Raises."), raise ?? Raise(project, title), Sites.Session(network, Sites.WithToken()), clock, inputs);

    private static JiraRaise Raise(string project, string title = "Look into a device") => new(project, "Task", title, [], [Fixes, Events]);

    // Runs the step as a run does, with the checks it tells of finished already.
    private async Task<StepReport> RunAsync(JiraIssueStep step, CancellationToken cancellationToken)
    {
        Runbook runbook = new("daily", Words("Daily checks"), Words("Checks devices."), [Fixes, Events, step]);
        StepReport[] kept = [.. Earlier().Select(check => new StepReport(check.Key, StepState.Succeeded, check.Value, null, TimeSpan.Zero))];
        IReadOnlyList<StepReport> reports = await new RunbookRunner(clock).RunAsync(runbook, kept, _ => { }, cancellationToken);
        return reports.Single(report => report.StepId == step.Id);
    }

    private static Dictionary<string, StepOutcome> Earlier() => new()
    {
        ["fixes"] = new StepOutcome(Words("1 row"), [], new StepTable(["DeviceName"], [["pc-01"]])),
        ["events"] = new StepOutcome(Words("No rows"), [], null),
    };

    // The search's answer when the issue is there already: raised today, or open, whose summary has no day.
    private static string There(JiraOnce once) => once == JiraOnce.PerDay
        ? """{"issues":[{"key":"SOC-1040","fields":{"summary":"Look into a device, 2026-12-16","status":{"statusCategory":{"key":"new"}}}}],"isLast":true}"""
        : """{"issues":[{"key":"SOC-1040","fields":{"summary":"Look into a device","status":{"statusCategory":{"key":"new"}}}}],"isLast":true}""";

    private string Sent(string field)
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return sent.RootElement.GetProperty("fields").GetProperty(field).GetString()!;
    }

    private string Description()
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return AdfText.Text(sent.RootElement.GetProperty("fields").GetProperty("description"));
    }

    // The description sent, drawn a line a block.
    private string Shape()
    {
        using JsonDocument sent = JsonDocument.Parse(network.Sent.Single(sent => sent.Method == "POST").BodyText!);
        return Documents.Shape(sent.RootElement.GetProperty("fields").GetProperty("description"));
    }

    private static Phrase Words(string text) => new(new TextEntry("test.words", text), []);

    private sealed class Check(string id, string name) : RunbookStep(id, StepKind.Query, Words(name), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    // A check that times out when it runs.
    private sealed class Broken(string id) : RunbookStep(id, StepKind.Query, Words(id), Words("A check."), [])
    {
        public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
            Task.FromException<StepOutcome>(new TaskCanceledException());
    }
}
