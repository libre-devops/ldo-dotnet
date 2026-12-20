using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>What a step that finished has to show for it.</summary>
/// <param name="Summary">One sentence saying what happened. A step that could not read everything says so here, since a Jira record carries the summary and not the facts.</param>
/// <param name="Facts">What came back, piece by piece.</param>
/// <param name="Table">The table that came back, when there was one.</param>
/// <param name="NeedsAttention">Whether what came back is not what the step expected, and someone should look: the step still did its part.</param>
/// <param name="Incomplete">
/// Whether the step could not read everything it was meant to: an area, a vault or a subscription
/// it could not read, a read cut short at its most, results the service said are partial, or
/// nothing there for it to read. What it found is then not all there is: it needs attention, and it
/// never counts as having found none.
/// </param>
public sealed record StepOutcome(Phrase Summary, IReadOnlyList<StepFact> Facts, StepTable? Table = null, bool NeedsAttention = false, bool Incomplete = false)
{
    /// <summary>Whether someone should look at what came back: when it is not what the step expected, and always when the read was incomplete.</summary>
    public bool NeedsAttention
    {
        get => field || Incomplete;
        init;
    } = NeedsAttention;
}
