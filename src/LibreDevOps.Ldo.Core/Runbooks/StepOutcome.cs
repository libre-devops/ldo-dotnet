using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What a step that finished has to show for it.</summary>
/// <param name="Summary">One sentence saying what happened.</param>
/// <param name="Facts">What came back, piece by piece.</param>
/// <param name="Table">The table that came back, when there was one.</param>
/// <param name="NeedsAttention">Whether what came back is not what the step expected, and someone should look: the step still did its part.</param>
public sealed record StepOutcome(Phrase Summary, IReadOnlyList<StepFact> Facts, StepTable? Table = null, bool NeedsAttention = false);
