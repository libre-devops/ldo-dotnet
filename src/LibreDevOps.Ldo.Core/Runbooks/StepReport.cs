namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Where one step stands: sent each time that changes, and kept as the run's result.</summary>
/// <param name="StepId">The step's id.</param>
/// <param name="State">Where the step has got to.</param>
/// <param name="Outcome">What the step has to show, once it has succeeded.</param>
/// <param name="Error">What stopped the step, once it has failed.</param>
/// <param name="Took">How long the step ran for, once it has finished.</param>
public sealed record StepReport(string StepId, StepState State, StepOutcome? Outcome, Exception? Error, TimeSpan Took);
