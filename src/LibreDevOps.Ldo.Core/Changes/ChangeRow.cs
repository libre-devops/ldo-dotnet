namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>A change that was to be sent, and what became of it.</summary>
/// <typeparam name="TChange">The feature's own row.</typeparam>
/// <param name="Change">The row.</param>
/// <param name="Outcome">What became of it.</param>
public sealed record ChangeRow<TChange>(TChange Change, ChangeOutcome Outcome)
    where TChange : PlannedChange;
