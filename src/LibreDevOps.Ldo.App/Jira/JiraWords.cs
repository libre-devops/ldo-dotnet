using System.Globalization;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.App.Jira;

// How an issue reads on the Jira page, in the list and when chosen.
internal static class JiraWords
{
    public static string StatusKey(JiraIssue issue) => issue.StatusCategory switch
    {
        "done" => "DONE",
        "indeterminate" => "DOING",
        _ => issue.IsDone ? "DONE" : "TODO",
    };

    public static string Caption(JiraIssue issue) => string.Join(
        " · ",
        new[] { issue.Type, issue.Assignee ?? AppTexts.JiraUnassigned.Format(), issue.Priority }.Where(part => part.Length > 0));

    // What the issue card shows beyond its key, summary, status, assignee and last change.
    public static IReadOnlyList<DetailFact> Facts(JiraIssue issue) =>
    [
        .. new DetailFact[]
        {
            new(AppTexts.JiraIssueType.Format(), issue.Type),
            new(AppTexts.JiraIssuePriority.Format(), issue.Priority),
            new(AppTexts.JiraIssueProject.Format(), issue.Project),
            new(AppTexts.JiraIssueReporter.Format(), issue.Reporter ?? string.Empty),
            new(AppTexts.JiraIssueLabels.Format(), string.Join(", ", issue.Labels)),
            new(AppTexts.JiraIssueCreated.Format(), issue.Created?.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture) ?? string.Empty),
        }.Where(fact => fact.Value.Length > 0),
    ];
}
