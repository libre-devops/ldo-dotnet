using System.Text;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// A run written up for whoever comes next: in Markdown, which a ticket, a chat or a wiki draws as a
/// page and which reads as plain text where it is not drawn. It holds the notes the run was given,
/// the steps, how each went and what it said, then each step's table, the first rows of it as the
/// step's panel shows them. A value in a step's table is a code span, and every other line is
/// escaped, so nothing from the tenant, nor anything in a note, becomes a link, a heading or
/// formatting in GitHub-style Markdown.
/// </summary>
public static class RunReport
{
    /// <summary>Writes up a run.</summary>
    /// <param name="title">The runbook's name.</param>
    /// <param name="when">When it ran, in a sentence.</param>
    /// <param name="summary">How the run went, in a sentence.</param>
    /// <param name="steps">The steps, in the order the diagram draws them.</param>
    /// <param name="preview">Whether it was a preview, which sent nothing: the report says so at the top, and ends with what each change would have sent, word for word.</param>
    /// <param name="notes">The notes the run was given (<see cref="Core.Runbooks.RunInputKind.Note" />), by the name each was asked for, in order: each goes under the summary, under its name, its lines kept. One left empty is left out; none when null.</param>
    /// <returns>The report.</returns>
    public static string Markdown(string title, string when, string summary, IEnumerable<RunbookStepViewModel> steps, bool preview = false, IEnumerable<KeyValuePair<string, string>>? notes = null)
    {
        ArgumentNullException.ThrowIfNull(steps);
        List<RunbookStepViewModel> all = [.. steps];
        StringBuilder text = new();
        _ = text.Append("# ").AppendLine(TableText.MarkdownSafe(title)).AppendLine();
        if (preview)
        {
            _ = text.AppendLine(TableText.MarkdownSafe(AppTexts.RunsSummaryPreview.Format())).AppendLine();
        }

        _ = text.Append(TableText.MarkdownSafe(when)).Append(' ').AppendLine(TableText.MarkdownSafe(summary)).AppendLine();

        // A note is the person's own words: its name in bold, then its lines, each escaped and
        // ended by a hard break, so the lines they wrote stay lines where the report is drawn.
        foreach ((string name, string note) in notes ?? [])
        {
            string[] lines = [.. note.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];
            if (lines.Length > 0)
            {
                _ = text.Append("**").Append(TableText.MarkdownSafe(name)).AppendLine("**").AppendLine();
                _ = text.AppendJoin("  " + Environment.NewLine, lines.Select(TableText.MarkdownSafe)).AppendLine().AppendLine();
            }
        }

        _ = text.Append(TableText.Markdown(
            [AppTexts.RunsReportStep.Format(), AppTexts.RunsReportHow.Format(), AppTexts.RunsReportFound.Format()],
            all.Select(Line),
            TableText.MarkdownSafe));
        foreach (RunbookStepViewModel step in all)
        {
            if (step.Table is not { Rows.Count: > 0 } table)
            {
                continue;
            }

            _ = text.AppendLine().Append("## ").AppendLine(TableText.MarkdownSafe(step.Name)).AppendLine();
            _ = text.AppendLine(TableText.MarkdownSafe(step.Summary)).AppendLine();
            _ = text.Append(TableText.Markdown(table.Columns, step.FirstRows));
            if (step.HasMoreRows)
            {
                _ = text.AppendLine().AppendLine(AppTexts.RunsReportRowsShown.Format(new TextValue("shown", RunbookStepViewModel.MostRowsShown), new TextValue("count", table.Rows.Count)));
            }
        }

        // What each change in a preview would have sent, as a block of code: what the tenant gave is
        // in it, and nothing in a block is a link or formatting.
        foreach (RunbookStepViewModel step in all.Where(step => preview && step.HasDraft))
        {
            string fence = Fence(step.DraftText);
            _ = text.AppendLine().Append("## ").AppendLine(TableText.MarkdownSafe(step.Name)).AppendLine();
            _ = text.AppendLine(TableText.MarkdownSafe(step.Summary)).AppendLine();
            _ = text.AppendLine(TableText.MarkdownSafe(step.DraftHeading)).AppendLine();
            _ = text.AppendLine(fence).AppendLine(step.DraftText).AppendLine(fence);
        }

        return text.ToString();
    }

    // A fence longer than any run of backticks in the text, so nothing in it ends the block early.
    private static string Fence(string text)
    {
        int longest = 0;
        int run = 0;
        foreach (char letter in text)
        {
            run = letter == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return new string('`', Math.Max(3, longest + 1));
    }

    // A step's line in the table: its name, how it went, and what came back, with what to do for a step that failed.
    private static IReadOnlyList<string> Line(RunbookStepViewModel step) =>
        [step.Name, step.StatusLine, step.HasHint ? $"{step.Summary} {step.Hint}" : step.Summary];
}
