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

    /// <summary>Does the step's work.</summary>
    /// <param name="earlier">What each step this one depends on gave, by its id.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>What happened. A step that cannot do its work throws.</returns>
    public abstract Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken);
}
