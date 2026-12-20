namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// When a step runs: only if a step before it, which it waits for, ended a certain way, such as
/// only if the alerts check found some. A step whose condition is not met is not needed: it does
/// not run, and the steps after it run as if it had done its part.
/// </summary>
/// <param name="StepId">The step it asks about.</param>
/// <param name="Test">What it asks of that step.</param>
public sealed record StepCondition(string StepId, StepTest Test)
{
    /// <summary>
    /// Whether what the step it asks about came back with meets it. A read that was incomplete
    /// never found none: what it could not read may hold what it looks for.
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
}
