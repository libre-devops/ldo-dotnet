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
/// <param name="window">How far back the query looks; the last 30 days, Graph's default, when not given.</param>
/// <param name="expect">What it expects to find; anything when not given.</param>
/// <param name="workspace">The Log Analytics workspace it runs in, as named, to show in its plan; null for Defender XDR.</param>
public sealed class HuntStep(string id, Phrase name, Phrase purpose, string query, IHuntRunner runner, IReadOnlyList<string> dependsOn, HuntWindow window = HuntWindow.LastMonth, HuntExpect expect = HuntExpect.Anything, string? workspace = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The KQL the step runs.</summary>
    public string Query { get; } = query;

    /// <summary>How far back the query looks.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>What it expects to find.</summary>
    public HuntExpect Expect { get; } = expect;

    /// <summary>The Log Analytics workspace it runs in, by any of its names, or null for Defender XDR.</summary>
    public string? Workspace { get; } = workspace;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.HuntingQuery.With(), query, IsCode: true),
        .. workspace is null ? Array.Empty<StepFact>() : [new StepFact(CloudTexts.LogsWorkspace.With(), workspace)],
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
        .. HuntExpects.Words(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words.ToString())] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        HuntResult result = await runner.RunAsync(Query, Window, cancellationToken).ConfigureAwait(false);
        int rows = result.Rows.Count;
        bool met = HuntExpects.Met(Expect, rows);
        return new StepOutcome(met ? Summary(rows) : Unexpected(rows), [], new StepTable(result.Columns, result.Rows), NeedsAttention: !met);
    }

    private static Phrase Summary(int rows) => rows switch
    {
        0 => CloudTexts.HuntingRowsNone.With(),
        1 => CloudTexts.HuntingRowsOne.With(),
        _ => CloudTexts.HuntingRowsMany.With(new TextValue("count", rows)),
    };

    // What was found when it is not what was expected: rows where none should be, or none where
    // some should be.
    private static Phrase Unexpected(int rows) => rows switch
    {
        0 => CloudTexts.HuntingRowsMissing.With(),
        1 => CloudTexts.HuntingRowUnexpected.With(),
        _ => CloudTexts.HuntingRowsUnexpected.With(new TextValue("count", rows)),
    };
}
