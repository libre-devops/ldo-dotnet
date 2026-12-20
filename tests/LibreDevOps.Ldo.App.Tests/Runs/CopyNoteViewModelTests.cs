using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class CopyNoteViewModelTests
{
    [TestMethod]
    public void A_note_is_shown_while_it_says_something_and_tells_whoever_shows_it()
    {
        CopyNoteViewModel note = new(() => true);
        List<string?> told = [];
        note.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        Assert.IsFalse(note.IsShown);

        note.Say("Copied from Daily checks, which has changed since.", "Hides this note.");

        Assert.AreEqual((true, "Hides this note."), (note.IsShown, note.DismissTip));
        Assert.Contains(nameof(CopyNoteViewModel.IsShown), told);
    }

    [TestMethod]
    public void A_note_not_kept_dismissed_says_why_and_its_next_words_clear_it()
    {
        bool kept = false;
        CopyNoteViewModel note = new(() => kept);
        note.Say("Copied from Daily checks, which has changed since.", "Hides this note.");

        note.DismissCommand.Execute(null);
        Assert.AreEqual((true, AppTexts.RunsCopiedNotKept.Format()), (note.HasProblem, note.Problem));

        kept = true;
        note.Say(string.Empty, string.Empty);
        Assert.AreEqual((false, false), (note.IsShown, note.HasProblem));
    }
}
