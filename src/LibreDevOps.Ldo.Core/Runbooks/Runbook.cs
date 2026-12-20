using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>A named set of steps that is always run the same way: the rails a routine job runs on.</summary>
public sealed class Runbook
{
    private readonly IReadOnlyDictionary<string, StepCondition> conditions;

    /// <summary>Makes a runbook, and works out which steps can run side by side.</summary>
    /// <param name="id">A short fixed name, such as windows-11-daily-checks.</param>
    /// <param name="name">The runbook's name, as a person reads it.</param>
    /// <param name="purpose">What the runbook is for.</param>
    /// <param name="steps">The steps. Each may depend only on steps listed before it.</param>
    /// <param name="onlyIf">What a step runs only if, by its id; a step not named always runs. Each step a condition asks about must be one it waits for, and one that names none asks about what its step waits for.</param>
    /// <param name="inputs">What it asks for when it is run, shared with the steps that read it; nothing when not given.</param>
    /// <exception cref="ArgumentException">Two steps share an id, a step depends on one that is not before it, or a condition asks about a step its step does not wait for, or about the steps of one that waits for none.</exception>
    public Runbook(string id, Phrase name, Phrase purpose, IReadOnlyList<RunbookStep> steps, IReadOnlyDictionary<string, StepCondition>? onlyIf = null, RunInputs? inputs = null)
    {
        Inputs = inputs ?? RunInputs.None;
        Id = id;
        Name = name;
        Purpose = purpose;
        Steps = steps;
        conditions = onlyIf ?? new Dictionary<string, StepCondition>();
        foreach ((string stepId, StepCondition condition) in conditions)
        {
            // What a step runs only if is known only once the steps it asks about have run.
            if (steps.FirstOrDefault(each => each.Id == stepId) is not { } step)
            {
                throw new ArgumentException($"There is no step {stepId} to run only if.", nameof(onlyIf));
            }

            if (condition.StepIds.FirstOrDefault(asked => !step.DependsOn.Contains(asked, StringComparer.Ordinal)) is { } unwaited)
            {
                throw new ArgumentException($"The step {stepId} runs only if {unwaited}, which it does not wait for.", nameof(onlyIf));
            }

            if (condition.AsksWaits && step.DependsOn.Count == 0)
            {
                throw new ArgumentException($"The step {stepId} runs only if the steps it waits for, and it waits for none.", nameof(onlyIf));
            }
        }

        // Placed as the builder draws it; listing a step after what it depends on is what rules out a circle.
        IReadOnlyList<StepPlace> places = StepStages.Of(steps, step => step.Id, step => step.DependsOn);
        List<List<RunbookStep>> stages = [];
        for (int index = 0; index < places.Count; index++)
        {
            StepPlace place = places[index];
            if (place.Unknown.Count > 0)
            {
                throw new ArgumentException($"The step {place.Id} depends on {place.Unknown[0]}, which is not a step listed before it.", nameof(steps));
            }

            if (place.IsRepeat)
            {
                throw new ArgumentException($"Two steps have the id {place.Id}.", nameof(steps));
            }

            while (stages.Count <= place.Stage)
            {
                stages.Add([]);
            }

            stages[place.Stage].Add(steps[index]);
        }

        Stages = stages;
    }

    /// <summary>A short fixed name.</summary>
    public string Id { get; }

    /// <summary>The runbook's name, as a person reads it.</summary>
    public Phrase Name { get; }

    /// <summary>What the runbook is for.</summary>
    public Phrase Purpose { get; }

    /// <summary>The steps, in the order they were listed.</summary>
    public IReadOnlyList<RunbookStep> Steps { get; }

    /// <summary>
    /// The steps in the order they run: every step of a stage needs only steps of earlier stages,
    /// so the steps of one stage run side by side.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<RunbookStep>> Stages { get; }

    /// <summary>What it asks for when it is run, and what this run was given.</summary>
    public RunInputs Inputs { get; }

    /// <summary>
    /// Done as each run starts, a run again of what was left over included, before any step: such
    /// as forgetting that a sign-in needed a person, so a run after the person signed in elsewhere
    /// asks again rather than answering from what was refused before. Nothing when not set.
    /// </summary>
    public Action? Starting { get; init; }

    /// <summary>What a step runs only if, when it has a condition.</summary>
    /// <param name="stepId">The step's id.</param>
    /// <returns>Its condition, or null when it always runs.</returns>
    public StepCondition? OnlyIf(string stepId) => conditions.GetValueOrDefault(stepId);

    /// <summary>The steps a step's condition asks about, in order: those it names, or every step it waits for.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The ids, or none when it always runs.</returns>
    public IReadOnlyList<string> Asked(RunbookStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return OnlyIf(step.Id)?.Asks(step.DependsOn) ?? [];
    }
}
