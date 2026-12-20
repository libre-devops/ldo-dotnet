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
    /// The text a step sends: the person's own, placeholders filled, then the check results when it
    /// includes them, the whole within <see cref="JiraFindings.Longest" />: the results have the room
    /// the person's text leaves. The rows the checks found are counted either way.
    /// </summary>
    /// <param name="own">The person's text, filled; empty for none.</param>
    /// <param name="results">Whether the check results go under it.</param>
    /// <param name="heading">The results' first line, before the day: the runbook's name.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="earlier">What each check gave, by its id.</param>
    /// <returns>The text, the count of rows, and the count of checks that ran.</returns>
    internal static (string Text, int Findings, int Ran) Compose(string own, bool results, string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        ArgumentNullException.ThrowIfNull(own);

        // A placeholder filled with a long value can take the text past what was written.
        string mine = Shorten.To(string.Join('\n', AdfText.Lines(own)), LongestText);
        int room = JiraFindings.Longest - (mine.Length > 0 ? mine.Length + 1 : 0);
        (string said, int findings, int ran) = JiraFindings.Of(heading, day, checks, earlier, room);
        string text = !results ? mine
            : mine.Length > 0 ? $"{mine}\n{said}"
            : said;
        return (text, findings, ran);
    }
}
