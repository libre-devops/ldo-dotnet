using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a runbook's checks found, as Jira text: a heading with the day, a line for each check (one
/// that did not run says so), the first rows of its table, and the totals. A record's comment and a
/// raised issue's description say the same. The text is kept to a length Jira takes, and the same
/// checks and results always give the same text, so a comment that says it already is found.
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
    /// <param name="earlier">What each check gave, by its id; a check that did not run is left out.</param>
    /// <param name="longest">The most characters the text may have: <see cref="Longest" />, less what goes above it.</param>
    /// <returns>The text, the count of rows, and the count of checks that ran.</returns>
    public static (string Text, int Findings, int Ran) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepOutcome> earlier, int longest = Longest)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(earlier);
        StepOutcome?[] outcomes = [.. checks.Select(check => earlier.GetValueOrDefault(check.Id))];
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
        string[] said = [.. checks.Select((check, index) => Shorten.To(Said(check, outcomes[index]), most))];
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
            foreach (IReadOnlyList<string> row in table.Rows.Take(JiraRows.Listed))
            {
                string line = JiraRows.Line(table.Columns, row);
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

    // A check's line: its name and summary when it ran, its name and that it did not run when it
    // has no results. The step can't tell whether it was turned off or not needed, so it doesn't say.
    private static string Said(RunbookStep check, StepOutcome? outcome)
    {
        TextValue name = new("name", check.Name.ToString());
        return outcome is null
            ? AtlassianTexts.RecordNotRun.Format(name)
            : AtlassianTexts.RecordCheck.Format(name, new TextValue("summary", outcome.Summary.ToString()));
    }

    private static string More(int count) => AtlassianTexts.RecordMore.Format(new TextValue("count", count));
}
