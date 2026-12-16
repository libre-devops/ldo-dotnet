using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Tests.Runs;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class BuilderPageViewModelTests
{
    private readonly OwnRunbooksInMemory own = new();
    private readonly Shelf shelf = new();
    private readonly List<string> copied = [];
    private readonly List<ToastEventArgs> toasts = [];
    private bool clipboardBusy;

    private static IReadOnlyList<RunbookSettings> Team => RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks));

    [TestMethod]
    public void A_daily_mde_check_is_built_from_blocks_and_saved_to_the_rail()
    {
        BuilderPageViewModel page = Page();
        Assert.AreEqual(("Give the runbook a name.", false, ""), (page.ProblemText, page.SaveCommand.CanExecute(null), page.StateText));

        page.DraftName = "Morning MDE check";
        Assert.AreEqual("Add a step: drag one in from the right.", page.ProblemText);
        page.AddCommand.Execute(Block("pim"));
        PimStepViewModel pim = (PimStepViewModel)page.Selected!;
        Assert.AreEqual(("Step 1: give the role to activate.", "Choose the role to activate"), (page.ProblemText, pim.Summary));
        pim.Role = "Security Reader";
        page.AddCommand.Execute(Block("incidents"));
        page.Drop(Block("sign-in"), 2);

        // A step chosen takes the next one after it; with none chosen it goes at the end.
        page.ChooseCommand.Execute(page.Steps[0]);
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        Assert.AreEqual("Step 4: give the hunt a name, to tell it apart.", page.ProblemText);
        hunt.Name = "Defender switched off";
        hunt.Query = "DeviceTvmSecureConfigurationAssessment\n| where IsCompliant == 0";
        hunt.Expect.ChooseCommand.Execute(hunt.Expect.Choices[1]);
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "ops-7";

        Assert.AreEqual(("", "Not saved", true), (page.ProblemText, page.StateText, page.SaveCommand.CanExecute(null)));
        Assert.AreEqual("sign-in pim incidents hunt jira", string.Join(' ', page.Steps.Select(step => step.Id)));
        Assert.AreEqual("1 2 3 4 5", string.Join(' ', page.Steps.Select(step => step.Number)));
        Assert.AreEqual("Activates Security Reader in Entra roles", pim.Summary);
        Assert.AreEqual("Open incidents, high · over 24h · expects none", page.Steps[2].Summary);
        Assert.AreEqual("DeviceTvmSecureConfigurationAssessment · over 24h · expects none", hunt.Summary);
        Assert.Contains("\"morning-mde-check\": {", page.CodeText);
        Assert.Contains("\"after\": [\n            \"incidents\",\n            \"hunt\"\n          ],\n          \"issue\": \"OPS-7\"", page.CodeText.ReplaceLineEndings("\n"));

        page.SaveCommand.Execute(null);

        RunbookSettings saved = own.Read().Runbooks.Single();
        Assert.AreEqual(("morning-mde-check", 5), (saved.Id, saved.Steps.Count));
        Assert.AreSame(saved.Name, shelf.Put.Single().Name);
        Assert.AreEqual(("Saved", false, true), (page.StateText, page.IsDirty, page.IsSaved));
        Assert.AreEqual("Morning MDE check", page.Mine.Single().Name);
        Assert.IsTrue(page.Mine.Single().IsOpen);
        Assert.AreEqual("Saved Morning MDE check. It is on the rail.", toasts.Single().Text);
        Assert.AreEqual(RunbookJson.Write([saved]), page.CodeText);
    }

    [TestMethod]
    public void A_sign_in_is_always_first_and_only_once_and_steps_move_round_it()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("hunt"));
        page.AddCommand.Execute(Block("incidents"));
        page.Drop(Block("sign-in"), 2);
        BuilderStepViewModel signIn = page.Steps[0];
        page.Drop(Block("sign-in"), 3);

        Assert.AreEqual("sign-in hunt incidents", Ids(page));
        Assert.AreSame(signIn, page.Selected);

        page.UpCommand.Execute(page.Steps[1]);
        page.Drop(signIn, 3);
        page.Drop(page.Steps[2], 0);
        Assert.AreEqual("sign-in incidents hunt", Ids(page));

        page.DownCommand.Execute(page.Steps[1]);
        page.DownCommand.Execute(page.Steps[2]);
        page.Drop(page.Steps[1], 3);
        Assert.AreEqual("sign-in incidents hunt", Ids(page));

        page.Drop(Block("hunt"), 1);
        Assert.AreEqual("sign-in hunt-2 incidents hunt", Ids(page));
        page.RemoveCommand.Execute(page.Steps[1]);
        page.RemoveCommand.Execute(page.Steps[1]);
        Assert.AreEqual(("sign-in hunt", null), (Ids(page), page.Selected));
    }

    [TestMethod]
    public void A_step_chosen_opens_and_a_new_one_goes_after_it()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("pim"));
        page.AddCommand.Execute(Block("hunt"));
        page.ChooseCommand.Execute(page.Steps[0]);
        Assert.AreEqual((true, false), (page.Steps[0].IsSelected, page.Steps[1].IsSelected));

        page.AddCommand.Execute(Block("incidents"));
        Assert.AreEqual("pim incidents hunt", Ids(page));

        page.ChooseCommand.Execute(page.Steps[1]);
        Assert.IsNull(page.Selected);
        Assert.IsFalse(page.Steps[1].IsSelected);
    }

    [TestMethod]
    public void Where_a_dragged_step_would_go_is_shown_and_cleared_when_it_drops()
    {
        BuilderPageViewModel page = Page();
        page.AddCommand.Execute(Block("pim"));
        page.AddCommand.Execute(Block("hunt"));

        page.ShowDrop(1);
        Assert.AreEqual((false, true, false), (page.Steps[0].IsDropBefore, page.Steps[1].IsDropBefore, page.IsDropAtEnd));
        page.ShowDrop(2);
        Assert.AreEqual((false, true), (page.Steps[1].IsDropBefore, page.IsDropAtEnd));
        page.Drop("not a step", 0);
        Assert.AreEqual((false, false, "pim hunt"), (page.Steps[1].IsDropBefore, page.IsDropAtEnd, Ids(page)));
    }

    [TestMethod]
    public void A_pim_step_asks_for_a_reason_and_takes_a_scope_only_in_azure()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Roles";
        page.AddCommand.Execute(Block("pim"));
        PimStepViewModel pim = (PimStepViewModel)page.Selected!;
        pim.Role = "Reader";
        pim.Scope = "/subscriptions/0000";
        pim.Reason = " ";

        Assert.AreEqual(("Step 1: give a reason, which PIM asks for.", false), (page.ProblemText, pim.ShowsScope));
        pim.Reason = "Checks";
        Assert.DoesNotContain("scope", page.CodeText);

        pim.Area.ChooseCommand.Execute(pim.Area.Choices[2]);
        pim.Duration.ChooseCommand.Execute(pim.Duration.Choices[2]);

        Assert.IsTrue(pim.ShowsScope);
        Assert.Contains("\"area\": \"azure\"", page.CodeText);
        Assert.Contains("\"scope\": \"/subscriptions/0000\"", page.CodeText);
        Assert.Contains("\"duration\": \"4h\"", page.CodeText);
        Assert.AreEqual("Activates Reader in Azure", pim.Summary);
    }

    [TestMethod]
    public void A_jira_record_needs_a_good_key_and_a_check_before_it()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Record";
        page.AddCommand.Execute(Block("jira"));
        JiraRecordStepViewModel jira = (JiraRecordStepViewModel)page.Selected!;
        Assert.AreEqual(("Step 1: give an issue key, such as OPS-123.", "Give the issue to comment on"), (page.ProblemText, jira.Summary));

        jira.Issue = "OPS-1";
        Assert.AreEqual(("Step 1: a Jira record needs a check before it: a hunt, incidents or devices.", "Comments on OPS-1"), (page.ProblemText, jira.Summary));

        page.Drop(Block("incidents"), 0);
        page.Steps[0].Name = "Queue";
        Assert.AreEqual(("", "Queue"), (page.ProblemText, page.Steps[0].Title));
    }

    [TestMethod]
    public void Opening_another_asks_before_changes_are_lost()
    {
        own.Keep([.. Team.Select(runbook => runbook with { Id = "mine", Name = "Mine" })]);
        BuilderPageViewModel page = Page();
        page.DraftName = "Half done";

        page.OpenCommand.Execute(page.Mine.Single());
        Assert.AreEqual(("Half done has changes not saved.", "Half done"), (page.UnsavedText, page.DraftName));
        page.KeepEditingCommand.Execute(null);
        Assert.IsFalse(page.HasUnsaved);

        page.OpenCommand.Execute(page.Mine.Single());
        page.DiscardCommand.Execute(null);
        Assert.AreEqual(("Mine", "mine", false, "Saved"), (page.DraftName, page.EditingId, page.IsDirty, page.StateText));
        Assert.AreEqual("sign-in pim updates jira", Ids(page));
        Assert.AreEqual(("Devices behind on updates", "DeviceTvmSoftwareVulnerabilities · over 7d · expects none"), (page.Steps[2].Title, page.Steps[2].Summary));

        page.OpenCommand.Execute(page.Mine.Single());
        page.NewCommand.Execute(null);
        Assert.AreEqual(("", null, 0), (page.DraftName, page.EditingId, page.Steps.Count));
    }

    [TestMethod]
    public void A_team_runbook_is_copied_as_a_new_one_of_the_persons_own_never_over_the_teams()
    {
        BuilderPageViewModel page = Page();
        Assert.IsTrue(page.HasTeam);
        Assert.AreEqual(("Windows 11 daily checks", "4 steps"), (page.Team[0].Name, page.Team[0].StepsText));
        Assert.StartsWith("Copy Windows 11 daily checks to change", page.Team[0].CopyTip);

        page.CopyTeamCommand.Execute(page.Team[0]);
        page.SaveCommand.Execute(null);
        page.CopyTeamCommand.Execute(page.Team[0]);
        page.DraftName = "Windows 11 daily checks";
        page.SaveCommand.Execute(null);

        Assert.AreEqual("windows-11-daily-checks-mine windows-11-daily-checks-2", string.Join(' ', own.Read().Runbooks.Select(runbook => runbook.Id)));
        Assert.AreEqual("Checks the Windows 11 estate and records what it found.", own.Read().Runbooks[0].Purpose);
        Assert.AreEqual("Keeps the day's record.", own.Read().Runbooks[0].Steps[3].Basics.Purpose);
    }

    [TestMethod]
    public void Deleting_asks_first_then_takes_it_off_the_rail()
    {
        BuilderPageViewModel page = Saved("Gone soon");
        Assert.IsTrue(page.DeleteCommand.CanExecute(null));

        page.DeleteCommand.Execute(null);
        Assert.AreEqual("Delete Gone soon? Its past runs are kept.", page.DeleteAskText);
        page.KeepItCommand.Execute(null);
        Assert.IsFalse(page.IsAskingDelete);

        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.IsEmpty(own.Read().Runbooks);
        Assert.AreEqual("gone-soon", shelf.Taken.Single());
        Assert.AreEqual((false, "", false), (page.HasMine, page.DraftName, page.DeleteCommand.CanExecute(null)));
        Assert.AreEqual("Deleted Gone soon.", toasts[^1].Text);
    }

    [TestMethod]
    public void A_runbook_running_is_left_alone_until_it_finishes()
    {
        BuilderPageViewModel page = Saved("Busy");
        shelf.Running.Add("busy");
        page.DraftPurpose = "Changed";

        page.SaveCommand.Execute(null);
        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.AreEqual("Busy is running: save once it finishes.", toasts[^1].Text);
        Assert.IsTrue(toasts[^2].IsFailure);
        Assert.IsNull(own.Read().Runbooks.Single().Purpose);
        Assert.HasCount(1, shelf.Put);
        Assert.IsEmpty(shelf.Taken);
    }

    [TestMethod]
    public void A_file_that_cannot_be_written_or_read_keeps_what_is_there()
    {
        BuilderPageViewModel page = Saved("Kept");
        own.Fails = true;
        page.DraftPurpose = "Changed";

        page.SaveCommand.Execute(null);
        page.DeleteCommand.Execute(null);
        page.DeleteForGoodCommand.Execute(null);

        Assert.AreEqual("Kept could not be saved: the file could not be written. Try again.", toasts[^1].Text);
        Assert.IsTrue(page.IsDirty);

        BrokenFile broken = new();
        BuilderPageViewModel stuck = new(broken, Team, shelf, Copy) { DraftName = "Any" };
        stuck.AddCommand.Execute(Block("sign-in"));
        Assert.IsTrue(stuck.HasFileProblem);
        Assert.StartsWith("Your runbooks file cannot be read, so nothing is saved over it: ", stuck.FileProblem);
        Assert.IsFalse(stuck.SaveCommand.CanExecute(null));
    }

    [TestMethod]
    public void The_code_is_copied_and_the_palette_starts_a_new_one()
    {
        BuilderPageViewModel page = Page();
        page.CopyCodeCommand.Execute(null);
        clipboardBusy = true;
        page.CopyCodeCommand.Execute(null);

        Assert.StartsWith("{\n  \"runbooks\": {\n    \"my-runbook\": {", copied.Single().ReplaceLineEndings("\n"));
        Assert.AreEqual(("Copied the JSON of New runbook.", true), (toasts[0].Text, toasts[1].IsFailure));
        Assert.AreEqual("Build a runbook of your own", page.PaletteActions.Single().Name);
        Assert.HasCount(8, page.Blocks);
    }

    [TestMethod]
    public void A_runbook_saved_elsewhere_is_listed_when_the_page_is_shown_again_and_one_with_a_teams_id_is_left_out()
    {
        BuilderPageViewModel page = Page();
        own.Keep([.. Team, .. Team.Select(runbook => runbook with { Id = "later", Name = "Later" })]);

        page.IsShown = true;

        Assert.AreEqual("Later", page.Mine.Single().Name);
    }

    [TestMethod]
    public void A_devices_check_expects_none_gone_quiet_for_a_month_and_a_record_takes_it_in()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Sensors";
        page.AddCommand.Execute(Block("devices"));
        DevicesStepViewModel devices = (DevicesStepViewModel)page.Selected!;
        Assert.AreEqual("Not seen for 30 days · expects none", devices.Summary);

        devices.Days.ChooseCommand.Execute(devices.Days.Choices[0]);
        page.AddCommand.Execute(Block("jira"));
        ((JiraRecordStepViewModel)page.Selected!).Issue = "OPS-2";

        Assert.AreEqual(("", "7 days"), (page.ProblemText, devices.Days.Choices[0].Text));
        Assert.Contains("\"older_than\": \"7d\"", page.CodeText);
        Assert.Contains("\"after\": [\n            \"devices\"\n          ]", page.CodeText.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public void The_settings_files_own_rules_have_the_last_word()
    {
        BuilderPageViewModel page = Page();
        page.DraftName = "Rules";
        page.AddCommand.Execute(Block("hunt"));
        HuntStepViewModel hunt = (HuntStepViewModel)page.Selected!;
        hunt.Name = "Hunt";
        hunt.Query = "DeviceInfo";
        hunt.Window.ChooseCommand.Execute(hunt.Window.Choices[0]);

        Assert.AreEqual(string.Empty, page.ProblemText);
        Assert.IsNotNull(SettingsFile.Parse(page.CodeText, "x").Table("runbooks"));
        Assert.Contains("\"window\": \"1h\"", page.CodeText);
    }

    private static StepBlock Block(string kind) => StepBlock.Of(kind);

    private static string Ids(BuilderPageViewModel page) => string.Join(' ', page.Steps.Select(step => step.Id));

    private BuilderPageViewModel Saved(string name)
    {
        BuilderPageViewModel page = Page();
        page.DraftName = name;
        page.AddCommand.Execute(Block("sign-in"));
        page.SaveCommand.Execute(null);
        return page;
    }

    private BuilderPageViewModel Page()
    {
        BuilderPageViewModel page = new(own, Team, shelf, Copy);
        page.Toasted += (_, note) => toasts.Add(note);
        return page;
    }

    private bool Copy(string text)
    {
        if (clipboardBusy)
        {
            return false;
        }

        copied.Add(text);
        return true;
    }

    private sealed class Shelf : IRunbookShelf
    {
        public List<RunbookSettings> Put { get; } = [];

        public List<string> Taken { get; } = [];

        public HashSet<string> Running { get; } = [];

        public bool IsRunning(string id) => Running.Contains(id);

        void IRunbookShelf.Put(RunbookSettings runbook) => Put.Add(runbook);

        public void Take(string id) => Taken.Add(id);
    }

    private sealed class BrokenFile : IOwnRunbooks
    {
        public string Where => "my-runbooks.json";

        public OwnRunbooksRead Read() => new([], Problem.Of(new TextEntry("x", "Bad.").With()));

        public bool Keep(IReadOnlyList<RunbookSettings> runbooks) => throw new InvalidOperationException("A broken file is never written over.");
    }
}
