using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian.Jira;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Jira;

/// <summary>One issue a search found: its key, summary and status, and in short what it is and who has it.</summary>
/// <param name="issue">The issue.</param>
/// <param name="zone">The time zone times are shown in; UTC when null.</param>
public sealed partial class JiraIssueRowViewModel(JiraIssue issue, TimeZoneInfo? zone = null) : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Spoken;

    /// <summary>The issue's key and summary, as a screen reader says them.</summary>
    public string Spoken => AppTexts.SpokenIssue.Format(new TextValue("key", Key), new TextValue("summary", Summary));

    /// <summary>What a screen reader says for its tick, so that each line's sounds different.</summary>
    public string TickName => AppTexts.SpokenTick.Format(new TextValue("item", Spoken));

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

    /// <summary>When it last changed, in the time zone times are shown in.</summary>
    public string UpdatedText => JiraWords.Time(Issue.Updated, zone);
}
