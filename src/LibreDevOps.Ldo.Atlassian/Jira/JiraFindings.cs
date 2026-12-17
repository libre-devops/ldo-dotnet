using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// What a runbook's checks found, as Jira text: a heading with the day, a line for each check that
/// ran, the first rows of its table, and the totals. A record's comment and a raised issue's
/// description say the same.
/// </summary>
public static class JiraFindings
{
    /// <summary>The text for what the checks gave, and how many rows they found between them.</summary>
    /// <param name="heading">The first line, before the day: the runbook's name, say.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="checks">The checks it tells of, in order.</param>
    /// <param name="earlier">What each check gave, by its id; a check that did not run is left out.</param>
    /// <returns>The text and the count.</returns>
    public static (string Text, int Findings) Of(string heading, string day, IReadOnlyList<RunbookStep> checks, IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(earlier);
        List<string> lines = [AtlassianTexts.RecordHeading.Format(new TextValue("title", heading), new TextValue("date", day))];
        int findings = 0;
        foreach (RunbookStep check in checks)
        {
            if (!earlier.TryGetValue(check.Id, out StepOutcome? outcome))
            {
                continue;
            }

            lines.Add(AtlassianTexts.RecordCheck.Format(new TextValue("name", check.Name.ToString()), new TextValue("summary", outcome.Summary.ToString())));
            if (outcome.Table is { } table)
            {
                findings += table.Rows.Count;
                lines.AddRange(table.Rows.Take(JiraRows.Listed).Select(row => JiraRows.Line(table.Columns, row)));
                if (table.Rows.Count > JiraRows.Listed)
                {
                    lines.Add(AtlassianTexts.RecordMore.Format(new TextValue("count", table.Rows.Count - JiraRows.Listed)));
                }
            }
        }

        lines.Add(AtlassianTexts.RecordTotal.Format(new TextValue("checks", checks.Count), new TextValue("findings", findings)));
        return (string.Join('\n', lines), findings);
    }
}
