namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// When a step runs: only if the steps before it that it asks about, each of which it waits for,
/// ended a certain way, such as only if any of the checks found rows. A step whose condition is not
/// met is not needed: it does not run, and the steps after it run as if it had done its part.
/// </summary>
public sealed record StepCondition
{
    /// <summary>A condition on one step.</summary>
    /// <param name="stepId">The step it asks about.</param>
    /// <param name="test">What it asks of that step.</param>
    public StepCondition(string stepId, StepTest test)
        : this([stepId], test)
    {
    }

    /// <summary>A condition on several steps, or, naming none, on every step its step waits for.</summary>
    /// <param name="stepIds">The steps it asks about, in order; none for every step its step waits for.</param>
    /// <param name="test">What it asks of them.</param>
    public StepCondition(IReadOnlyList<string> stepIds, StepTest test)
    {
        ArgumentNullException.ThrowIfNull(stepIds);
        StepIds = [.. stepIds];
        Test = test;
    }

    /// <summary>The steps it asks about, in order; empty when it asks about every step its step waits for.</summary>
    public IReadOnlyList<string> StepIds { get; }

    /// <summary>What it asks of them.</summary>
    public StepTest Test { get; }

    /// <summary>Whether it names no step, so asks about every step its step waits for, as a Jira record asks about the checks it records.</summary>
    public bool AsksWaits => StepIds.Count == 0;

    /// <summary>The steps it asks about, for a step that waits for these.</summary>
    /// <param name="waits">The ids of the steps its step waits for.</param>
    /// <returns>The ids it names, or the ids its step waits for when it names none.</returns>
    public IReadOnlyList<string> Asks(IReadOnlyList<string> waits) => AsksWaits ? waits : StepIds;

    /// <summary>
    /// Whether what one step came back with meets it. A read that was incomplete never found none:
    /// what it could not read may hold what it looks for.
    /// </summary>
    /// <param name="outcome">What that step came back with; null when it did not run, which never meets it.</param>
    /// <returns>Whether it is met.</returns>
    public bool MetBy(StepOutcome? outcome) => outcome is not null && Test switch
    {
        StepTest.FoundSome => outcome.Table is { Rows.Count: > 0 },
        StepTest.FoundNone => !outcome.Incomplete && outcome.Table is not { Rows.Count: > 0 },
        StepTest.NeedsLook => outcome.NeedsAttention,
        StepTest.LooksFine or _ => !outcome.NeedsAttention,
    };

    /// <summary>
    /// Whether what became of the steps it asks about meets it. Found some and a warning ask whether
    /// any of those that ran did so. Found none and passed ask it of every one, and one that failed,
    /// was cancelled, was skipped or read only in part never answers it: nobody knows what it would
    /// have found. A step turned off, or not needed by a condition of its own, is left out; with none
    /// left, it is not met. Of one step this is <see cref="MetBy(StepOutcome?)" /> of what it gave.
    /// </summary>
    /// <param name="reports">What became of each step it asks about.</param>
    /// <returns>Whether it is met.</returns>
    public bool MetBy(IEnumerable<StepReport> reports)
    {
        ArgumentNullException.ThrowIfNull(reports);
        StepReport[] counted = [.. reports.Where(report => report.State is not (StepState.TurnedOff or StepState.NotNeeded))];
        return Test is StepTest.FoundSome or StepTest.NeedsLook
            ? counted.Any(report => report.State == StepState.Succeeded && MetBy(report.Outcome))
            : counted.Length > 0 && counted.All(report => report.State == StepState.Succeeded && MetBy(report.Outcome));
    }

    /// <summary>Whether another condition asks the same of the same steps, in the same order.</summary>
    /// <param name="other">The other condition.</param>
    /// <returns>Whether it does.</returns>
    public bool Equals(StepCondition? other) =>
        other is not null && Test == other.Test && StepIds.SequenceEqual(other.StepIds, StringComparer.Ordinal);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = new();
        hash.Add(Test);
        foreach (string id in StepIds)
        {
            hash.Add(id, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}
