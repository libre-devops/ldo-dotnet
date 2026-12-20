namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// A person's answer to a manual check: Done, Found something or Skip, and a note of their own. The
/// note is text only, kept as typed but made plain: line breaks made \n, any other control
/// character made a space, and the spaces around it taken off.
/// </summary>
public sealed record ManualAnswer
{
    /// <summary>The most characters a note has.</summary>
    public const int LongestNote = 2_000;

    /// <summary>Makes the answer.</summary>
    /// <param name="verdict">How they answered.</param>
    /// <param name="note">Their note as typed; none when null or blank.</param>
    /// <exception cref="ArgumentException">The note is longer than <see cref="LongestNote" />, or they found something and wrote no note to say what.</exception>
    public ManualAnswer(ManualVerdict verdict, string? note = null)
    {
        string plain = Plain(note);
        if (plain.Length > LongestNote)
        {
            throw new ArgumentException($"A note has at most {LongestNote} characters.", nameof(note));
        }

        if (verdict == ManualVerdict.Found && plain.Length == 0)
        {
            throw new ArgumentException("Found something needs a note saying what was found.", nameof(note));
        }

        Verdict = verdict;
        Note = plain;
    }

    /// <summary>How they answered.</summary>
    public ManualVerdict Verdict { get; }

    /// <summary>Their note, made plain; empty when they wrote none.</summary>
    public string Note { get; }

    /// <summary>A note as the answer keeps it: line breaks made \n, any other control character but a tab made a space, and the spaces around it taken off.</summary>
    /// <param name="note">The note as typed, or null.</param>
    /// <returns>The note; empty for none.</returns>
    public static string Plain(string? note) => note is null
        ? string.Empty
        : new string([.. note.ReplaceLineEndings("\n").Select(letter => char.IsControl(letter) && letter is not ('\n' or '\t') ? ' ' : letter)]).Trim();
}
