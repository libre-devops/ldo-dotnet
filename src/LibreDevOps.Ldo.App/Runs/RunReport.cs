using System.Text;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// A run written up for whoever comes next: in Markdown, which a ticket, a chat or a wiki draws as a
/// page and which reads as plain text where it is not drawn. It holds the steps, how each went and
/// what it said, then each step's table, the first rows of it as the step's panel shows them. A
/// value in a step's table is a code span, and every other line is escaped, so nothing from the
/// tenant becomes a link, a heading or formatting in GitHub-style Markdown.
/// </summary>
public static class RunReport
{
    /// <summary>Writes up a run.</summary>
    /// <param name="title">The runbook's name.</param>
    /// <param name="when">When it ran, in a sentence.</param>
    /// <param name="summary">How the run went, in a sentence.</param>
    /// <param name="steps">The steps, in the order the diagram draws them.</param>
    /// <returns>The report.</returns>
    public static string Markdown(string title, string when, string summary, IEnumerable<RunbookStepViewModel> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        List<RunbookStepViewModel> all = [.. steps];
        StringBuilder text = new();
        _ = text.Append("# ").AppendLine(TableText.MarkdownSafe(title)).AppendLine();
        _ = text.Append(TableText.MarkdownSafe(when)).Append(' ').AppendLine(TableText.MarkdownSafe(summary)).AppendLine();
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

        return text.ToString();
    }

    // A step's line in the table: its name, how it went, and what came back, with what to do for a step that failed.
    private static IReadOnlyList<string> Line(RunbookStepViewModel step) =>
        [step.Name, step.StatusLine, step.HasHint ? $"{step.Summary} {step.Hint}" : step.Summary];
}
