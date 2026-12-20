namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// Works out the order a runbook's steps run in from what each waits for: a step runs in the stage
/// after the latest of the steps it waits for, and the steps of one stage run side by side. A
/// runbook runs by it and the builder draws by it, so a runbook is never drawn in an order it
/// would not run in.
/// </summary>
public static class StepStages
{
    /// <summary>
    /// Where each step sits. It never refuses a runbook that cannot run, so one still being built
    /// can be drawn: a step that waits for one not listed before it is placed as if it did not,
    /// and its place says so, as it does for a step whose id is taken.
    /// </summary>
    /// <typeparam name="T">What a step is held as.</typeparam>
    /// <param name="steps">The steps, in the order they are listed.</param>
    /// <param name="id">A step's id.</param>
    /// <param name="waitsFor">The ids of the steps a step waits for.</param>
    /// <returns>Each step's place, in the order the steps are listed.</returns>
    public static IReadOnlyList<StepPlace> Of<T>(IReadOnlyList<T> steps, Func<T, string> id, Func<T, IEnumerable<string>> waitsFor)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(waitsFor);

        // Only steps listed before are known as each is placed: that is what rules out a circle.
        Dictionary<string, int> stageOf = new(StringComparer.Ordinal);
        List<int> lanesIn = [];
        List<StepPlace> placed = [];
        foreach (T step in steps)
        {
            string own = id(step);
            int stage = 0;
            List<string> waits = [];
            List<string> unknown = [];
            foreach (string other in waitsFor(step).Distinct(StringComparer.Ordinal))
            {
                if (stageOf.TryGetValue(other, out int before))
                {
                    stage = Math.Max(stage, before + 1);
                    waits.Add(other);
                }
                else
                {
                    unknown.Add(other);
                }
            }

            bool repeat = !stageOf.TryAdd(own, stage);
            while (lanesIn.Count <= stage)
            {
                lanesIn.Add(0);
            }

            placed.Add(new StepPlace(own, stage, lanesIn[stage]++, 0, waits, unknown, repeat));
        }

        return [.. placed.Select(place => place with { LanesInStage = lanesIn[place.Stage] })];
    }
}
