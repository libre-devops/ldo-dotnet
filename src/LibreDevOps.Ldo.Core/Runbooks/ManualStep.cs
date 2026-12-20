using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// A check a person makes by hand, such as reading the team's shared mailbox. When its turn comes it
/// asks the person, through <see cref="Asks" />, showing its instructions and its link, and waits for
/// their answer: Done succeeds, its summary the note or "Done."; Found something succeeds with a
/// warning, its summary the note; Skip ends it not needed, "Skipped.", and the steps after it run as
/// if it had done its part. Stopping the run stops the wait. It sends nothing anywhere, and the steps
/// that don't wait for it run meanwhile.
/// </summary>
public sealed class ManualStep : RunbookStep
{
    /// <summary>The most characters its instructions have.</summary>
    public const int LongestInstructions = 2_000;

    // The longest link taken: far past any page's address, short of what a browser refuses.
    private const int LongestLink = 2_000;

    /// <summary>Makes the step.</summary>
    /// <param name="id">A short fixed name, unique in its runbook.</param>
    /// <param name="name">The step's name, as a person reads it.</param>
    /// <param name="purpose">What the step is for.</param>
    /// <param name="dependsOn">The ids of the steps that must succeed before it asks.</param>
    /// <param name="instructions">What the person is to do, in their team's words: lines of text.</param>
    /// <param name="link">A page that helps them do it, such as the shared mailbox; none when null.</param>
    /// <exception cref="ArgumentException">
    /// The instructions are blank, longer than <see cref="LongestInstructions" /> or hold a control
    /// character other than a tab or a line break; or the link is not an absolute https address, or
    /// holds a user name or password.
    /// </exception>
    public ManualStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn, string instructions, Uri? link = null)
        : base(id, StepKind.Manual, name, purpose, dependsOn)
    {
        if (!IsInstructions(instructions))
        {
            throw new ArgumentException($"Instructions are text of at most {LongestInstructions} characters, with no control characters but tabs and line breaks.", nameof(instructions));
        }

        Instructions = instructions.ReplaceLineEndings("\n");
        Link = StepLinks.Checked(link, nameof(link));
    }

    /// <summary>Whether instructions as written are ones a manual check takes: not blank, at most <see cref="LongestInstructions" /> characters, with no control characters but tabs and line breaks.</summary>
    /// <param name="instructions">The instructions.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsInstructions(string? instructions) =>
        !string.IsNullOrWhiteSpace(instructions)
        && instructions.Length <= LongestInstructions
        && !instructions.Any(letter => char.IsControl(letter) && letter is not ('\t' or '\r' or '\n'));

    /// <summary>A link as written, once it is one a manual check may offer: an absolute https address with no user name or password, the spaces around it taken off.</summary>
    /// <param name="link">The link as written.</param>
    /// <returns>The address, or null when it isn't one.</returns>
    public static Uri? LinkFrom(string? link) =>
        link?.Trim() is { Length: > 0 and <= LongestLink } text && Uri.TryCreate(text, UriKind.Absolute, out Uri? address) && StepLinks.IsSafe(address)
            ? address
            : null;

    /// <summary>What the person is to do, its line breaks \n.</summary>
    public string Instructions { get; }

    /// <summary>A page that helps them do it, an absolute https address; null when there is none.</summary>
    public Uri? Link { get; }

    /// <summary>
    /// Who is asked: the runbook's page, which sets itself here once it is made. A run with no one to
    /// ask fails the step, saying so, and nothing else.
    /// </summary>
    public IAsksPerson? Asks { get; set; }

    /// <inheritdoc />
    public override bool AsksPerson => true;

    /// <summary>What an answer makes of the step: its outcome, as <see cref="ManualStep" /> says.</summary>
    /// <param name="answer">The person's answer.</param>
    /// <returns>The outcome.</returns>
    public static StepOutcome Outcome(ManualAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        return answer.Verdict switch
        {
            ManualVerdict.Found => new StepOutcome(Written(answer.Note), [], NeedsAttention: true),
            ManualVerdict.Skipped => new StepOutcome(CoreTexts.ManualSkipped.With(), []) { NotNeeded = true },
            ManualVerdict.Done or _ => new StepOutcome(answer.Note.Length > 0 ? Written(answer.Note) : CoreTexts.ManualDone.With(), []),
        };
    }

    /// <summary>The person's note in what a manual check gave: its summary, when that is their own words.</summary>
    /// <param name="outcome">What the check gave; null when it gave nothing.</param>
    /// <returns>The note; empty when they wrote none, or the outcome is not one an answer made.</returns>
    public static string NoteOf(StepOutcome? outcome) =>
        outcome?.Summary is { } summary && summary.Code == CoreTexts.Written.Id ? summary.ToString() : string.Empty;

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        IAsksPerson asks = Asks ?? throw new InvalidOperationException("The manual check has no one to ask: its runbook's page was never made.");
        return Outcome(await asks.AskAsync(this, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// In a preview a manual check asks nothing, and nobody waits: it says that a run asks here, and
    /// the steps after it go on as they would after an answer of Done.
    /// </summary>
    /// <param name="earlier">What each step this one depends on gave in the preview, by its id.</param>
    /// <param name="cancellationToken">Not used: nothing is waited for.</param>
    /// <returns>An outcome that asked nothing.</returns>
    public override Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        Task.FromResult(new StepOutcome(CoreTexts.ManualPreview.With(), []) { Planned = true });

    private static Phrase Written(string note) => CoreTexts.Written.With(new TextValue("text", note));
}
