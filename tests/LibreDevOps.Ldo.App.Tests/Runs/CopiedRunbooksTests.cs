using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class CopiedRunbooksTests
{
    private readonly OwnRunbooksInMemory own = new();

    private static RunbookSettings Team => RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks)).Single();

    // The team's runbook once its hunt looks back a day in place of a week, under a new name.
    private static RunbookSettings TeamChanged => RunbookSettings.AllFrom(RunbookSettingsTests.File(RunbookSettingsTests.DailyChecks
        .Replace("\"7d\"", "\"24h\"", StringComparison.Ordinal)
        .Replace("\"name\": \"Windows 11 daily checks\"", "\"name\": \"Windows 11 morning checks\"", StringComparison.Ordinal))).Single();

    private static RunbookSettings CopyOf(RunbookSettings team, string id = "my-daily-checks") =>
        team with { Id = id, Name = $"Copy of {team.Name}", CopiedFrom = CopiedFrom.Of(team) };

    [TestMethod]
    public void A_copy_says_nothing_while_its_team_runbook_is_as_it_was_copied_or_only_renamed()
    {
        RunbookSettings copy = CopyOf(Team);
        _ = own.Keep([copy]);

        Assert.IsFalse(new CopiedRunbooks(own, [Team]).For(copy).IsShown);
        Assert.IsFalse(new CopiedRunbooks(own, [Team with { Name = "Daily", Purpose = null }]).For(copy).IsShown);
    }

    [TestMethod]
    public void A_copy_says_its_team_runbook_has_changed_and_dismissed_keeps_the_new_hash_and_nothing_else()
    {
        RunbookSettings other = CopyOf(Team, "other");
        RunbookSettings copy = CopyOf(Team);
        _ = own.Keep([other, copy]);
        RunbookSettings changed = TeamChanged;
        CopiedRunbooks copies = new(own, [changed]);

        CopyNoteViewModel note = copies.For(copy);

        Assert.AreEqual(AppTexts.RunsCopiedChanged.Format(new TextValue("name", "Windows 11 morning checks")), note.Text);
        Assert.AreEqual(AppTexts.RunsCopiedDismissTip.Format(), note.DismissTip);
        note.DismissCommand.Execute(null);
        Assert.AreEqual((false, false), (note.IsShown, note.HasProblem));
        RunbookSettings kept = own.Read().Runbooks[1];
        Assert.AreEqual(CopiedFrom.Of(changed), kept.CopiedFrom);
        Assert.AreEqual(RunbookJson.Write([copy]), RunbookJson.Write([kept]));
        Assert.AreSame(other, own.Read().Runbooks[0]);
        Assert.IsFalse(new CopiedRunbooks(own, [changed]).For(kept).IsShown);
    }

    [TestMethod]
    public void A_copy_whose_team_runbook_is_removed_says_so_until_dismissed_and_never_again()
    {
        RunbookSettings copy = CopyOf(Team);
        _ = own.Keep([copy]);
        CopyNoteViewModel note = new CopiedRunbooks(own, []).For(copy);

        Assert.AreEqual(AppTexts.RunsCopiedGone.Format(new TextValue("name", "Windows 11 daily checks")), note.Text);
        Assert.AreEqual(AppTexts.RunsCopiedDismissGoneTip.Format(), note.DismissTip);
        note.DismissCommand.Execute(null);

        Assert.IsFalse(note.IsShown);
        RunbookSettings kept = own.Read().Runbooks.Single();
        Assert.IsNull(kept.CopiedFrom);
        Assert.IsFalse(new CopiedRunbooks(own, [TeamChanged]).For(kept).IsShown);
    }

    [TestMethod]
    public void A_runbook_copied_before_copies_were_linked_says_nothing_and_nothing_is_said_when_the_team_runbooks_couldnt_be_read()
    {
        Assert.IsFalse(new CopiedRunbooks(own, [TeamChanged]).For(CopyOf(Team) with { CopiedFrom = null }).IsShown);

        RunbookSettings copy = CopyOf(Team);
        _ = own.Keep([copy]);
        CopyNoteViewModel unknown = new CopiedRunbooks(own, null).For(copy);
        Assert.IsFalse(unknown.IsShown);
        unknown.DismissCommand.Execute(null);
        Assert.AreSame(copy, own.Read().Runbooks.Single());
    }

    [TestMethod]
    public void A_note_that_cant_be_kept_dismissed_stays_and_says_so()
    {
        RunbookSettings copy = CopyOf(Team);
        _ = own.Keep([copy]);
        own.Fails = true;
        CopyNoteViewModel note = new CopiedRunbooks(own, [TeamChanged]).For(copy);

        note.DismissCommand.Execute(null);

        Assert.IsTrue(note.IsShown);
        Assert.AreEqual(AppTexts.RunsCopiedNotKept.Format(), note.Problem);
        own.Fails = false;
        note.DismissCommand.Execute(null);
        Assert.AreEqual((false, false), (note.IsShown, note.HasProblem));
    }

    [TestMethod]
    public void A_note_isnt_dismissed_over_a_file_that_cant_be_read()
    {
        CopyNoteViewModel note = new CopiedRunbooks(new BrokenFile(), [TeamChanged]).For(CopyOf(Team));

        note.DismissCommand.Execute(null);

        Assert.AreEqual((true, true), (note.IsShown, note.HasProblem));
    }

    [TestMethod]
    public void A_runbook_deleted_since_has_nothing_to_keep_and_says_nothing_once_dismissed()
    {
        CopyNoteViewModel note = new CopiedRunbooks(own, [TeamChanged]).For(CopyOf(Team));

        note.DismissCommand.Execute(null);

        Assert.IsFalse(note.IsShown);
        Assert.IsEmpty(own.Read().Runbooks);
    }

    [TestMethod]
    public void Every_page_of_a_runbook_shares_its_note_and_one_saved_under_its_id_says_its_own()
    {
        CopiedRunbooks copies = new(own, [TeamChanged]);
        RunbookSettings copy = CopyOf(Team);
        CopyNoteViewModel note = copies.For(copy);
        Assert.IsTrue(note.IsShown);

        Assert.AreSame(note, copies.For(copy with { CopiedFrom = null }));
        Assert.IsTrue(note.IsShown);
        copies.Saved(copy with { CopiedFrom = null });
        Assert.IsFalse(note.IsShown);
        copies.Saved(CopyOf(Team, "another"));
        Assert.IsTrue(copies.For(CopyOf(Team, "another")).IsShown);
    }

    private sealed class BrokenFile : IOwnRunbooks
    {
        public string Where => "my-runbooks.json";

        public OwnRunbooksRead Read() => new([], Problem.Of(new TextEntry("x", "Bad.").With()));

        public bool Keep(IReadOnlyList<RunbookSettings> runbooks) => throw new InvalidOperationException("A broken file is never written over.");
    }
}
