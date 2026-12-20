namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>One run of a runbook, as the run history keeps it.</summary>
/// <param name="RunbookId">The runbook's id.</param>
/// <param name="Started">When the run started, in UTC.</param>
/// <param name="Took">How long it ran for.</param>
/// <param name="Again">Whether it ran again only what had failed or been skipped in the run before.</param>
/// <param name="Steps">How each step ended.</param>
public sealed record RunRecord(string RunbookId, DateTimeOffset Started, TimeSpan Took, bool Again, IReadOnlyList<StepRecord> Steps)
{
    /// <summary>How many steps succeeded.</summary>
    public int Done => Steps.Count(step => step.State == StepState.Succeeded);

    /// <summary>How many steps were turned off.</summary>
    public int TurnedOff => Steps.Count(step => step.State == StepState.TurnedOff);

    /// <summary>How many steps did not run because what they run only if was not so, or were manual checks the person skipped.</summary>
    public int NotNeeded => Steps.Count(step => step.State == StepState.NotNeeded);

    /// <summary>How many of those not needed were manual checks the person skipped: those that say so, where a step whose condition was not met says nothing.</summary>
    public int SkippedChecks => Steps.Count(step => step.State == StepState.NotNeeded && step.Summary is not null);

    /// <summary>How many steps were to run: all of them but those turned off or not needed.</summary>
    public int ToRun => Steps.Count - TurnedOff - NotNeeded;

    /// <summary>Whether every step succeeded, apart from those turned off or not needed, and at least one ran.</summary>
    public bool AllDone => Done > 0 && Done == ToRun;

    /// <summary>How many steps succeeded with something someone should look at.</summary>
    public int ToLookAt => Steps.Count(step => step.NeedsAttention);

    /// <summary>Keeps what a run's reports say.</summary>
    /// <param name="runbookId">The runbook's id.</param>
    /// <param name="started">When the run started.</param>
    /// <param name="took">How long it ran for.</param>
    /// <param name="again">Whether it ran again what was left over from the run before.</param>
    /// <param name="reports">Each step's report at the end of the run.</param>
    /// <returns>The record.</returns>
    public static RunRecord Of(string runbookId, DateTimeOffset started, TimeSpan took, bool again, IEnumerable<StepReport> reports) =>
        new(runbookId, started.ToUniversalTime(), took, again, [.. reports.Select(StepRecord.Of)]);
}
