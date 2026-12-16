using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>A named set of steps that is always run the same way: the rails a routine job runs on.</summary>
public sealed class Runbook
{
    /// <summary>Makes a runbook, and works out which steps can run side by side.</summary>
    /// <param name="id">A short fixed name, such as windows-11-daily-checks.</param>
    /// <param name="name">The runbook's name, as a person reads it.</param>
    /// <param name="purpose">What the runbook is for.</param>
    /// <param name="steps">The steps. Each may depend only on steps listed before it.</param>
    /// <exception cref="ArgumentException">Two steps share an id, or a step depends on one that is not before it.</exception>
    public Runbook(string id, Phrase name, Phrase purpose, IReadOnlyList<RunbookStep> steps)
    {
        Id = id;
        Name = name;
        Purpose = purpose;
        Steps = steps;

        // Listing a step after what it depends on is what rules out a circle.
        Dictionary<string, int> stageOf = [];
        List<List<RunbookStep>> stages = [];
        foreach (RunbookStep step in steps)
        {
            int stage = 0;
            foreach (string dependency in step.DependsOn)
            {
                if (!stageOf.TryGetValue(dependency, out int before))
                {
                    throw new ArgumentException($"The step {step.Id} depends on {dependency}, which is not a step listed before it.", nameof(steps));
                }

                stage = Math.Max(stage, before + 1);
            }

            if (!stageOf.TryAdd(step.Id, stage))
            {
                throw new ArgumentException($"Two steps have the id {step.Id}.", nameof(steps));
            }

            while (stages.Count <= stage)
            {
                stages.Add([]);
            }

            stages[stage].Add(step);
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
}
