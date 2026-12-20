using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.LogAnalytics;
using LibreDevOps.Ldo.MicrosoftCloud.Words;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Hunt;

[TestClass]
public sealed class HuntPageViewModelTests
{
    private const string Clean = "Devices\n| where Name == \"web01\"\n| take 5";

    [TestMethod]
    public void A_clean_query_has_no_problems_and_can_be_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        Assert.AreEqual("hunt", page.Id);
        Assert.AreEqual(AppTexts.HuntName.Format(), page.Name);
        Assert.IsFalse(page.HasProblems);
        Assert.IsEmpty(page.Findings);
        Assert.AreEqual(AppTexts.HuntProblemsNone.Format(), page.ProblemsText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    public void A_broken_query_lists_what_is_wrong_and_cannot_be_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean) { Query = "Devices\n| where Name == \"web01\n| " };

        Assert.IsTrue(page.HasProblems);
        Assert.AreEqual("kql.literal.open kql.pipe.empty", string.Join(' ', page.Findings.Select(finding => finding.Code)));
        Assert.AreEqual(AppTexts.HuntProblemsCount.FormatCount(2), page.ProblemsText);
        Assert.IsFalse(page.RunCommand.CanExecute(null));
        SpokenLines.AssertEachSaysWhatItIs(page);
    }

    [TestMethod]
    public void Mending_the_query_says_that_it_can_be_run_again()
    {
        HuntPageViewModel page = new(new StubRunner(), "Devices |");
        int told = 0;
        page.RunCommand.CanExecuteChanged += (_, _) => told++;

        page.Query = Clean;

        Assert.IsGreaterThan(0, told);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    [TestMethod]
    [DataRow("", "1")]
    [DataRow("a", "1")]
    [DataRow("a\nb\nc", "1\n2\n3")]
    [DataRow("a\r\nb\r\n", "1\n2\n3")]
    public void Each_line_of_the_query_gets_a_number(string query, string numbers) =>
        Assert.AreEqual(numbers, new HuntPageViewModel(new StubRunner(), query).LineNumbers);

    [TestMethod]
    public void Before_a_run_it_says_how_to_get_results()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        Assert.IsNull(page.Result);
        Assert.AreEqual(AppTexts.HuntResultsNone.Format(), page.ResultText);
    }

    [TestMethod]
    public async Task Running_sends_the_query_and_shows_the_table_it_gave()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(Clean, runner.Asked);
        Assert.AreSame(runner.Answer, page.Result);
        Assert.AreEqual(AppTexts.HuntResultsCount.FormatCount(2), page.ResultText);
    }

    [TestMethod]
    public async Task Running_says_how_long_the_service_took_when_that_is_known()
    {
        StubRunner runner = new() { Answer = new HuntResult(["Name"], [["web01"]], TimeSpan.FromMilliseconds(1260)) };
        HuntPageViewModel page = new(runner, Clean);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(AppTexts.HuntResultsTimed.FormatCount(1, new TextValue("seconds", 1.3)), page.ResultText);
    }

    [TestMethod]
    public async Task A_run_that_fails_says_why_and_what_to_do_and_keeps_the_last_table()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);
        await page.RunCommand.ExecuteAsync(null);
        runner.Refusal = new ApiException(CloudTexts.HuntingEmpty.With(), CloudTexts.HuntingHintScope.With()) { Api = "Microsoft Graph", Status = 403 };

        await page.RunCommand.ExecuteAsync(null);

        Assert.IsTrue(page.HasError);
        Assert.AreEqual(CloudTexts.HuntingEmpty.With().ToString(), page.ErrorText);
        Assert.AreEqual(CloudTexts.HuntingHintScope.With().ToString(), page.ErrorHint);
        Assert.AreSame(runner.Answer, page.Result);
        Assert.IsFalse(page.IsRunning);
    }

    [TestMethod]
    public async Task A_run_that_works_clears_the_last_failure()
    {
        StubRunner runner = new() { Refusal = new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph" } };
        HuntPageViewModel page = new(runner, Clean);
        await page.RunCommand.ExecuteAsync(null);
        runner.Refusal = null;

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((false, string.Empty), (page.HasError, page.ErrorHint));
        Assert.IsNotNull(page.Result);
    }

    [TestMethod]
    public async Task A_run_can_be_stopped_and_says_so()
    {
        TaskCompletionSource<HuntResult> never = new();
        StubRunner runner = new() { Pending = never.Task };
        HuntPageViewModel page = new(runner, Clean);

        Task running = page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual((true, AppTexts.HuntRunning.Format()), (page.IsRunning, page.StatusText));
        page.RunCancelCommand.Execute(null);
        await running;

        Assert.AreEqual(AppTexts.HuntStopped.Format(), page.ErrorText);
        Assert.AreEqual(AppTexts.HuntResultsNone.Format(), page.StatusText);
        Assert.IsFalse(page.IsRunning);
        Assert.IsNull(page.Result);
    }

    [TestMethod]
    public async Task The_results_are_copied_as_a_table_and_a_busy_clipboard_says_so()
    {
        List<string> copied = [];
        bool free = true;
        HuntPageViewModel page = new(new StubRunner(), Clean, copy: text =>
        {
            copied.Add(text);
            return free;
        });
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        Assert.AreEqual((false, false), (page.HasRows, page.CopyResultsCommand.CanExecute(null)));

        await page.RunCommand.ExecuteAsync(null);
        page.CopyResultsCommand.Execute(null);
        free = false;
        page.CopyResultsCommand.Execute(null);

        Assert.AreEqual(("Name\nweb01\nweb02".ReplaceLineEndings(), true), (copied[0], page.HasRows));
        Assert.AreEqual(("Copied 2 rows with column headers.", false), (toasts[0].Text, toasts[0].IsFailure));
        Assert.AreEqual((AppTexts.HuntCopyFailed.Format(), true), (toasts[1].Text, toasts[1].IsFailure));
    }

    [TestMethod]
    [DataRow(SaveOutcome.Saved, "Saved 2 rows as CSV.")]
    [DataRow(SaveOutcome.Failed, "Couldn't save the file. Choose another location.")]
    [DataRow(SaveOutcome.Cancelled, null)]
    public async Task The_results_are_offered_as_a_csv_named_for_the_time_and_what_became_of_it_is_said(SaveOutcome outcome, string? said)
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        StubSaver saver = new(outcome);
        HuntPageViewModel page = new(new StubRunner(), Clean, clock, saver: saver);
        List<ToastEventArgs> toasts = [];
        page.Toasted += (_, toast) => toasts.Add(toast);
        Assert.IsFalse(page.SaveResultsCommand.CanExecute(null));

        await page.RunCommand.ExecuteAsync(null);
        page.SaveResultsCommand.Execute(null);

        Assert.AreEqual(new FileOffer("hunt-20261216-0930.csv", "CSV", "csv", "Name\r\nweb01\r\nweb02\r\n"), saver.Offered);
        Assert.AreEqual(said, toasts.SingleOrDefault()?.Text);
        Assert.AreEqual(outcome == SaveOutcome.Failed, toasts.SingleOrDefault()?.IsFailure ?? false);
    }

    [TestMethod]
    public async Task Copying_takes_the_rows_as_they_are_shown_sorted_and_found()
    {
        List<string> copied = [];
        HuntPageViewModel page = new(new StubRunner(), Clean, copy: text =>
        {
            copied.Add(text);
            return true;
        });

        await page.RunCommand.ExecuteAsync(null);
        ResultGridViewModel table = page.Table!;
        table.SortByCommand.Execute(table.Columns[0]);
        table.SortByCommand.Execute(table.Columns[0]);
        page.CopyResultsCommand.Execute(null);
        table.Find = "web01";
        page.CopyResultsCommand.Execute(null);

        Assert.AreEqual("Name\nweb02\nweb01".ReplaceLineEndings(), copied[0]);
        Assert.AreEqual("Name\nweb01".ReplaceLineEndings(), copied[1]);
        page.Query = "Other | take 1";
        page.OpenPickerCommand.Execute(null);
        page.Picker!.OpenCommand.Execute(page.Picker.Choices.First(choice => choice.Query == Clean));
        Assert.IsNull(page.Table);
    }

    [TestMethod]
    public async Task With_nowhere_to_save_only_copying_is_offered()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((true, false, true, false), (page.HasRows, page.CanSave, page.CopyResultsCommand.CanExecute(null), page.SaveResultsCommand.CanExecute(null)));
    }

    private static readonly HuntLibrary Library = new(
    [
        new HuntEntry("alerts", "Alerts in the last 24 hours", "Every alert since yesterday.", "AlertInfo\n| take 10"),
        new HuntEntry("admins", "New local administrators", null, "DeviceEvents\n| take 5", "Windows 11 daily checks", HuntWindow.LastWeek),
    ]);

    [TestMethod]
    public async Task Opening_a_hunt_chooses_its_window_and_an_earlier_query_keeps_the_window_it_ran_over()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean, library: Library);
        page.ChooseWindowCommand.Execute(page.Windows[3]);
        await page.RunCommand.ExecuteAsync(null);

        page.OpenPickerCommand.Execute(null);
        page.Picker!.OpenCommand.Execute(page.Picker.Choices[1]);
        Assert.AreEqual(("DeviceEvents\n| take 5", HuntWindow.LastWeek), (page.Query, page.Window));
        Assert.AreEqual(1, page.Windows.Count(choice => choice.IsChosen));

        page.OpenPickerCommand.Execute(null);
        HuntChoice earlier = page.Picker!.Choices.Single(choice => choice.IsEarlier);
        Assert.AreEqual((Clean, HuntWindow.LastHour), (earlier.Query, earlier.Window));
        page.Picker.OpenCommand.Execute(earlier);
        Assert.AreEqual(HuntWindow.LastHour, page.Window);

        page.PaletteActions.Last().Action!.Execute(null);
        Assert.AreEqual(HuntWindow.LastWeek, page.Window);
    }

    [TestMethod]
    public async Task Each_query_run_is_kept_newest_first_with_what_it_gave_and_a_repeat_moves_to_the_top()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, "// first\nDevices | take 2", clock);

        await page.RunCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMinutes(1));
        page.Query = "Other | take 1";
        runner.Refusal = new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph", Status = 400 };
        await page.RunCommand.ExecuteAsync(null);
        runner.Refusal = null;
        clock.Advance(TimeSpan.FromMinutes(1));
        page.Query = "// first\nDevices | take 2";
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(2, page.Earlier.Count);
        Assert.AreEqual(("Devices | take 2", "Recent, 09:32, 2 rows", true), (page.Earlier[0].Name, page.Earlier[0].FromText, page.Earlier[0].IsEarlier));
        Assert.AreEqual(("Other | take 1", "Recent, 09:31, failed"), (page.Earlier[1].Name, page.Earlier[1].FromText));
    }

    [TestMethod]
    public async Task No_more_than_thirty_earlier_queries_are_kept()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        for (int number = 0; number < 32; number++)
        {
            page.Query = $"T{number} | take 1";
            await page.RunCommand.ExecuteAsync(null);
        }

        Assert.AreEqual((30, "T31 | take 1", "T2 | take 1"), (page.Earlier.Count, page.Earlier[0].Query, page.Earlier[^1].Query));
    }

    [TestMethod]
    public async Task Opening_a_hunt_puts_an_edited_query_aside_clears_the_old_table_and_closes_the_picker()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean, library: Library);
        await page.RunCommand.ExecuteAsync(null);
        page.Query = "Edited | take 3";

        page.OpenPickerCommand.Execute(null);
        HuntPickerViewModel picker = page.Picker!;
        Assert.AreEqual("Alerts in the last 24 hours|Team query New local administrators|Runbook: Windows 11 daily checks Devices|Recent", Describe(picker.Choices));
        picker.OpenCommand.Execute(null);

        Assert.AreEqual(("AlertInfo\n| take 10", false, null, false), (page.Query, page.HasPicker, page.Result, page.HasRows));
        Assert.AreEqual(AppTexts.HuntResultsNone.Format(), page.ResultText);
        Assert.AreEqual(("Edited | take 3", "not run"), (page.Earlier[0].Query, page.Earlier[0].FromText.Split(", ")[^1]));

        // A hunt from the library, or the one already open, is never put aside: it is not lost.
        page.OpenPickerCommand.Execute(null);
        page.Picker!.OpenCommand.Execute(page.Picker.Choices[1]);
        page.OpenPickerCommand.Execute(null);
        page.Picker!.OpenCommand.Execute(page.Picker.Choices[1]);
        Assert.AreEqual(("DeviceEvents\n| take 5", 2), (page.Query, page.Earlier.Count));
        page.OpenPickerCommand.Execute(null);
        page.ClosePickerCommand.Execute(null);
        Assert.IsFalse(page.HasPicker);
    }

    [TestMethod]
    public void The_palette_offers_the_picker_and_each_hunt_in_the_library()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean, library: Library);

        List<PaletteItem> actions = [.. page.PaletteActions];
        actions[3].Action!.Execute(null);

        Assert.AreEqual("Run hunting query|Open hunt from library or history|Open hunt: Alerts in the last 24 hours|Open hunt: New local administrators", string.Join('|', actions.Select(action => action.Name)));
        Assert.AreEqual(("Team query", "Runbook: Windows 11 daily checks"), (actions[2].Detail, actions[3].Detail));
        Assert.AreEqual("DeviceEvents\n| take 5", page.Query);
        actions[1].Action!.Execute(null);
        Assert.IsTrue(page.HasPicker);
    }

    [TestMethod]
    public void A_broken_hunts_table_is_said_in_the_picker()
    {
        Problem problem = Problem.Of(CloudTexts.HuntingEmpty.With(), null, ProblemKind.Input);
        HuntPageViewModel page = new(new StubRunner(), Clean, library: new HuntLibrary([], problem));

        page.OpenPickerCommand.Execute(null);

        Assert.StartsWith("Couldn't load team queries from the settings file: ", page.Picker!.Problem);
        Assert.AreEqual(AppTexts.HuntPickNone.Format(), page.Picker.NoneText);
    }

    private static string Describe(IEnumerable<HuntChoice> choices) =>
        string.Join(' ', choices.Select(choice => $"{choice.Name}|{choice.FromText.Split(',')[0]}"));

    private sealed class StubSaver(SaveOutcome outcome) : IFileSaver
    {
        public FileOffer? Offered { get; private set; }

        public SaveOutcome Save(FileOffer offer)
        {
            Offered = offer;
            return outcome;
        }
    }

    [TestMethod]
    public async Task A_cells_value_becomes_a_where_line_of_its_type_and_the_query_runs_again()
    {
        StubRunner runner = new()
        {
            Answer = new(["DeviceName", "Logons", "Note"], [["web01", "41", "say \"hi\""], ["web02", "", "bell\u0007"]], TimeSpan.Zero) { ColumnTypes = ["String", "Int64", "String"] },
        };
        List<string> copied = [];
        HuntPageViewModel page = new(runner, "Devices", copy: text =>
        {
            copied.Add(text);
            return true;
        });
        Assert.IsFalse(page.ShowOnlyCommand.CanExecute(new ResultCell("web01", 80, 0)));
        await page.RunCommand.ExecuteAsync(null);
        IReadOnlyList<ResultCell> first = page.Table!.Rows[0].Cells;
        IReadOnlyList<ResultCell> second = page.Table.Rows[1].Cells;

        await page.ShowOnlyCommand.ExecuteAsync(first[1]);
        Assert.AreEqual("Devices\n| where Logons == 41".ReplaceLineEndings(), runner.Asked);

        await page.LeaveOutValueCommand.ExecuteAsync(second[1]);
        await page.ShowOnlyCommand.ExecuteAsync(first[2]);
        Assert.AreEqual("Devices\n| where Logons == 41\n| where isnotempty(Logons)\n| where Note == \"say \\\"hi\\\"\"".ReplaceLineEndings(), page.Query);
        Assert.AreEqual(page.Query, runner.Asked);

        Assert.IsFalse(page.ShowOnlyCommand.CanExecute(second[2]));
        Assert.IsFalse(page.LeaveOutValueCommand.CanExecute(null));
        page.CopyValueCommand.Execute(second[2]);
        page.CopyValueCommand.Execute(null);
        Assert.AreEqual("bell\u0007", copied.Single());
    }

    [TestMethod]
    public async Task A_filter_is_added_but_not_run_while_the_query_has_a_problem_and_not_while_one_runs()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);
        await page.RunCommand.ExecuteAsync(null);
        ResultCell cell = page.Table!.Rows[0].Cells[0];

        page.Query = "Devices\n| where Name == \"web01";
        await page.ShowOnlyCommand.ExecuteAsync(cell);
        Assert.AreEqual(("Devices\n| where Name == \"web01\n| where tostring(Name) == \"web01\"".ReplaceLineEndings(), Clean), (page.Query.ReplaceLineEndings(), runner.Asked));
        Assert.IsTrue(page.HasProblems);

        page.IsRunning = true;
        Assert.IsFalse(page.ShowOnlyCommand.CanExecute(cell));
        page.IsRunning = false;
        Assert.IsTrue(page.ShowOnlyCommand.CanExecute(cell));
    }

    // Drawn in the zone chosen for times; the line a filter adds takes the time as the service gave it.
    [TestMethod]
    public async Task A_filter_on_a_time_takes_it_as_the_service_gave_it_not_as_drawn()
    {
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead"));
        StubRunner runner = new() { Answer = new(["Device", "LastSeen"], [["web01", "2026-12-16T08:44:00Z"]], TimeSpan.Zero) };
        HuntPageViewModel page = new(runner, "Devices", clock);
        await page.RunCommand.ExecuteAsync(null);
        ResultCell seen = page.Table!.Rows[0].Cells[1];
        Assert.IsFalse(page.ShowOnlyCommand.CanExecute(new ResultCell("web01", 80, 2)), "A cell of a column the result does not have.");

        await page.ShowOnlyCommand.ExecuteAsync(seen);

        Assert.AreEqual("2026-12-16 10:44:00", seen.Shown);
        StringAssert.Contains(page.Query, "2026-12-16T08:44:00Z", StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task The_window_chosen_goes_with_each_run_and_thirty_days_is_chosen_at_first()
    {
        StubRunner runner = new();
        HuntPageViewModel page = new(runner, Clean);
        Assert.AreEqual("30d* 7d 24h 1h", string.Join(' ', page.Windows.Select(choice => choice.Text + (choice.IsChosen ? "*" : string.Empty))));
        Assert.AreEqual(HuntWindow.LastMonth, page.Window);

        page.ChooseWindowCommand.Execute(page.Windows[2]);
        page.ChooseWindowCommand.Execute(null);
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual((HuntWindow.LastDay, HuntWindow.LastDay), (page.Window, runner.Window));
        Assert.AreEqual(1, page.Windows.Count(choice => choice.IsChosen));
        Assert.AreEqual("Query data from the last hour", page.Windows[3].Tip);
        Assert.StartsWith("Query data from the last 30 days", page.Windows[0].Tip);
        Assert.AreEqual("Query data from the last 7 days", page.Windows[1].Tip);
    }

    [TestMethod]
    public async Task A_query_runs_in_the_workspace_chosen_with_one_runner_for_each_workspace()
    {
        StubRunner defender = new();
        List<(WorkspaceRef Workspace, StubRunner Runner)> made = [];
        HuntPageViewModel page = new(defender, Clean, inWorkspace: workspace =>
        {
            StubRunner runner = new() { Answer = new(["Count"], [["7"]], TimeSpan.Zero) { Warnings = ["Log Analytics returned partial results: some shards failed."] } };
            made.Add((workspace, runner));
            return runner;
        }, workspace: WorkspaceRef.Parse("law-soc"));
        Assert.AreEqual((true, false, true, "law-soc"), (page.CanUseWorkspaces, page.InWorkspace, page.InDefender, page.Workspace));

        page.ChooseWhereCommand.Execute("workspace");
        page.ChooseWhereCommand.Execute("workspace");
        Assert.AreEqual((true, false), (page.InWorkspace, page.InDefender));
        await page.RunCommand.ExecuteAsync(null);
        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual(("law-soc", 1, Clean, null), (made.Single().Workspace.Value, made.Count, made.Single().Runner.Asked, defender.Asked));
        Assert.AreEqual("1 row. Log Analytics returned partial results: some shards failed.", page.ResultText);

        page.ChooseWhereCommand.Execute("defender");
        await page.RunCommand.ExecuteAsync(null);
        Assert.AreEqual(Clean, defender.Asked);
    }

    [TestMethod]
    public async Task A_workspace_that_names_none_is_said_and_nothing_is_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean, inWorkspace: _ => throw new InvalidOperationException("Not made for a workspace that names none.")) { InWorkspace = true, Workspace = "law soc" };

        await page.RunCommand.ExecuteAsync(null);

        Assert.AreEqual("law soc isn't a valid Log Analytics Workspace ID, resource ID or workspace name.", page.ErrorText);
        Assert.StartsWith("Use the Workspace ID", page.ErrorHint);
    }

    [TestMethod]
    public void Without_workspaces_there_is_no_choice_of_where_to_run()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        Assert.AreEqual((false, ""), (page.CanUseWorkspaces, page.Workspace));
    }

    // A runbook's hunt step, opened here as it runs: its query, its window and where it runs.
    [TestMethod]
    public void A_runbook_hunt_opens_with_its_window_and_workspace_and_the_query_typed_is_put_aside_with_its_own_window()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean, inWorkspace: _ => new StubRunner());
        page.ChooseWindowCommand.Execute(page.Windows.Single(choice => choice.Window == HuntWindow.LastHour));
        page.Query = "Devices\n| take 1";

        page.Open("SigninLogs | take 5", HuntWindow.LastWeek, "law-soc");

        Assert.AreEqual(("SigninLogs | take 5", HuntWindow.LastWeek, true, "law-soc"), (page.Query, page.Window, page.InWorkspace, page.Workspace));
        HuntChoice aside = page.Earlier.Single();
        Assert.AreEqual(("Devices\n| take 1", HuntWindow.LastHour), (aside.Query, aside.Window));

        page.Open("DeviceInfo | take 1", HuntWindow.LastDay, null);
        Assert.AreEqual((HuntWindow.LastDay, false), (page.Window, page.InWorkspace));
    }

    [TestMethod]
    public void A_runbook_hunt_for_a_workspace_opens_in_defender_where_workspaces_cannot_be_used()
    {
        HuntPageViewModel page = new(new StubRunner(), Clean);

        page.Open("SigninLogs | take 5", HuntWindow.LastWeek, "law-soc");

        Assert.IsFalse(page.InWorkspace);
        Assert.AreEqual("SigninLogs | take 5", page.Query);
    }

    // Use in a runbook hands on what was tried here: the query, its window, and its workspace when
    // it runs in one.
    [TestMethod]
    public void Use_in_a_runbook_hands_on_the_query_its_window_and_its_workspace_when_it_runs_in_one()
    {
        List<string> used = [];
        HuntPageViewModel page = new(new StubRunner(), "  " + Clean + "  ", inWorkspace: _ => new StubRunner(), useInRunbook: (query, window, workspace, entry) => used.Add($"{query}:{window}:{workspace ?? "defender"}:{entry?.Id ?? "typed"}"));
        Assert.IsTrue(page.CanUseInRunbook);
        page.ChooseWindowCommand.Execute(page.Windows.Single(choice => choice.Window == HuntWindow.LastWeek));
        page.UseInRunbookCommand.Execute(null);

        page.Open("SigninLogs | take 5", HuntWindow.LastDay, "law-soc");
        page.UseInRunbookCommand.Execute(null);
        page.Workspace = "  ";
        page.UseInRunbookCommand.Execute(null);

        Assert.AreEqual($"{Clean}:LastWeek:defender:typed|SigninLogs | take 5:LastDay:law-soc:typed|SigninLogs | take 5:LastDay:defender:typed", string.Join('|', used));
        page.Query = "   ";
        Assert.IsFalse(page.UseInRunbookCommand.CanExecute(null));
        Assert.IsFalse(new HuntPageViewModel(new StubRunner(), Clean).CanUseInRunbook);
        Assert.IsFalse(new HuntPageViewModel(new StubRunner(), Clean).UseInRunbookCommand.CanExecute(null));
    }

    // A hunt from the library, unchanged, goes with its name and description, and as its runbook's
    // step holds it: what its runbook gave it, declared empty here, is the new runbook's to give.
    [TestMethod]
    public void A_hunt_from_the_library_goes_to_a_runbook_with_its_name_and_as_its_step_holds_it()
    {
        HuntEntry device = new("fixes", "Missing security updates", "Counts the device's missing updates.", "let device = \"\";\nDeviceTvmSoftwareVulnerabilities | where DeviceName =~ device", "Device investigation", HuntWindow.LastWeek, "law-soc", "DeviceTvmSoftwareVulnerabilities | where DeviceName =~ device");
        List<HuntEntry?> handed = [];
        List<string> queries = [];
        HuntPageViewModel page = new(new StubRunner(), Clean, library: new HuntLibrary([.. Library.Entries, device]), useInRunbook: (query, _, _, entry) =>
        {
            queries.Add(query);
            handed.Add(entry);
        })
        {
            Query = "  AlertInfo\n| take 10 ",
        };

        page.UseInRunbookCommand.Execute(null);
        page.Query = device.Query;
        page.UseInRunbookCommand.Execute(null);
        page.Query = device.Query + "\n| take 1";
        page.UseInRunbookCommand.Execute(null);

        Assert.AreEqual("alerts|fixes|typed", string.Join('|', handed.Select(entry => entry?.Id ?? "typed")));
        Assert.AreEqual(("AlertInfo\n| take 10", device.StepQuery, device.Query + "\n| take 1"), (queries[0], queries[1], queries[2]));
    }

    private sealed class StubRunner : IHuntRunner
    {
        public HuntResult Answer { get; init; } = new(["Name"], [["web01"], ["web02"]], TimeSpan.Zero);

        public string? Asked { get; private set; }

        public LdoException? Refusal { get; set; }

        public Task<HuntResult>? Pending { get; init; }

        public HuntWindow? Window { get; private set; }

        public async Task<HuntResult> RunAsync(string query, HuntWindow window, CancellationToken cancellationToken)
        {
            Asked = query;
            Window = window;
            if (Refusal is not null)
            {
                throw Refusal;
            }

            return Pending is null ? Answer : await Pending.WaitAsync(cancellationToken);
        }
    }

    // The app's own checks let an operator with nothing after it through; Microsoft's parser does not.
    [TestMethod]
    public void Turning_microsofts_parser_on_or_off_checks_the_query_again()
    {
        KqlChecks checks = new();
        HuntPageViewModel page = new(new StubRunner(), "DeviceLogonEvents\n| where", checks: checks);
        Assert.IsFalse(page.HasProblems);
        Assert.IsTrue(page.RunCommand.CanExecute(null));

        checks.UsesMicrosoft = true;

        Assert.AreEqual("kql.kusto", page.Findings.Single().Code);
        Assert.IsTrue(page.HasErrors);
        Assert.IsFalse(page.RunCommand.CanExecute(null));

        checks.UsesMicrosoft = false;
        Assert.IsFalse(page.HasProblems);
    }

    // Defender has the last word on its tables: a column the app's copy does not know is a warning only.
    [TestMethod]
    public void A_warning_from_the_tables_is_listed_and_the_query_can_still_be_run()
    {
        HuntPageViewModel page = new(new StubRunner(), "DeviceInfo | where Colour == 'red'", checks: new KqlChecks(usesMicrosoft: true));

        Assert.IsTrue(page.HasProblems);
        Assert.IsFalse(page.HasErrors);
        Assert.IsFalse(page.Findings.Single().IsError);
        Assert.AreEqual(AppTexts.HuntProblemsCount.FormatCount(1), page.ProblemsText);
        Assert.IsTrue(page.RunCommand.CanExecute(null));
    }

    // A workspace's tables are not Defender's: there only the text is checked.
    [TestMethod]
    public void Moving_to_a_workspace_checks_the_text_alone()
    {
        HuntPageViewModel page = new(new StubRunner(), "SigninLogs | take 5", checks: new KqlChecks(usesMicrosoft: true), inWorkspace: _ => new StubRunner());
        Assert.IsTrue(page.HasProblems);

        page.ChooseWhereCommand.Execute("workspace");

        Assert.IsFalse(page.HasProblems);
    }
}
