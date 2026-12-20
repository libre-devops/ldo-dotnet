using CommunityToolkit.Mvvm.Input;
using LibreDevOps.Ldo.App.Shell;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Shell;

[TestClass]
public sealed class ToastsViewModelTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));

    [TestMethod]
    public void A_note_goes_after_six_seconds_but_a_failure_stays_until_it_is_closed()
    {
        ToastsViewModel toasts = new(clock);
        toasts.Show(new ToastEventArgs("Global Reader: Done"));
        toasts.Show(new ToastEventArgs("Jira refused the comment.", isFailure: true));

        clock.Advance(ToastsViewModel.Stay - TimeSpan.FromMilliseconds(1));
        Assert.AreEqual(2, toasts.Items.Count);
        clock.Advance(TimeSpan.FromMilliseconds(1));

        ToastViewModel failure = toasts.Items.Single();
        Assert.AreEqual(("Jira refused the comment.", true), (failure.Text, failure.IsFailure));
        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.HasCount(1, toasts.Items);

        failure.CloseCommand.Execute(null);
        Assert.IsEmpty(toasts.Items);
    }

    [TestMethod]
    public void A_note_asking_something_of_the_person_stays_until_it_is_closed_and_is_no_failure()
    {
        ToastsViewModel toasts = new(clock);
        toasts.Show(new ToastEventArgs("Scheduled runbook: Morning is ready.", stays: true));

        clock.Advance(TimeSpan.FromMinutes(10));

        ToastViewModel note = toasts.Items.Single();
        Assert.AreEqual((true, false), (note.Stays, note.IsFailure));
        Assert.IsTrue(new ToastEventArgs("Failed.", isFailure: true).Stays, "A failure stays too.");
    }

    [TestMethod]
    public void A_note_about_a_page_opens_it_and_goes_and_one_about_none_has_no_open_button()
    {
        List<string> opened = [];
        ToastsViewModel toasts = new(clock, opened.Add);
        toasts.Show(new ToastEventArgs("Saved Morning to My runbooks.", opens: "runs/morning"));
        toasts.Show(new ToastEventArgs("Copied."));
        ToastViewModel about = toasts.Items[0];

        Assert.AreEqual((true, false), (about.CanOpen, toasts.Items[1].CanOpen));
        Assert.IsFalse(toasts.Items[1].OpenCommand.CanExecute(null));
        Assert.AreEqual("Open page for notification: Saved Morning to My runbooks.", about.OpenName);
        about.OpenCommand.Execute(null);

        Assert.AreEqual("runs/morning", opened.Single());
        Assert.AreEqual("Copied.", toasts.Items.Single().Text);
    }

    // A note telling of something that can be undone has Undo: pressed, it undoes it and goes. Once
    // it can no longer be undone, as when something else was since, its Undo is off.
    [TestMethod]
    public void A_note_with_undo_undoes_what_it_tells_of_and_goes_and_its_undo_is_off_once_it_cannot()
    {
        ToastsViewModel toasts = new(clock);
        bool may = true;
        int undone = 0;
        RelayCommand undo = new(() => undone++, () => may);
        toasts.Show(new ToastEventArgs("Removed Failed sign-ins.", undo: undo));
        toasts.Show(new ToastEventArgs("Copied."));
        ToastViewModel removed = toasts.Items[0];
        int told = 0;
        removed.UndoCommand.CanExecuteChanged += (_, _) => told++;

        Assert.AreEqual((true, false), (removed.CanUndo, toasts.Items[1].CanUndo));
        Assert.IsFalse(toasts.Items[1].UndoCommand.CanExecute(null));
        Assert.AreEqual("Undo for notification: Removed Failed sign-ins.", removed.UndoName);

        may = false;
        undo.NotifyCanExecuteChanged();
        Assert.AreEqual((1, false), (told, removed.UndoCommand.CanExecute(null)));

        may = true;
        undo.NotifyCanExecuteChanged();
        removed.UndoCommand.Execute(null);
        Assert.AreEqual((1, "Copied."), (undone, toasts.Items.Single().Text));
    }

    [TestMethod]
    public void With_no_pages_to_show_a_note_about_one_has_no_open_button()
    {
        ToastsViewModel toasts = new(clock);
        toasts.Show(new ToastEventArgs("Saved Morning.", opens: "runs/morning"));

        Assert.IsFalse(toasts.Items.Single().CanOpen);
    }

    [TestMethod]
    public void A_note_stays_while_the_pointer_or_the_focus_is_on_it_and_its_time_starts_again_when_they_leave()
    {
        ToastsViewModel toasts = new(clock);
        toasts.Show(new ToastEventArgs("Settings reloaded."));
        ToastViewModel toast = toasts.Items.Single();

        clock.Advance(TimeSpan.FromSeconds(5));
        toast.IsPointedAt = true;
        toast.HasFocus = true;
        clock.Advance(TimeSpan.FromMinutes(1));
        toast.IsPointedAt = false;
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.IsTrue(toast.IsHeld);
        Assert.HasCount(1, toasts.Items);

        toast.HasFocus = false;
        clock.Advance(ToastsViewModel.Stay - TimeSpan.FromMilliseconds(1));
        Assert.HasCount(1, toasts.Items);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.IsEmpty(toasts.Items);
    }

    [TestMethod]
    public void At_most_three_show_newest_last_and_a_fourth_pushes_the_oldest_out_even_a_failure()
    {
        ToastsViewModel toasts = new(clock);
        toasts.Show(new ToastEventArgs("one", isFailure: true));
        toasts.Show(new ToastEventArgs("two"));
        toasts.Show(new ToastEventArgs("three"));
        toasts.Show(new ToastEventArgs("four"));

        Assert.AreEqual("two three four", string.Join(' ', toasts.Items.Select(toast => toast.Text)));
        SpokenLines.AssertEachSaysWhatItIs(toasts);

        // A note pushed out or closed is gone for good: its time running out later changes nothing.
        ToastViewModel two = toasts.Items[0];
        two.CloseCommand.Execute(null);
        two.IsPointedAt = true;
        two.IsPointedAt = false;
        clock.Advance(ToastsViewModel.Stay);
        Assert.IsEmpty(toasts.Items);
    }

    [TestMethod]
    public void A_note_is_shown_whole_and_nothing_is_not_a_note() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new ToastsViewModel(clock).Show(null!));
}
