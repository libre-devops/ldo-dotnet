namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Where one step stands: sent each time that changes, and kept as the run's result.</summary>
/// <param name="StepId">The step's id.</param>
/// <param name="State">Where the step has got to.</param>
/// <param name="Outcome">What the step has to show, once it has succeeded, or once it said itself that it was not needed.</param>
/// <param name="Error">What stopped the step, once it has failed.</param>
/// <param name="Took">How long the step ran for, once it has finished.</param>
public sealed record StepReport(string StepId, StepState State, StepOutcome? Outcome, Exception? Error, TimeSpan Took)
{
    /// <summary>
    /// Whether the step is done with, so a run again keeps it as it ended: it succeeded, or it said
    /// itself that it was not needed, as a manual check the person skipped. A step not needed by its
    /// run condition is looked at again, as is one that failed, was skipped, was stopped or never
    /// started.
    /// </summary>
    public bool IsSettled => State == StepState.Succeeded || (State == StepState.NotNeeded && Outcome is not null);
}
