using System.Text;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Kql;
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
/// <param name="uses">The columns of earlier steps' tables it is given, each as a list before the query; none when not given.</param>
/// <param name="inputs">What its runbook asks for when it is run, each given before the query as a string by name, but a note, which is never given to a hunt; nothing when not given.</param>
public sealed class HuntStep(string id, Phrase name, Phrase purpose, string query, IHuntRunner runner, IReadOnlyList<string> dependsOn, HuntWindow window = HuntWindow.LastMonth, HuntExpect expect = HuntExpect.Anything, string? workspace = null, IReadOnlyList<HuntInput>? uses = null, RunInputs? inputs = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of earlier steps' tables it is given.</summary>
    public IReadOnlyList<HuntInput> Uses { get; } = uses ?? [];

    /// <summary>What its runbook asks for when it is run, and what this run was given.</summary>
    public RunInputs Inputs { get; } = inputs ?? RunInputs.None;

    /// <summary>The query as it runs on its own: what its runbook asks for given as empty text, and each list declared empty; the query itself when it is given nothing.</summary>
    public string Standalone => string.Concat(Given().Select(input => HuntInput.LetText(input.Name, string.Empty))) + string.Concat(Uses.Select(use => HuntInput.Let(use.Name, []))) + Query;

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
        .. (uses ?? []).Select(use => new StepFact(CloudTexts.HuntingUses.With(), CloudTexts.HuntingUsesWhat.Format(new TextValue("name", use.Name), new TextValue("column", use.Column), new TextValue("step", use.StepName)))),
        new StepFact(CloudTexts.HuntingQuery.With(), query, IsCode: true),
        .. workspace is null ? Array.Empty<StepFact>() : [new StepFact(CloudTexts.LogsWorkspace.With(), workspace)],
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
        .. HuntExpects.Words(expect) is { } words ? [new StepFact(CloudTexts.HuntingExpect.With(), words.ToString())] : Array.Empty<StepFact>(),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        List<StepFact> facts = [];
        StringBuilder lets = new();
        List<RunInput> given = Given();
        foreach (RunInput input in given)
        {
            string value = Inputs.Values.GetValueOrDefault(input.Name) ?? string.Empty;
            lets.Append(HuntInput.LetText(input.Name, value));
            TextValue name = new("name", input.Name);
            facts.Add(new StepFact(
                CloudTexts.HuntingUsed.With(),
                value.Length > 0 ? CloudTexts.HuntingGivenValue.Format(name, new TextValue("value", value)) : CloudTexts.HuntingGivenNothing.Format(name)));
        }

        foreach (HuntInput use in Uses)
        {
            lets.Append(Given(use, earlier.GetValueOrDefault(use.StepId), facts));
        }

        // What was sent, what it was given and all, so it can be read and opened on the Hunting
        // page as it ran.
        string sent = lets.Append(Query).ToString();
        if (given.Count + Uses.Count > 0)
        {
            facts.Add(new StepFact(CloudTexts.HuntingSent.With(), sent, IsCode: true));
        }

        HuntResult result = await runner.RunAsync(sent, Window, cancellationToken).ConfigureAwait(false);
        int rows = result.Rows.Count;
        bool met = HuntExpects.Met(Expect, rows);

        // Partial results may leave out the rows it looks for: the summary says so, and the read is incomplete.
        return new StepOutcome(result.Summary(met ? Summary(rows) : Unexpected(rows)), facts, new StepTable(result.Columns, result.Rows), NeedsAttention: !met, Incomplete: result.IsPartial);
    }

    // What its runbook asks for that a hunt is given: all of it but a note, the person's own words,
    // which never goes into a query, nor into what the step says it sent.
    private List<RunInput> Given() => [.. Inputs.Asked.Where(input => input.Kind != RunInputKind.Note)];

    // The list for one column: its values once each, empty ones left out, the first thousand, each
    // escaped. A column whose cells hold lists, such as an incident's devices, gives each item as a
    // value of its own. A step that did not run (not needed, or turned off) gives an empty list, as
    // does one that ran and listed nothing; a table without the column is the runbook's mistake,
    // said with the columns it does have.
    private static string Given(HuntInput use, StepOutcome? outcome, List<StepFact> facts)
    {
        if (outcome is null)
        {
            facts.Add(new StepFact(CloudTexts.HuntingUsed.With(), CloudTexts.HuntingUsedNothing.Format(new TextValue("name", use.Name), new TextValue("step", use.StepName))));
            return HuntInput.Let(use.Name, []);
        }

        StepTable table = outcome.Table ?? new StepTable([use.Column], []);
        int column = Column(table.Columns, use.Column);
        if (column < 0)
        {
            throw new ConfigException(
                CloudTexts.HuntingUsedNoColumn.With(new TextValue("step", use.StepName), new TextValue("column", use.Column), new TextValue("columns", string.Join(", ", table.Columns))),
                CloudTexts.HuntingUsedNoColumnHint.With());
        }

        List<string> distinct = [.. table.Values(column).Distinct(StringComparer.Ordinal)];
        List<string> literals = [.. distinct.Select(KqlFilter.Quoted).OfType<string>()];
        int unsafeCount = distinct.Count - literals.Count;
        int kept = Math.Min(literals.Count, HuntInput.Most);
        TextValue name = new("name", use.Name);
        TextValue count = new("count", kept);
        TextValue from = new("step", use.StepName);
        string said = literals.Count > HuntInput.Most
            ? CloudTexts.HuntingUsedFirst.Format(name, count, new TextValue("all", literals.Count), from)
            : (kept == 1 ? CloudTexts.HuntingUsedOne : CloudTexts.HuntingUsedMany).Format(name, count, from);
        if (unsafeCount > 0)
        {
            said += " " + CloudTexts.HuntingUsedUnsafe.Format(new TextValue("count", unsafeCount));
        }

        facts.Add(new StepFact(CloudTexts.HuntingUsed.With(), said));
        return HuntInput.Let(use.Name, literals.Take(HuntInput.Most));
    }

    // The column by its name, as written; failing that, whatever its case.
    private static int Column(IReadOnlyList<string> columns, string wanted)
    {
        for (int place = 0; place < columns.Count; place++)
        {
            if (string.Equals(columns[place], wanted, StringComparison.Ordinal))
            {
                return place;
            }
        }

        for (int place = 0; place < columns.Count; place++)
        {
            if (string.Equals(columns[place], wanted, StringComparison.OrdinalIgnoreCase))
            {
                return place;
            }
        }

        return -1;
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
