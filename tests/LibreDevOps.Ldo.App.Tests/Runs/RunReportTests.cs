using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Testing.Runbooks;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class RunReportTests
{
    private static readonly TextEntry Found = new("test.report.found", "The query returned 1 result, expected none.");
    private static readonly TextEntry What = new("test.report.what", "The sign-in has expired.");
    private static readonly TextEntry Fix = new("test.report.fix", "Sign in again.");
    private static readonly TextEntry Said = new("test.report.said", "{text}");
    private static readonly TextEntry Label = new("test.report.label", "rows", kind: TextKind.Label);

    // Written for whoever comes next: the steps and how each went, then what each hunt found.
    [TestMethod]
    public void A_report_lists_each_step_how_it_went_and_what_came_back_then_each_table_found()
    {
        RunbookStepViewModel signIn = Step("sign-in");
        RunbookStepViewModel hunt = Step("hunt");
        RunbookStepViewModel jira = Step("jira");
        RunbookStepViewModel quiet = Step("quiet");
        signIn.Apply(new StepReport("sign-in", StepState.Succeeded, FakeStep.Outcome("sign-in"), null, TimeSpan.FromSeconds(0.4)));
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Found.With(), [], new StepTable(["Device", "Who"], [["web01", "a_b"]]), NeedsAttention: true), null, TimeSpan.FromSeconds(2)));
        jira.Apply(new StepReport("jira", StepState.Failed, null, new AuthException(What.With(), Fix.With()), TimeSpan.FromSeconds(2)));
        quiet.Apply(new StepReport("quiet", StepState.Succeeded, new StepOutcome(Found.With(), [], new StepTable(["Device"], [])), null, TimeSpan.FromSeconds(1)));
        Assert.IsTrue(jira.HasHint);

        string report = RunReport.Markdown("Morning *checks*", "Started 2026-12-17 09:00, duration 4 s.", "3 of 4 steps done.", [signIn, hunt, jira, quiet]);

        string[] expected =
        [
            @"# Morning \*checks\*",
            string.Empty,
            "Started 2026-12-17 09:00, duration 4 s. 3 of 4 steps done.",
            string.Empty,
            "| Step | Status | Result |",
            "| --- | --- | --- |",
            $"| Step sign-in | {signIn.StatusLine} | Step sign-in is done. |",
            $"| Step hunt | {AppTexts.RunsLineAttention.Format(new TextValue("seconds", 2.0))} | {Found.Format()} |",
            $"| Step jira | {AppTexts.RunsLineFailed.Format(new TextValue("seconds", 2.0))} | {jira.Summary} {Fix.Format()} |",
            $"| Step quiet | {quiet.StatusLine} | {Found.Format()} |",
            string.Empty,
            "## Step hunt",
            string.Empty,
            Found.Format(),
            string.Empty,
            "| Device | Who |",
            "| --- | --- |",
            "| `web01` | `a_b` |",
            string.Empty,
        ];
        Assert.AreEqual(string.Join('\n', expected), report.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public void A_table_longer_than_a_steps_panel_shows_is_cut_to_its_first_rows_with_a_line_saying_so()
    {
        RunbookStepViewModel hunt = Step("hunt");
        StepTable table = new(["Device"], [.. Enumerable.Range(1, RunbookStepViewModel.MostRowsShown + 3).Select(number => new[] { $"web{number}" })]);
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Found.With(), [], table), null, TimeSpan.Zero));

        string report = RunReport.Markdown("Checks", "Started 2026-12-17 09:00, duration 1 s.", "All done.", [hunt]).ReplaceLineEndings("\n");

        StringAssert.Contains(report, "| `web50` |\n\nShowing the first 50 of 53 rows.\n", StringComparison.Ordinal);
        Assert.DoesNotContain("web51", report);
        Assert.ThrowsExactly<ArgumentNullException>(() => RunReport.Markdown("Checks", "when", "summary", null!));
    }

    // A report is pasted into tickets and chats that draw GitHub-style Markdown, which links a URL, a
    // www. host and an email address by itself: a value from the tenant must read as it is.
    [TestMethod]
    public void A_value_from_the_tenant_is_never_a_link_or_formatting_in_the_report()
    {
        RunbookStepViewModel hunt = Step("hunt");
        StepTable table = new(
            ["Url", "Host", "Who", "Command"],
            [["https://contoso.example/login", "www.contoso.example", "avery.quinn@contoso.example", "run `whoami` | more"]]);
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Said.With(new TextValue("text", "Seen at https://contoso.example and www.contoso.example by avery.quinn@contoso.example.")), [], table), null, TimeSpan.Zero));

        string report = RunReport.Markdown("Checks", "Run at 2026-12-16 11:00.", "Done.", [hunt]).ReplaceLineEndings("\n");

        StringAssert.Contains(report, "| `https://contoso.example/login` | `www.contoso.example` | `avery.quinn@contoso.example` | ``run `whoami` \\| more`` |\n", StringComparison.Ordinal);
        StringAssert.Contains(report, @"Seen at https\://contoso.example and www\.contoso.example by avery.quinn\@contoso.example.", StringComparison.Ordinal);
    }

    // A row's page in the portal is for the app's own button: the report holds the table as it came,
    // each value a code span, and never the address the step built.
    [TestMethod]
    public void A_rows_page_never_reaches_the_report_and_a_value_shaped_as_a_link_stays_a_code_span()
    {
        RunbookStepViewModel incidents = Step("incidents");
        StepTable table = new(["Id", "Title"], [["7", "[Sign in](https://evil.example/)"]]) { Links = [new Uri("https://security.microsoft.com/incidents/7")] };
        incidents.Apply(new StepReport("incidents", StepState.Succeeded, new StepOutcome(Found.With(), [], table), null, TimeSpan.Zero));

        string report = RunReport.Markdown("Checks", "Run at 2026-12-16 11:00.", "Done.", [incidents]).ReplaceLineEndings("\n");

        StringAssert.Contains(report, "| `7` | `[Sign in](https://evil.example/)` |\n", StringComparison.Ordinal);
        Assert.DoesNotContain("security.microsoft.com", report);
    }

    // A manual check's line says the answer, with the person's note as its result, on one line and
    // never a link or formatting.
    [TestMethod]
    public void A_manual_checks_answer_and_note_are_in_the_report()
    {
        RunbookStepViewModel found = Manual("mailbox");
        RunbookStepViewModel done = Manual("log");
        RunbookStepViewModel skipped = Manual("queue");
        found.Apply(new StepReport("mailbox", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Found, "Report from *the CFO*\nsee https://contoso.example")), null, TimeSpan.FromMinutes(3)));
        done.Apply(new StepReport("log", StepState.Succeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Done)), null, TimeSpan.FromMinutes(1)));
        skipped.Apply(new StepReport("queue", StepState.NotNeeded, ManualStep.Outcome(new ManualAnswer(ManualVerdict.Skipped)), null, TimeSpan.Zero));

        string report = RunReport.Markdown("Handover", "Started 2026-12-17 16:00, duration 240 s.", "All 2 steps succeeded in 240 s, 1 with warnings.", [found, done, skipped]).ReplaceLineEndings("\n");

        StringAssert.Contains(report, "| Check mailbox | Found something | Report from \\*the CFO\\* see https\\://contoso.example |\n", StringComparison.Ordinal);
        StringAssert.Contains(report, "| Check log | Done | Done. |\n", StringComparison.Ordinal);
        StringAssert.Contains(report, "| Check queue | Skipped | Skipped. |\n", StringComparison.Ordinal);
    }

    // A note the run was given goes under the summary, under its name, its lines kept as the person
    // wrote them, each escaped as any other line, so nothing in it is a heading, a link or formatting.
    // One left empty says nothing.
    [TestMethod]
    public void A_note_the_run_was_given_is_in_the_report_line_by_line_and_never_a_link_or_formatting()
    {
        RunbookStepViewModel hunt = Step("hunt");
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Found.With(), []), null, TimeSpan.Zero));
        KeyValuePair<string, string>[] notes =
        [
            KeyValuePair.Create("handover_note", "# Host isolated\r\n\r\n  - see https://contoso.example/kb  \n1. *Waiting* on [OPS-123]\n==="),
            KeyValuePair.Create("other", "  \n "),
        ];

        string report = RunReport.Markdown("Handover", "Run at 2026-12-16 11:00.", "Done.", [hunt], notes: notes).ReplaceLineEndings("\n");

        Assert.StartsWith(
            "# Handover\n\nRun at 2026-12-16 11:00. Done.\n\n**handover\\_note**\n\n\\# Host isolated  \n\\- see https\\://contoso.example/kb  \n1\\. \\*Waiting\\* on \\[OPS-123\\]  \n\\===\n\n| Step |",
            report);
        Assert.DoesNotContain("**other**", report);
    }

    // A report goes to others, who may be anywhere: its times are as the service gave them, in UTC.
    [TestMethod]
    public void A_reports_times_are_in_utc_whatever_zone_the_page_shows_them_in()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        RunbookStepViewModel hunt = new(FakeStep.Passing("hunt"), 0, 0, 1, clock: clock);
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Found.With(), [], new StepTable(["Device", "LastSeen"], [["web01", "2026-12-16T08:52:13Z"]])), null, TimeSpan.Zero));

        string report = RunReport.Markdown("Morning", "Run at 2026-12-16 11:00.", "Done.", [hunt]);

        StringAssert.Contains(report, "| `web01` | `2026-12-16T08:52:13Z` |", StringComparison.Ordinal);
        Assert.AreEqual("2026-12-16 10:52:13", hunt.Grid!.Rows[0].Cells[1].Shown);
    }

    // A preview's report says so at the top, and ends with what each change would have sent, in a
    // block of code that nothing in it can end early: a value from the tenant stays as it is.
    [TestMethod]
    public void A_previews_report_says_so_at_the_top_and_ends_with_what_each_change_would_send()
    {
        RunbookStepViewModel hunt = Step("hunt");
        RunbookStepViewModel jira = Step("jira");
        hunt.Apply(new StepReport("hunt", StepState.Succeeded, new StepOutcome(Found.With(), []), null, TimeSpan.Zero));
        jira.Apply(new StepReport("jira", StepState.Succeeded, new StepOutcome(Said.With(new TextValue("text", "Would add a comment to OPS-123.")), []) { Planned = true, Draft = new StepDraft(Label.With(), "- Command: run ```whoami``` at https://contoso.example") }, null, TimeSpan.Zero));

        string report = RunReport.Markdown("Checks", "Run at 2026-12-16 11:00.", "Done.", [hunt, jira], preview: true).ReplaceLineEndings("\n");
        string run = RunReport.Markdown("Checks", "Run at 2026-12-16 11:00.", "Done.", [hunt, jira]).ReplaceLineEndings("\n");

        Assert.StartsWith($"# Checks\n\n{AppTexts.RunsSummaryPreview.Format()}\n\nRun at 2026-12-16 11:00. Done.\n", report);
        Assert.EndsWith("\n## Step jira\n\nWould add a comment to OPS-123.\n\nrows (not sent)\n\n````\n- Command: run ```whoami``` at https://contoso.example\n````\n", report);
        Assert.DoesNotContain(AppTexts.RunsSummaryPreview.Format(), run);
        Assert.DoesNotContain("not sent)", run);
    }

    private static RunbookStepViewModel Step(string id) => new(FakeStep.Passing(id), 0, 0, 1);

    private static RunbookStepViewModel Manual(string id) => new(new ManualStep(id, Said.With(new TextValue("text", $"Check {id}")), What.With(), [], "Look."), 0, 0, 1);
}
