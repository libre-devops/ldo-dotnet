using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>One step of a runbook: a single piece of work against one service.</summary>
/// <remarks>
/// A step knows nothing of the steps beside it. It is given what the steps it depends on gave,
/// does its one thing, and says what happened. That is what lets one fail without the rest.
/// </remarks>
/// <param name="id">A short fixed name, unique in its runbook, such as pim.</param>
/// <param name="kind">What sort of work the step does.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for, in a sentence or two.</param>
/// <param name="dependsOn">The ids of the steps that must succeed before this one starts.</param>
public abstract class RunbookStep(string id, StepKind kind, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn)
{
    /// <summary>A short fixed name, unique in its runbook.</summary>
    public string Id { get; } = id;

    /// <summary>What sort of work the step does.</summary>
    public StepKind Kind { get; } = kind;

    /// <summary>The step's name, as a person reads it.</summary>
    public Phrase Name { get; } = name;

    /// <summary>What the step is for.</summary>
    public Phrase Purpose { get; } = purpose;

    /// <summary>The ids of the steps that must succeed before this one starts.</summary>
    public IReadOnlyList<string> DependsOn { get; } = dependsOn;

    /// <summary>What the step will send, as far as that is known before it runs.</summary>
    public virtual IReadOnlyList<StepFact> Plan => [];

    /// <summary>
    /// Whether running it may change something: a role activated, a comment or an issue written. A
    /// runbook holding such a step only runs when a person presses Run, never by itself.
    /// </summary>
    public virtual bool Changes => false;

    /// <summary>
    /// Whether it records what the steps it waits for found, as a Jira comment or a new issue does.
    /// Such a step runs once any of them succeeded, not only once every one did their part, so one
    /// check that failed doesn't lose what the others found; it is told what became of each, by
    /// <see cref="RecordAsync" />. False unless a step says otherwise.
    /// </summary>
    public virtual bool Records => false;

    /// <summary>
    /// Whether it waits for a person's answer when its turn comes, as a manual check does. A
    /// runbook holding such a step only runs when a person presses Run, never by itself. False
    /// unless a step says otherwise.
    /// </summary>
    public virtual bool AsksPerson => false;

    /// <summary>Does the step's work.</summary>
    /// <param name="earlier">What each step this one depends on gave, by its id.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>What happened. A step that cannot do its work throws.</returns>
    public abstract Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken);

    /// <summary>
    /// Does the work of a step that <see cref="Records" /> what the steps it waits for found, told
    /// what became of each: what it gave, or that it failed and why, was cancelled, was skipped, was
    /// turned off, or was not needed. Unless a step says otherwise, it is given what those that
    /// succeeded gave, as <see cref="RunAsync" /> is.
    /// </summary>
    /// <param name="waited">What became of each step it waits for, in the order it waits for them.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>What happened. A step that cannot do its work throws.</returns>
    public virtual Task<StepOutcome> RecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        RunAsync(Succeeded(waited), cancellationToken);

    /// <summary>
    /// Does the step's work in a preview: every read is made, and nothing is changed. A step that
    /// changes nothing runs as it always does. One that <see cref="Changes" /> makes the reads it
    /// makes before it sends, and gives a <see cref="StepOutcome.Planned" /> outcome saying what a run
    /// would send, without sending it; unless it says otherwise, it is not run at all, and says so.
    /// </summary>
    /// <param name="earlier">What each step this one depends on gave in the preview, by its id.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>What happened, or what would. A step that cannot do its work throws, as a run would.</returns>
    public virtual Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        Changes ? Task.FromResult(NotPreviewed) : RunAsync(earlier, cancellationToken);

    /// <summary>
    /// Does the work of a step that <see cref="Records" /> in a preview, told what became of each step
    /// it waits for there. A step that changes nothing records as it always does; unless a step that
    /// changes something says otherwise, it is given what those that succeeded gave, as
    /// <see cref="PreviewAsync" /> is.
    /// </summary>
    /// <param name="waited">What became of each step it waits for, in the order it waits for them.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>What happened, or what would. A step that cannot do its work throws, as a run would.</returns>
    public virtual Task<StepOutcome> PreviewRecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        Changes ? PreviewAsync(Succeeded(waited), cancellationToken) : RecordAsync(waited, cancellationToken);

    // A step that changes something and has no preview of its own: it sends nothing, and the steps
    // after it go on as they would after a step that planned its change.
    private static StepOutcome NotPreviewed => new(CoreTexts.StepNotPreviewed.With(), [], NeedsAttention: true) { Planned = true };

    // What the steps waited for that succeeded gave, by id.
    private static Dictionary<string, StepOutcome> Succeeded(IReadOnlyList<StepReport> waited)
    {
        ArgumentNullException.ThrowIfNull(waited);
        Dictionary<string, StepOutcome> earlier = [];
        foreach (StepReport report in waited.Where(report => report.State == StepState.Succeeded && report.Outcome is not null))
        {
            earlier[report.StepId] = report.Outcome!;
        }

        return earlier;
    }
}
