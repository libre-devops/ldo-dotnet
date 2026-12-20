using System.Globalization;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a person writes for a runbook's Jira step to put on the ticket: a summary, a description or
/// a comment. The settings file and the builder check it by these rules; the step fills its
/// placeholders and puts the text above the check results.
/// </summary>
public static class JiraWriting
{
    /// <summary>The most characters a description or a comment as written has: it leaves the check results most of the room Jira gives.</summary>
    public const int LongestText = 10_000;

    /// <summary>Whether a summary as written is one a step takes: one line of at most 255 characters, not blank, with no control characters.</summary>
    /// <param name="summary">The summary.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsSummary(string? summary) =>
        summary is not null && !string.IsNullOrWhiteSpace(summary) && summary.Length <= JiraNewIssues.LongestSummary && !summary.Any(char.IsControl);

    /// <summary>Whether a description or a comment as written is one a step takes: at most <see cref="LongestText" /> characters, with no control characters but tabs and line breaks.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsText(string? text) =>
        text is not null && text.Length <= LongestText && !text.Any(letter => char.IsControl(letter) && letter is not ('\t' or '\r' or '\n'));

    /// <summary>
    /// The document a step sends: the person's own text, placeholders filled, a paragraph a line, then
    /// the check results when it includes them (<see cref="JiraFindings" />), the whole within
    /// <see cref="JiraFindings.Longest" /> counted over its text: the results have the room the
    /// person's text leaves. The rows the checks found are counted either way.
    /// </summary>
    /// <param name="own">The person's text, filled; empty for none.</param>
    /// <param name="results">Whether the check results go under it.</param>
    /// <param name="heading">The results' heading, before the day: the runbook's name.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="ended">What became of each check, by its id.</param>
    /// <returns>The document, the count of rows, and the count of checks that ran.</returns>
    internal static (AdfDocument Document, int Findings, int Ran) Compose(string own, bool results, string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepReport> ended)
    {
        ArgumentNullException.ThrowIfNull(own);

        // A placeholder filled with a long value can take the text past what was written.
        AdfDocument mine = AdfDocument.Paragraphs(Shorten.To(string.Join('\n', AdfText.Lines(own)), LongestText));
        int room = JiraFindings.Longest - (mine.Text.Length > 0 ? mine.Text.Length + 1 : 0);
        (AdfDocument said, int findings, int ran) = JiraFindings.Of(heading, day, checks, ended, room);
        return (results ? new AdfDocument([.. mine.Blocks, .. said.Blocks]) : mine, findings, ran);
    }

    /// <summary>
    /// The day a step's text is dated, as yyyy-MM-dd: the record's heading, a raised issue's summary,
    /// which makes it once a day, and <c>{date}</c>. It is today where the person is, in the clock's
    /// time zone: for the app's clock the one chosen in Settings, else this computer's, as the run
    /// history's today is. Not the UTC day, unless that is the zone chosen: east of UTC that would
    /// date a morning's run the day before.
    /// </summary>
    /// <param name="clock">The clock, and its time zone.</param>
    /// <returns>The day.</returns>
    internal static string Today(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return clock.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
