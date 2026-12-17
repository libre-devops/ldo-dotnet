using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.Atlassian.Jira;

namespace LibreDevOps.Ldo.App.Jira;

/// <summary>One issue a search found: its key, summary and status, and in short what it is and who has it.</summary>
/// <param name="issue">The issue.</param>
public sealed partial class JiraIssueRowViewModel(JiraIssue issue) : ObservableObject
{
    /// <summary>Whether it is ticked, to be changed with the others ticked.</summary>
    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    /// <summary>The issue.</summary>
    public JiraIssue Issue { get; } = issue ?? throw new ArgumentNullException(nameof(issue));

    /// <summary>Its key.</summary>
    public string Key => Issue.Key;

    /// <summary>Its summary.</summary>
    public string Summary => Issue.Summary;

    /// <summary>Its status.</summary>
    public string StatusText => Issue.Status;

    /// <summary>How Jira groups its status, for the view's colours: TODO, DOING or DONE.</summary>
    public string StatusKey => JiraWords.StatusKey(Issue);

    /// <summary>What it is, who has it and how pressing it is.</summary>
    public string CaptionText => JiraWords.Caption(Issue);

    /// <summary>When it last changed, in UTC as Jira gives it.</summary>
    public string UpdatedText => Issue.Updated?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
}
