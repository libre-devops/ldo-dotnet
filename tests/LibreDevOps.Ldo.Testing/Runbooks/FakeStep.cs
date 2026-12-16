using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Testing.Runbooks;

/// <summary>A runbook step for tests: it does what the test gives it to do, and remembers being run.</summary>
/// <param name="id">The step's id.</param>
/// <param name="dependsOn">The ids of the steps it needs.</param>
/// <param name="work">What the step does when it is run.</param>
public sealed class FakeStep(string id, IReadOnlyList<string> dependsOn, Func<IReadOnlyDictionary<string, StepOutcome>, CancellationToken, Task<StepOutcome>> work)
    : RunbookStep(id, StepKind.Query, NameText.With(new TextValue("id", id)), PurposeText.With(new TextValue("id", id)), dependsOn)
{
    private static readonly TextEntry NameText = new("test.step.name", "Step {id}");
    private static readonly TextEntry PurposeText = new("test.step.purpose", "Does what step {id} is for.");
    private static readonly TextEntry Done = new("test.step.done", "Step {id} is done.");
    private static readonly TextEntry BookName = new("test.book.name", "A runbook for tests");
    private int runs;

    /// <summary>How many times the step has been run.</summary>
    public int Runs => runs;

    /// <summary>What the step was given the last time it was run.</summary>
    public IReadOnlyDictionary<string, StepOutcome>? Given { get; private set; }

    /// <summary>Makes a step that succeeds at once.</summary>
    /// <param name="id">The step's id.</param>
    /// <param name="dependsOn">The ids of the steps it needs.</param>
    /// <returns>The step.</returns>
    public static FakeStep Passing(string id, params string[] dependsOn) => new(id, dependsOn, (_, _) => Task.FromResult(Outcome(id)));

    /// <summary>Makes a step that fails at once.</summary>
    /// <param name="id">The step's id.</param>
    /// <param name="error">What it fails with.</param>
    /// <param name="dependsOn">The ids of the steps it needs.</param>
    /// <returns>The step.</returns>
    public static FakeStep Failing(string id, Exception error, params string[] dependsOn) =>
        new(id, dependsOn, (_, _) => Task.FromException<StepOutcome>(error));

    /// <summary>Gives the outcome a passing step has.</summary>
    /// <param name="id">The step's id.</param>
    /// <returns>An outcome that names the step.</returns>
    public static StepOutcome Outcome(string id) => new(Done.With(new TextValue("id", id)), []);

    /// <summary>Makes a runbook, called book, of some steps.</summary>
    /// <param name="steps">The steps, each after the ones it needs.</param>
    /// <returns>The runbook.</returns>
    public static Runbook Book(params RunbookStep[] steps) => new("book", BookName.With(), BookName.With(), steps);

    /// <inheritdoc />
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref runs);
        Given = earlier;
        return work(earlier, cancellationToken);
    }
}
