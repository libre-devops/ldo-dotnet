namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>News of one change while a plan is carried out.</summary>
/// <param name="Position">Where it comes, counted from one.</param>
/// <param name="Count">How many there are to send.</param>
/// <param name="Key">The row's key.</param>
/// <param name="Step">Where it has got to.</param>
/// <param name="Outcome">What became of it, once finished.</param>
public sealed record ChangeProgress(int Position, int Count, string Key, ChangeStep Step, ChangeOutcome? Outcome);
