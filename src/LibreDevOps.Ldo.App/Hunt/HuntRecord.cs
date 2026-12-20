using System.Globalization;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>What a hunt gave, as the comment that records it in Jira.</summary>
public static class HuntRecord
{
    /// <summary>
    /// The comment: a heading with the day's date, how far back the hunt looked, the query as it
    /// ran, how many rows it gave (and how many were shown, when the find box narrowed them), and
    /// the first rows shown.
    /// </summary>
    /// <param name="now">When it is recorded, in the time zone chosen in Settings: its day is the date, as a runbook's record is dated.</param>
    /// <param name="query">The query as it ran.</param>
    /// <param name="window">How far back it looked.</param>
    /// <param name="table">The results as they are shown.</param>
    /// <returns>The comment's text, a line each.</returns>
    public static string Text(DateTimeOffset now, string query, HuntWindow window, ResultGridViewModel table)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(table);
        string day = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        List<string> lines =
        [
            AtlassianTexts.RecordHeading.Format(new TextValue("title", AppTexts.HuntRecordTitle.Format()), new TextValue("date", day)),
            AppTexts.HuntRecordWindow.Format(new TextValue("span", new HuntWindowChoice(window).Span)),
            AppTexts.HuntRecordQuery.Format(),
        ];
        lines.AddRange(query.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Trim().Length > 0));
        IReadOnlyList<IReadOnlyList<string>> rows = table.ShownRows;
        bool narrowed = table.ShownText.Length > 0;
        lines.Add(narrowed
            ? AppTexts.HuntRecordRowsFound.Format(new TextValue("shown", rows.Count), new TextValue("find", table.Find.Trim()))
            : AppTexts.HuntRecordRows.FormatCount(rows.Count));
        lines.AddRange(rows.Take(JiraRows.Listed).Select(row => JiraRows.Line(table.ColumnNames, row)));
        if (rows.Count > JiraRows.Listed)
        {
            lines.Add(AtlassianTexts.RecordMore.Format(new TextValue("count", rows.Count - JiraRows.Listed)));
        }

        return string.Join('\n', lines);
    }
}
