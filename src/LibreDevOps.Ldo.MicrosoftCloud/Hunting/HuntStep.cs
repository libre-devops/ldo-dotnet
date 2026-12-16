using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>A runbook step that runs one hunting query and gives its table.</summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the query is looking for.</param>
/// <param name="query">The KQL to run.</param>
/// <param name="runner">What runs the query.</param>
/// <param name="dependsOn">The ids of the steps that must succeed first.</param>
public sealed class HuntStep(string id, Phrase name, Phrase purpose, string query, IHuntRunner runner, IReadOnlyList<string> dependsOn)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The KQL the step runs.</summary>
    public string Query { get; } = query;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } = [new StepFact(CloudTexts.HuntingQuery.With(), query, IsCode: true)];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        HuntResult result = await runner.RunAsync(Query, HuntWindow.LastMonth, cancellationToken).ConfigureAwait(false);
        return new StepOutcome(Summary(result.Rows.Count), [], new StepTable(result.Columns, result.Rows));
    }

    private static Phrase Summary(int rows) => rows switch
    {
        0 => CloudTexts.HuntingRowsNone.With(),
        1 => CloudTexts.HuntingRowsOne.With(),
        _ => CloudTexts.HuntingRowsMany.With(new TextValue("count", rows)),
    };
}
