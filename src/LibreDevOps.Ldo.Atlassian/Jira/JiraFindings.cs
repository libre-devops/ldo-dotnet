using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a runbook's checks found, as Jira text: a heading with the day, a line for each check (one
/// that did not run says what became of it: failed and why, cancelled, skipped, disabled or not
/// needed; one that read only in part says so), the first rows of its table, and the totals. A
/// record's comment and a raised issue's description say the same. The text is kept to a length
/// Jira takes, and the same checks and results always give the same text, so a comment that says
/// it already is found.
/// </summary>
public static class JiraFindings
{
    /// <summary>
    /// The most characters the text has. Jira Cloud refuses a comment or a description of more than
    /// 32,767 characters, and would then refuse the same record on every run: this leaves room below that.
    /// </summary>
    public const int Longest = 30_000;

    /// <summary>The most characters a check's line (its name and summary), or the heading's title, has: a longer one is cut, ending "...".</summary>
    public const int LongestLine = 500;

    // The fewest characters a check's line is cut to when a runbook has so many checks (more than 50
    // or so, each with a line of the longest) that their lines alone would pass the limit. A runbook
    // would need hundreds of checks for the text to pass it even so.
    private const int ShortestLine = 40;

    /// <summary>The text for what the checks gave, how many rows they found between them, and how many of them ran.</summary>
    /// <param name="heading">The first line, before the day: the runbook's name, say.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="earlier">What each check gave, by its id; a check that did not run is left out, and its line says only that.</param>
    /// <param name="longest">The most characters the text may have: <see cref="Longest" />, less what goes above it.</param>
    /// <returns>The text, the count of rows, and the count of checks that ran.</returns>
    public static (string Text, int Findings, int Ran) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepOutcome> earlier, int longest = Longest) =>
        Of(heading, day, checks, Succeeded(earlier), longest);

    /// <summary>The text for what became of the checks, how many rows they found between them, and how many of them ran.</summary>
    /// <param name="heading">The first line, before the day: the runbook's name, say.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="ended">What became of each check, by its id; a check left out did not run, and its line says only that.</param>
    /// <param name="longest">The most characters the text may have: <see cref="Longest" />, less what goes above it.</param>
    /// <returns>The text, the count of rows, and the count of checks that ran: those that succeeded.</returns>
    public static (string Text, int Findings, int Ran) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepReport> ended, int longest = Longest)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(ended);
        StepReport?[] reports = [.. checks.Select(check => ended.GetValueOrDefault(check.Id))];
        StepOutcome?[] outcomes = [.. reports.Select(report => report is { State: StepState.Succeeded } ? report.Outcome : null)];
        int ran = outcomes.Count(outcome => outcome is not null);
        int findings = outcomes.Sum(outcome => outcome?.Table?.Rows.Count ?? 0);
        string first = AtlassianTexts.RecordHeading.Format(new TextValue("title", Shorten.To(heading, LongestLine)), new TextValue("date", day));
        string last = ran == checks.Count
            ? AtlassianTexts.RecordTotal.Format(new TextValue("checks", checks.Count), new TextValue("findings", findings))
            : AtlassianTexts.RecordTotalSome.Format(new TextValue("ran", ran), new TextValue("checks", checks.Count), new TextValue("findings", findings));

        // What always stays is set aside first: the heading, the totals, a line counting the rows not
        // listed for each check that has rows (sized as if none were), and each check's own line, cut
        // to an even share when there are too many checks for their lines to fit whole. The rows are
        // then listed in order while they fit in what is left. Each line after the first takes a line
        // break too.
        int room = longest - first.Length - (last.Length + 1) - outcomes.Sum(outcome => outcome?.Table is { Rows.Count: > 0 } table ? More(table.Rows.Count).Length + 1 : 0);
        int most = Math.Clamp((room / Math.Max(checks.Count, 1)) - 1, ShortestLine, LongestLine);
        string[] said = [.. checks.Select((check, index) => Shorten.To(Said(check, reports[index]), most))];
        int left = room - said.Sum(line => line.Length + 1);
        List<string> lines = [first];
        for (int index = 0; index < checks.Count; index++)
        {
            lines.Add(said[index]);
            if (outcomes[index]?.Table is not { } table)
            {
                continue;
            }

            int listed = 0;
            foreach (string line in table.Rows.Take(JiraRows.Listed).Select(row => JiraRows.Line(table.Columns, row)))
            {
                if (line.Length + 1 > left)
                {
                    break;
                }

                lines.Add(line);
                left -= line.Length + 1;
                listed++;
            }

            if (table.Rows.Count > listed)
            {
                lines.Add(More(table.Rows.Count - listed));
            }
        }

        lines.Add(last);
        return (string.Join('\n', lines), findings, ran);
    }

    /// <summary>What the checks that succeeded gave, as what became of each: a check left out did not run.</summary>
    /// <param name="earlier">What each check that succeeded gave, by its id.</param>
    /// <returns>A report of each that succeeded, by its id.</returns>
    public static IReadOnlyDictionary<string, StepReport> Succeeded(IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        return earlier.ToDictionary(pair => pair.Key, pair => new StepReport(pair.Key, StepState.Succeeded, pair.Value, null, TimeSpan.Zero), StringComparer.Ordinal);
    }

    // A check's line: its name and summary when it ran (saying so when it read only in part), or what
    // became of it. A failure is told in the app's own words for it, on one line: never an
    // exception's text. A check left out can't be told apart, so its line says only that it didn't run.
    private static string Said(RunbookStep check, StepReport? report)
    {
        TextValue name = new("name", check.Name.ToString());
        return report switch
        {
            { State: StepState.Succeeded, Outcome: { Incomplete: true } partial } => AtlassianTexts.RecordPartial.Format(name, new TextValue("summary", partial.Summary.ToString())),
            { State: StepState.Succeeded, Outcome: { } outcome } => AtlassianTexts.RecordCheck.Format(name, new TextValue("summary", outcome.Summary.ToString())),
            { State: StepState.Failed, Error: { } error } => AtlassianTexts.RecordFailed.Format(name, new TextValue("problem", JiraNewIssues.OneLine(Problem.From(error).Text))),
            { State: StepState.Stopped } => AtlassianTexts.RecordCancelled.Format(name),
            { State: StepState.Skipped } => AtlassianTexts.RecordSkipped.Format(name),
            { State: StepState.TurnedOff } => AtlassianTexts.RecordTurnedOff.Format(name),
            { State: StepState.NotNeeded } => AtlassianTexts.RecordNotNeeded.Format(name),
            _ => AtlassianTexts.RecordNotRun.Format(name),
        };
    }

    private static string More(int count) => AtlassianTexts.RecordMore.Format(new TextValue("count", count));
}
