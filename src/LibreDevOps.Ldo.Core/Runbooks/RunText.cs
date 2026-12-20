using System.Text.RegularExpressions;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>
/// Text a step writes that names values of its run in braces, such as a Jira summary
/// "Investigate {device}": one of the runbook's inputs by its name, <c>{date}</c> for the day of the
/// run, or <c>{runbook}</c> for the runbook's name. An input's name wins over the two built in. Only
/// braces straight around a name, as an input may be named, are a placeholder: any other brace is
/// text, and stays as it is.
/// </summary>
public static partial class RunText
{
    /// <summary>The name that stands for the day of the run, as yyyy-MM-dd.</summary>
    public const string DateName = "date";

    /// <summary>The name that stands for the runbook's name.</summary>
    public const string RunbookName = "runbook";

    /// <summary>The names every runbook's text may use, besides its inputs.</summary>
    public static IReadOnlyList<string> BuiltIn { get; } = [DateName, RunbookName];

    /// <summary>A name as text names it, in its braces: <c>{device}</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The placeholder.</returns>
    public static string Placeholder(string name) => "{" + name + "}";

    /// <summary>The names a text's placeholders give, each once, in the order they first come.</summary>
    /// <param name="template">The text as written.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyList<string> Names(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        return [.. Named().Matches(template).Select(match => match.Groups["name"].Value).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>The names a runbook's text may use: its inputs in order, then <c>date</c> and <c>runbook</c> where no input has their name.</summary>
    /// <param name="inputs">The names of what the runbook asks for at Run.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyList<string> Known(IEnumerable<string> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return [.. inputs.Concat(BuiltIn).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The names a text's placeholders give that are none of the runbook's: neither an input nor one
    /// of the two built in. Such a name is far more often a typo than text, so it is refused.
    /// </summary>
    /// <param name="template">The text as written.</param>
    /// <param name="inputs">The names of what the runbook asks for at Run.</param>
    /// <returns>The names it doesn't know, in the order they first come; none when it knows them all.</returns>
    public static IReadOnlyList<string> Unknown(string template, IEnumerable<string> inputs)
    {
        HashSet<string> known = [.. Known(inputs)];
        return [.. Names(template).Where(name => !known.Contains(name))];
    }

    /// <summary>The text with each placeholder that has a value in its place; one that has none stays as written.</summary>
    /// <param name="template">The text as written.</param>
    /// <param name="values">The values, by name (<see cref="Values(string, string, RunInputs)" />).</param>
    /// <returns>The text filled.</returns>
    public static string Fill(string template, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);
        return Named().Replace(template, match => values.TryGetValue(match.Groups["name"].Value, out string? value) ? value : match.Value);
    }

    /// <summary>The values a run gives its text: the day, the runbook's name, then each input, which wins over either. An optional input left empty is empty text.</summary>
    /// <param name="runbook">The runbook's name.</param>
    /// <param name="day">The day of the run, as yyyy-MM-dd.</param>
    /// <param name="inputs">What the runbook asks for at Run, and what this run was given.</param>
    /// <returns>The values, by name.</returns>
    public static IReadOnlyDictionary<string, string> Values(string runbook, string day, RunInputs inputs) => Values(runbook, day, inputs, notes: true);

    /// <summary>
    /// The values a run gives its text, as <see cref="Values(string, string, RunInputs)" /> gives them,
    /// a note among them or not: text of one line, such as an issue's summary, never takes a note, and
    /// its placeholder there stays as written.
    /// </summary>
    /// <param name="runbook">The runbook's name.</param>
    /// <param name="day">The day of the run, as yyyy-MM-dd.</param>
    /// <param name="inputs">What the runbook asks for at Run, and what this run was given.</param>
    /// <param name="notes">Whether a note is among them.</param>
    /// <returns>The values, by name.</returns>
    public static IReadOnlyDictionary<string, string> Values(string runbook, string day, RunInputs inputs, bool notes)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(inputs);
        Dictionary<string, string> values = new(StringComparer.Ordinal) { [DateName] = day, [RunbookName] = runbook };
        foreach (RunInput input in inputs.Asked.Where(input => notes || input.Kind != RunInputKind.Note))
        {
            values[input.Name] = inputs.Values.GetValueOrDefault(input.Name) ?? string.Empty;
        }

        return values;
    }

    // A brace, a name as an input may be named (a letter or underscore, then letters, digits and
    // underscores), and a brace: nothing else is a placeholder.
    [GeneratedRegex("\\{(?<name>[A-Za-z_][A-Za-z0-9_]{0,62})\\}", RegexOptions.CultureInvariant)]
    private static partial Regex Named();
}
