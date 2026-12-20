using System.Globalization;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>
/// A runbook step that looks for indicators everywhere Defender XDR's advanced hunting holds them,
/// as the Pivot page and <c>ldo xdr pivot</c> do, changing nothing: IP addresses, file hashes or
/// users, from what the runbook is given at Run and from the columns of earlier steps' tables. Each
/// value is checked as its kind before it goes near the query, as the Pivot page checks it: one
/// given at Run that is not of the kind stops the step, saying why, and one from an earlier step is
/// left out and counted. Any sighting needs a look, since the indicator has been in the tenant.
/// Nothing to look for (an optional input left empty, and earlier steps that gave nothing) is not
/// needed; none of the tables in the tenant to search is incomplete, and never counts as found none.
/// </summary>
/// <param name="id">The step's id.</param>
/// <param name="name">Its name.</param>
/// <param name="purpose">What it is for.</param>
/// <param name="dependsOn">The steps it waits for.</param>
/// <param name="reader">Runs the pivot through advanced hunting.</param>
/// <param name="kind">What it looks for.</param>
/// <param name="input">The name of what the runbook asks for at Run that holds an indicator, or null for none.</param>
/// <param name="uses">The columns of earlier steps' tables whose values it looks for; none when not given.</param>
/// <param name="window">How far back it looks.</param>
/// <param name="inputs">What its runbook asks for when it is run, and what this run was given; nothing when not given.</param>
public sealed class PivotStep(
    string id,
    Phrase name,
    Phrase purpose,
    IReadOnlyList<string> dependsOn,
    PivotReader reader,
    PivotKind kind,
    string? input = null,
    IReadOnlyList<HuntInput>? uses = null,
    HuntWindow window = HuntWindow.LastWeek,
    RunInputs? inputs = null)
    : RunbookStep(id, StepKind.Query, name, purpose, dependsOn)
{
    /// <summary>The columns of its table, in order: what a step after it may be given.</summary>
    public static IReadOnlyList<string> Columns { get; } = ["Indicator", "Table", "Column", "Events", "First seen", "Last seen"];

    /// <summary>What it looks for.</summary>
    public PivotKind IndicatorKind { get; } = kind;

    /// <summary>The name of what the runbook asks for at Run that holds an indicator, or null for none.</summary>
    public string? Input { get; } = input;

    /// <summary>The columns of earlier steps' tables whose values it looks for.</summary>
    public IReadOnlyList<HuntInput> Uses { get; } = uses ?? [];

    /// <summary>How far back it looks.</summary>
    public HuntWindow Window { get; } = window;

    /// <summary>What its runbook asks for when it is run, and what this run was given.</summary>
    public RunInputs Inputs { get; } = inputs ?? RunInputs.None;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan { get; } =
    [
        new StepFact(CloudTexts.PivotStepType.With(), Kinds(kind)),
        .. input is null ? Array.Empty<StepFact>() : [new StepFact(CloudTexts.PivotStepIndicators.With(), CloudTexts.PivotStepFromInput.Format(new TextValue("name", input)))],
        .. (uses ?? []).Select(use => new StepFact(CloudTexts.HuntingUses.With(), CloudTexts.HuntingUsesWhat.Format(new TextValue("name", use.Name), new TextValue("column", use.Column), new TextValue("step", use.StepName)))),
        new StepFact(CloudTexts.HuntingWindow.With(), HuntWindows.Span(window).ToString()),
    ];

    /// <summary>What a kind of indicator is, in words: IP addresses, file hashes or users.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The words.</returns>
    public static string Kinds(PivotKind kind) => (kind switch
    {
        PivotKind.Hash => CloudTexts.PivotStepHash,
        PivotKind.User => CloudTexts.PivotStepUser,
        PivotKind.Ip or _ => CloudTexts.PivotStepIp,
    }).Format();

    /// <inheritdoc />
    /// <exception cref="InputException">What the runbook was given at Run is not of the kind.</exception>
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        List<StepFact> facts = [];
        List<string> values = [];
        if (Input is { } named && UsedValues.Given(named, Inputs, facts) is { Length: > 0 } given)
        {
            // What a person typed at Run is checked as the Pivot page checks it: a value not of the kind stops the step, saying why.
            _ = PivotIndicators.Read(IndicatorKind, [given]);
            values.Add(given);
        }

        int skipped = 0;
        foreach (HuntInput use in Uses)
        {
            foreach (string value in UsedValues.Of(use, earlier.GetValueOrDefault(use.StepId), facts))
            {
                if (IsOfKind(value))
                {
                    values.Add(value);
                }
                else
                {
                    skipped++;
                }
            }
        }

        if (skipped > 0)
        {
            facts.Add(new StepFact(CloudTexts.PivotStepSkippedLabel.With(), CloudTexts.PivotStepSkipped.FormatCount(skipped)));
        }

        // Each indicator once, as the Pivot page has them; one query looks for so many at most.
        List<string> indicators = [.. values.DistinctBy(PivotIndicators.AsciiLower, StringComparer.Ordinal)];
        if (indicators.Count == 0)
        {
            return new StepOutcome(CloudTexts.PivotStepNothing.With(), facts) { NotNeeded = true };
        }

        if (indicators.Count > PivotIndicators.Most)
        {
            facts.Add(new StepFact(CloudTexts.PivotStepIndicators.With(), CloudTexts.PivotStepFirst.Format(new TextValue("most", PivotIndicators.Most), new TextValue("count", indicators.Count))));
            indicators = [.. indicators.Take(PivotIndicators.Most)];
        }

        PivotFound found = await reader.FindAsync(IndicatorKind, indicators, HuntWindows.Length(Window), cancellationToken).ConfigureAwait(false);
        Said(facts, CloudTexts.PivotStepNotSeen, found.NotSeen);
        Said(facts, CloudTexts.PivotStepMissingTables, found.MissingTables);
        Said(facts, CloudTexts.PivotStepMissingColumns, found.MissingColumns);

        // How many tables it searched, as the Pivot page says it, rather than its query: a union of
        // every table with a column of the kind, hundreds of lines long, that would push the sightings
        // out of sight. The tables it couldn't search are named above.
        if (found.Searched.Count > 0)
        {
            facts.Add(new StepFact(CloudTexts.PivotStepSearched.With(), found.Searched.Count.ToString(CultureInfo.InvariantCulture)));
        }
        StepTable table = new(Columns, [.. found.Sightings.Select(Row)]);
        if (found.Searched.Count == 0)
        {
            return new StepOutcome(CloudTexts.PivotStepNoTables.With(), facts, table, Incomplete: true);
        }

        int seen = found.Sightings.Select(sighting => sighting.Indicator).Distinct(StringComparer.Ordinal).Count();
        Phrase summary = found.Sightings.Count == 0
            ? CloudTexts.PivotStepNone.With(new TextValue("count", found.Plan.Indicators.Count))
            : CloudTexts.PivotStepSeen.With(new TextValue("sightings", found.Sightings.Count), new TextValue("seen", seen), new TextValue("count", found.Plan.Indicators.Count));
        return new StepOutcome(summary, facts, table, NeedsAttention: found.Sightings.Count > 0);
    }

    // Whether a value from an earlier step is one of the kind looked for, as the Pivot page checks it.
    private bool IsOfKind(string value)
    {
        try
        {
            _ = PivotIndicators.Read(IndicatorKind, [value]);
            return true;
        }
        catch (InputException)
        {
            return false;
        }
    }

    private static void Said(List<StepFact> facts, TextEntry label, IReadOnlyList<string> names)
    {
        if (names.Count > 0)
        {
            facts.Add(new StepFact(label.With(), string.Join(", ", names)));
        }
    }

    private static IReadOnlyList<string> Row(PivotSighting sighting) =>
    [
        sighting.Indicator,
        sighting.Table,
        sighting.Column,
        sighting.Events.ToString(CultureInfo.InvariantCulture),
        Time(sighting.FirstSeen),
        Time(sighting.LastSeen),
    ];

    private static string Time(DateTimeOffset? when) =>
        when?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;
}
