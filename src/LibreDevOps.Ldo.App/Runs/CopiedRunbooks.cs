using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// What the person's own runbooks copied from a team runbook say about it: that the team's has
/// changed since it was copied, when its hash is not the one the copy keeps, or that it has been
/// removed. One note for each runbook, shared by every page that shows it. Dismissing one keeps the
/// team runbook's hash as it is now in the person's own file, or once it has been removed, the
/// link itself goes, so it is never said again.
/// </summary>
public sealed class CopiedRunbooks
{
    private readonly IOwnRunbooks own;

    // Each team runbook's name and hash as read now; null when they couldn't be read, so that no copy
    // says its team runbook has gone when the settings file is only broken.
    private readonly Dictionary<string, (string Name, string Hash)>? team;

    private readonly Dictionary<string, CopyNoteViewModel> notes = new(StringComparer.Ordinal);

    /// <summary>Makes them.</summary>
    /// <param name="own">Where the person's own runbooks are kept, and a note dismissed with them.</param>
    /// <param name="team">The team's runbooks as read now; null when they couldn't be read, so nothing is said.</param>
    public CopiedRunbooks(IOwnRunbooks own, IReadOnlyList<RunbookSettings>? team)
    {
        ArgumentNullException.ThrowIfNull(own);
        this.own = own;
        if (team is not null)
        {
            this.team = new Dictionary<string, (string Name, string Hash)>(StringComparer.Ordinal);
            foreach (RunbookSettings runbook in team)
            {
                // The first of an id is the one the rail shows.
                _ = this.team.TryAdd(runbook.Id, (runbook.Name, CopiedFrom.HashOf(runbook)));
            }
        }
    }

    /// <summary>
    /// The note on one of the person's own runbooks: the one made already for its id, which knows
    /// whether it has been dismissed since, or one made from the runbook as it was read.
    /// </summary>
    /// <param name="runbook">The runbook, as it was read from the person's own file.</param>
    /// <returns>Its note.</returns>
    public CopyNoteViewModel For(RunbookSettings runbook)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        if (!notes.TryGetValue(runbook.Id, out CopyNoteViewModel? note))
        {
            string id = runbook.Id;
            note = new CopyNoteViewModel(() => Dismiss(id));
            notes[id] = note;
            Say(note, runbook.CopiedFrom);
        }

        return note;
    }

    /// <summary>
    /// Says what a runbook just saved says, in place of what one of its id said before: a runbook
    /// deleted and another saved under its id is another runbook.
    /// </summary>
    /// <param name="runbook">The runbook as it was kept.</param>
    public void Saved(RunbookSettings runbook) => Say(For(runbook), runbook.CopiedFrom);

    private void Say(CopyNoteViewModel note, CopiedFrom? link)
    {
        if (team is null || link is null)
        {
            note.Say(string.Empty, string.Empty);
        }
        else if (team.TryGetValue(link.Id, out (string Name, string Hash) theirs))
        {
            note.Say(
                string.Equals(theirs.Hash, link.Hash, StringComparison.Ordinal) ? string.Empty : AppTexts.RunsCopiedChanged.Format(new TextValue("name", theirs.Name)),
                AppTexts.RunsCopiedDismissTip.Format());
        }
        else
        {
            note.Say(AppTexts.RunsCopiedGone.Format(new TextValue("name", link.Name)), AppTexts.RunsCopiedDismissGoneTip.Format());
        }
    }

    // Read again, as another profile's frame or the builder may have kept the runbooks since: only
    // the link of this one changes, whatever else is not saved in the builder.
    private bool Dismiss(string id)
    {
        CopyNoteViewModel note = notes[id];
        if (team is null)
        {
            return true;
        }

        OwnRunbooksRead read = own.Read();
        if (read.Problem is not null)
        {
            return false;
        }

        List<RunbookSettings> all = [.. read.Runbooks];
        int at = all.FindIndex(runbook => runbook.Id == id);
        if (at < 0)
        {
            // Deleted since: there is nothing left to say it on.
            note.Say(string.Empty, string.Empty);
            return true;
        }

        CopiedFrom? now = all[at].CopiedFrom is { } link && team.TryGetValue(link.Id, out (string Name, string Hash) theirs)
            ? new CopiedFrom(link.Id, theirs.Name, theirs.Hash)
            : null;
        all[at] = all[at] with { CopiedFrom = now };
        if (!own.Keep(all))
        {
            return false;
        }

        Say(note, now);
        return true;
    }
}
