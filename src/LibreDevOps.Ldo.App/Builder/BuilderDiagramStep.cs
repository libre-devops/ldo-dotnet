using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Builder;

/// <summary>
/// A step of the runbook being built as its diagram draws it: a box in the column of the stage it
/// will run in, with a line from each step it will wait for, as the runbook would be saved.
/// </summary>
public sealed class BuilderDiagramStep : IDiagramStep
{
    /// <summary>Places a step.</summary>
    /// <param name="step">The step.</param>
    /// <param name="place">Where it runs, as <see cref="StepStages" /> placed it.</param>
    public BuilderDiagramStep(BuilderStepViewModel step, StepPlace place)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(place);
        Step = step;
        Stage = place.Stage;
        Lane = place.Lane;
        LanesInStage = place.LanesInStage;
        DependsOn = place.Waits;
    }

    /// <summary>The step, whose name, number and summary its box shows, and whose card it opens.</summary>
    public BuilderStepViewModel Step { get; }

    /// <inheritdoc />
    public string Id => Step.Id;

    /// <summary>The steps listed before it that it waits for: one it waits for that is not before it is a problem the builder names, and is not drawn.</summary>
    public IReadOnlyList<string> DependsOn { get; }

    /// <inheritdoc />
    public int Stage { get; }

    /// <inheritdoc />
    public int Lane { get; }

    /// <inheritdoc />
    public int LanesInStage { get; }

    /// <summary>A runbook being built has not run: its lines are drawn as those of steps still to come.</summary>
    public StepState State => StepState.Waiting;

    /// <summary>The steps of a runbook as it would be saved, column by column, each column from the top.</summary>
    /// <param name="steps">The builder's steps, in order.</param>
    /// <param name="written">Each step as the settings file writes it, in the same order: what it waits for is read from these.</param>
    /// <returns>The steps to draw; none when the two lists do not match.</returns>
    public static IReadOnlyList<BuilderDiagramStep> Of(IReadOnlyList<BuilderStepViewModel> steps, IReadOnlyList<StepSettings> written)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(written);
        if (steps.Count != written.Count)
        {
            return [];
        }

        IReadOnlyList<StepPlace> places = StepStages.Of(written, step => step.Basics.Id, step => step.Basics.After);
        return [.. steps.Select((step, index) => new BuilderDiagramStep(step, places[index])).OrderBy(step => step.Stage).ThenBy(step => step.Lane)];
    }

    /// <summary>Whether two lists draw the same: the same steps in the same places, waiting for the same steps.</summary>
    /// <param name="one">One list.</param>
    /// <param name="other">The other.</param>
    /// <returns>Whether they do.</returns>
    public static bool Same(IReadOnlyList<BuilderDiagramStep> one, IReadOnlyList<BuilderDiagramStep> other)
    {
        ArgumentNullException.ThrowIfNull(one);
        ArgumentNullException.ThrowIfNull(other);
        return one.Count == other.Count && one.Zip(other).All(pair => pair.First.DrawsAs(pair.Second));
    }

    /// <summary>What a screen reader says for it as a line of a list: its number, its name and what it is set up to do.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Step.HeaderName;

    private bool DrawsAs(BuilderDiagramStep other) =>
        ReferenceEquals(Step, other.Step)
        && (Stage, Lane, LanesInStage) == (other.Stage, other.Lane, other.LanesInStage)
        && DependsOn.SequenceEqual(other.DependsOn, StringComparer.Ordinal);
}
