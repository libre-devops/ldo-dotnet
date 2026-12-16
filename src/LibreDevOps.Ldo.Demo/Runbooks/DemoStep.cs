using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Demo.Runbooks;

/// <summary>A step of the made-up tenant: it waits a moment, then gives the answer written for it.</summary>
/// <param name="id">A short fixed name.</param>
/// <param name="kind">What sort of work the step stands in for.</param>
/// <param name="name">The step's name.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps that must succeed first.</param>
/// <param name="plan">What the step says it will send.</param>
/// <param name="clock">Tells the time, for the wait.</param>
/// <param name="delay">How long the step takes.</param>
/// <param name="answer">Gives the outcome, or throws, from which try this is (the first is 1) and what the earlier steps gave.</param>
internal sealed class DemoStep(
    string id,
    StepKind kind,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    IReadOnlyList<StepFact> plan,
    TimeProvider clock,
    TimeSpan delay,
    Func<int, IReadOnlyDictionary<string, StepOutcome>, StepOutcome> answer)
    : RunbookStep(id, kind, name, purpose, dependsOn)
{
    private int attempts;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = plan;

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        await Task.Delay(delay, clock, cancellationToken).ConfigureAwait(false);
        return answer(Interlocked.Increment(ref attempts), earlier);
    }
}
