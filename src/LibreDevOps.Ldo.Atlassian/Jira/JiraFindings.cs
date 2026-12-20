using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a runbook's checks found, as a document for Jira: a heading with the runbook's name and the
/// day; a paragraph for each check, its name in bold, saying what it found (and that it read only in
/// part, when it did) or what became of it when it didn't run (failed and why, cancelled, skipped,
/// disabled or not needed); for a manual check, the person's answer (done, found something or
/// skipped), with their note under it as plain text, a paragraph a line; under a check with rows, the
/// first of them as a table, a header row of its columns over a row each; and the totals, in which a
/// manual check that found something is one finding. A record's comment and a raised issue's
/// description say the same. The document is kept to a length Jira takes, counted over its text, and
/// the same checks and results always give the same document, so a comment that says it already is found.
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

    // The heading's level: under the issue's own headings, as a section of a comment or a description.
    private const int HeadingLevel = 3;

    /// <summary>The document for what the checks gave, how many rows they found between them, and how many of them ran.</summary>
    /// <param name="heading">The heading's title, before the day: the runbook's name, say.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="earlier">What each check gave, by its id; a check that did not run is left out, and its line says only that.</param>
    /// <param name="longest">The most characters the document's text may have: <see cref="Longest" />, less what goes above it.</param>
    /// <returns>The document, the count of rows, and the count of checks that ran.</returns>
    public static (AdfDocument Document, int Findings, int Ran) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepOutcome> earlier, int longest = Longest) =>
        Of(heading, day, checks, Succeeded(earlier), longest);

    /// <summary>The document for what became of the checks, how many rows they found between them, and how many of them ran.</summary>
    /// <param name="heading">The heading's title, before the day: the runbook's name, say.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="ended">What became of each check, by its id; a check left out did not run, and its line says only that.</param>
    /// <param name="longest">The most characters the document's text may have: <see cref="Longest" />, less what goes above it.</param>
    /// <returns>The document, the count of rows, and the count of checks that ran: those that succeeded.</returns>
    public static (AdfDocument Document, int Findings, int Ran) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepReport> ended, int longest = Longest)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(ended);
        StepReport?[] reports = [.. checks.Select(check => ended.GetValueOrDefault(check.Id))];
        StepOutcome?[] outcomes = [.. reports.Select(report => report is { State: StepState.Succeeded } ? report.Outcome : null)];
        int ran = outcomes.Count(outcome => outcome is not null);
        int findings = checks.Select((check, index) => Found(check, outcomes[index])).Sum();
        string first = AtlassianTexts.RecordHeading.Format(new TextValue("title", Shorten.To(JiraNewIssues.OneLine(heading), LongestLine)), new TextValue("date", day));
        string last = ran == checks.Count
            ? AtlassianTexts.RecordTotal.Format(new TextValue("checks", checks.Count), new TextValue("findings", findings))
            : AtlassianTexts.RecordTotalSome.Format(new TextValue("ran", ran), new TextValue("checks", checks.Count), new TextValue("findings", findings));

        // The text counted is the text the document reads back as: a line for each paragraph, the
        // heading and each table cell, each line after the first taking a line break too. What always
        // stays is set aside first: the heading, the totals, a line counting the rows not listed for
        // each check that has rows (sized as if none were), each manual check's note, cut to an even
        // share of half the room when the notes together would take more, and each check's own line,
        // cut to an even share when there are too many checks for their lines to fit whole. Each
        // check's rows are then listed in order while they fit in what is left.
        int room = longest - first.Length - (last.Length + 1) - outcomes.Sum(outcome => outcome?.Table is { Rows.Count: > 0 } table ? More(table.Rows.Count).Length + 1 : 0);
        string[] written = [.. checks.Select((check, index) => check.Kind == StepKind.Manual ? string.Join('\n', AdfText.Lines(ManualAnswer.Plain(ManualStep.NoteOf(outcomes[index])))) : string.Empty)];
        int noted = written.Count(note => note.Length > 0);
        string[] notes = [.. written.Select(note => Shorten.To(note, Math.Max(ShortestLine, room / 2 / Math.Max(noted, 1))))];
        room -= notes.Sum(note => note.Length > 0 ? note.Length + 1 : 0);
        int most = Math.Clamp((room / Math.Max(checks.Count, 1)) - 1, ShortestLine, LongestLine);
        string[] said = [.. checks.Select((check, index) => Shorten.To(JiraNewIssues.OneLine(Said(check, reports[index])), most))];
        int left = room - said.Sum(line => line.Length + 1);
        List<AdfBlock> blocks = [new AdfHeading(first, HeadingLevel)];
        for (int index = 0; index < checks.Count; index++)
        {
            blocks.Add(new AdfParagraph(said[index], Bold(said[index], JiraNewIssues.OneLine(checks[index].Name.ToString()))));

            // The person's own words, sent as the characters they are: never a link, a mention or markup.
            blocks.AddRange(AdfText.Lines(notes[index]).Select(line => new AdfParagraph(line)));
            if (outcomes[index]?.Table is not { } table)
            {
                continue;
            }

            (AdfTable? listed, int spent) = Listed(table, left);
            left -= spent;
            int shown = 0;
            if (listed is not null)
            {
                blocks.Add(listed);
                shown = listed.Rows.Count;
            }

            if (table.Rows.Count > shown)
            {
                blocks.Add(new AdfParagraph(More(table.Rows.Count - shown)));
            }
        }

        blocks.Add(new AdfParagraph(last));
        return (new AdfDocument(blocks), findings, ran);
    }

    /// <summary>What the checks that succeeded gave, as what became of each: a check left out did not run.</summary>
    /// <param name="earlier">What each check that succeeded gave, by its id.</param>
    /// <returns>A report of each that succeeded, by its id.</returns>
    public static IReadOnlyDictionary<string, StepReport> Succeeded(IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        return earlier.ToDictionary(pair => pair.Key, pair => new StepReport(pair.Key, StepState.Succeeded, pair.Value, null, TimeSpan.Zero), StringComparer.Ordinal);
    }

    // What a check found, for the totals: its rows, or one for a manual check that found something.
    private static int Found(RunbookStep check, StepOutcome? outcome) =>
        outcome?.Table?.Rows.Count ?? (check.Kind == StepKind.Manual && outcome?.NeedsAttention == true ? 1 : 0);

    // A check's line: its name and summary when it ran (saying so when it read only in part), or what
    // became of it; for a manual check, the person's answer, its note going under the line. A failure
    // is told in the app's own words for it, on one line: never an exception's text. A check left out
    // can't be told apart, so its line says only that it didn't run.
    private static string Said(RunbookStep check, StepReport? report)
    {
        TextValue name = new("name", check.Name.ToString());
        return report switch
        {
            { State: StepState.Succeeded, Outcome.Planned: true } when check.Kind == StepKind.Manual => AtlassianTexts.RecordManualPreview.Format(name),
            { State: StepState.Succeeded, Outcome.NeedsAttention: true } when check.Kind == StepKind.Manual => AtlassianTexts.RecordManualFound.Format(name),
            { State: StepState.Succeeded } when check.Kind == StepKind.Manual => AtlassianTexts.RecordManualDone.Format(name),
            { State: StepState.NotNeeded, Outcome: not null } => AtlassianTexts.RecordManualSkipped.Format(name),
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

    // How much of a check's line is bold: its name, which each of its lines starts with, or as much
    // of the name as was kept when the line was cut inside it.
    private static int Bold(string line, string name) =>
        line.StartsWith(name, StringComparison.Ordinal) ? name.Length
        : line.EndsWith(Shorten.Mark, StringComparison.Ordinal) && name.StartsWith(line[..^Shorten.Mark.Length], StringComparison.Ordinal) ? line.Length - Shorten.Mark.Length
        : 0;

    // The first rows of a check's table that fit in the room left, under a header row of its columns,
    // which takes its room with the first row: no table when not even that fits, or it has no columns.
    // Each cell takes its value and one more, as a line of the text does; an empty one reads back as
    // no line at all, so the text is never longer than what is counted.
    private static (AdfTable? Table, int Spent) Listed(StepTable table, int left)
    {
        string[] columns = [.. table.Columns.Select(JiraRows.Cell)];
        int spent = columns.Sum(column => column.Length + 1);
        List<IReadOnlyList<string>> rows = [];
        foreach (IReadOnlyList<string> row in table.Rows.Take(JiraRows.Listed))
        {
            // A row with fewer values than columns has empty cells; one with more, its first.
            string[] cells = [.. columns.Select((_, at) => at < row.Count ? JiraRows.Cell(row[at]) : string.Empty)];
            int cost = cells.Sum(cell => cell.Length + 1);
            if (columns.Length == 0 || spent + cost > left)
            {
                break;
            }

            rows.Add(cells);
            spent += cost;
        }

        return rows.Count == 0 ? (null, 0) : (new AdfTable(columns, rows), spent);
    }

    private static string More(int count) => AtlassianTexts.RecordMore.Format(new TextValue("count", count));
}
