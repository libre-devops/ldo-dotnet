using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>
/// The values a step that is not a hunt takes from its run, as a hunt takes them
/// (<see cref="HuntStep" />): what the runbook was given at Run, by a placeholder such as
/// <c>{ip}</c>, and the columns of earlier steps' tables it uses, each column's values once each,
/// empty ones left out, a list column's items each a value of its own. What each gave is said
/// among the step's facts. The values are as the run and the tenant gave them: the step checks
/// each as its kind before it goes near a query.
/// </summary>
internal static class UsedValues
{
    /// <summary>The input a text names when it is a placeholder alone, such as <c>{ip}</c>; null for any other text.</summary>
    /// <param name="text">The text as written.</param>
    /// <returns>The input's name, or null.</returns>
    public static string? InputOf(string text) =>
        RunText.Names(text) is [string name] && text == RunText.Placeholder(name) ? name : null;

    /// <summary>The value this run was given for an input, said among the facts; empty for one optional and left empty, or not asked for.</summary>
    /// <param name="name">The input's name.</param>
    /// <param name="inputs">What the runbook asks for at Run, and what this run was given.</param>
    /// <param name="facts">The step's facts, which the value is said in.</param>
    /// <returns>The value.</returns>
    public static string Given(string name, RunInputs inputs, List<StepFact> facts)
    {
        string value = inputs.Values.GetValueOrDefault(name) ?? string.Empty;
        TextValue named = new("name", name);
        facts.Add(new StepFact(
            CloudTexts.HuntingUsed.With(),
            value.Length > 0 ? CloudTexts.HuntingGivenValue.Format(named, new TextValue("value", value)) : CloudTexts.HuntingGivenNothing.Format(named)));
        return value;
    }

    /// <summary>
    /// The values of the column of an earlier step's table, each once, empty ones left out, in the
    /// table's order, said among the facts. A step that did not run (not needed, or turned off)
    /// gives none; a table without the column is the runbook's mistake, said with the columns it has.
    /// </summary>
    /// <param name="use">The column and the step.</param>
    /// <param name="outcome">What that step gave, or null when it did not run.</param>
    /// <param name="facts">The step's facts, which what was given is said in.</param>
    /// <returns>The values.</returns>
    /// <exception cref="ConfigException">The step's table has no such column.</exception>
    public static IReadOnlyList<string> Of(HuntInput use, StepOutcome? outcome, List<StepFact> facts)
    {
        TextValue name = new("name", use.Name);
        TextValue from = new("step", use.StepName);
        if (outcome is null)
        {
            facts.Add(new StepFact(CloudTexts.HuntingUsed.With(), CloudTexts.HuntingUsedNothing.Format(name, from)));
            return [];
        }

        StepTable table = outcome.Table ?? new StepTable([use.Column], []);
        int column = Column(table.Columns, use.Column);
        if (column < 0)
        {
            throw new ConfigException(
                CloudTexts.HuntingUsedNoColumn.With(from, new TextValue("column", use.Column), new TextValue("columns", string.Join(", ", table.Columns))),
                CloudTexts.HuntingUsedNoColumnHint.With());
        }

        List<string> values = [.. table.Values(column).Select(value => value.Trim()).Where(value => value.Length > 0).Distinct(StringComparer.Ordinal)];
        facts.Add(new StepFact(CloudTexts.HuntingUsed.With(), (values.Count == 1 ? CloudTexts.HuntingUsedOne : CloudTexts.HuntingUsedMany).Format(name, new TextValue("count", values.Count), from)));
        return values;
    }

    // The column by its name, as written; failing that, whatever its case, as a hunt finds it.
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
}
