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
    public static IReadOnlyList<DetailFact> Facts(JiraIssue issue, TimeZoneInfo? zone = null) =>
    [
        .. new DetailFact[]
        {
            new(AppTexts.JiraIssueType.Format(), issue.Type),
            new(AppTexts.JiraIssuePriority.Format(), issue.Priority),
            new(AppTexts.JiraIssueProject.Format(), issue.Project),
            new(AppTexts.JiraIssueReporter.Format(), issue.Reporter ?? string.Empty),
            new(AppTexts.JiraIssueLabels.Format(), string.Join(", ", issue.Labels)),
            new(AppTexts.JiraIssueCreated.Format(), Time(issue.Created, zone)),
        }.Where(fact => fact.Value.Length > 0),
    ];

    // A time as the pages show one, in the zone chosen for times (UTC when none is given); empty for none.
    internal static string Time(DateTimeOffset? at, TimeZoneInfo? zone) =>
        at is { } time ? TimeZoneInfo.ConvertTime(time, zone ?? TimeZoneInfo.Utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : string.Empty;
}
