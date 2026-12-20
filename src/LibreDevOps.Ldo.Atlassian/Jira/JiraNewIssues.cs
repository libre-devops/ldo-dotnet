using System.Diagnostics;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Raising an issue from a runbook, under the change rules: the project and its kinds of issue are
/// read first, then the issues the app raised there, and one with the same summary (the same
/// runbook, the same day) is left alone, so running it again raises nothing. It is sent once, never
/// again on a timeout, since a second would be a second issue.
/// </summary>
public sealed partial class JiraNewIssues : IChangeSender<JiraIssueChange>
{
    /// <summary>The label every issue the app raises gets, by which it finds them again.</summary>
    public const string Label = "ldo-runbook";

    /// <summary>The longest summary Jira takes.</summary>
    public const int LongestSummary = 255;

    // How many of the issues it raised are read back to find one raised already: the newest, which
    // a run of the same day is among.
    private const int Raised = 100;

    private readonly JiraClient jira;
    private readonly TimeProvider clock;

    internal JiraNewIssues(JiraClient jira, TimeProvider clock)
    {
        this.jira = jira;
        this.clock = clock;
    }

    /// <summary>Whether a label is one Jira takes: one word, with no spaces, of at most 255 letters.</summary>
    /// <param name="label">The label.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsLabel(string label) => label is not null && LabelShape().IsMatch(label);

    /// <summary>A summary as it is sent: one line, its control characters made spaces, cut to the longest Jira takes.</summary>
    /// <param name="text">The summary as made.</param>
    /// <returns>The summary.</returns>
    public static string Summary(string text)
    {
        string line = OneLine(text);
        return line.Length <= LongestSummary ? line : line[..LongestSummary].TrimEnd();
    }

    /// <summary>Text as one line, as a summary is sent: each run of spaces and control characters made one space, and trimmed. It isn't cut.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The line.</returns>
    internal static string OneLine(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Spaces().Replace(text, " ").Trim();
    }

    /// <summary>Plans raising an issue: one row, left alone if the app raised one with this summary in the project already.</summary>
    /// <param name="project">The project's key.</param>
    /// <param name="type">The kind of issue, by its name, whatever its case.</param>
    /// <param name="summary">The summary.</param>
    /// <param name="text">The description.</param>
    /// <param name="labels">Labels it gets besides the app's own.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="InputException">The project is not a key, the description is empty, or a label is not one.</exception>
    /// <exception cref="ConfigException">The project has no kind of issue of that name.</exception>
    public async Task<Plan<JiraIssueChange>> PlanAsync(string project, string type, string summary, string text, IReadOnlyList<string> labels, CancellationToken cancellationToken)
    {
        string key = JiraQueries.RequireProject(project);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(labels);
        string line = Summary(summary);
        string description = JiraComments.Clean(text);
        if (labels.FirstOrDefault(label => !IsLabel(label)) is { } bad)
        {
            throw new InputException(AtlassianTexts.RaiseLabelBad.With(new TextValue("label", bad)));
        }

        IReadOnlyList<JiraIssueType> types = await jira.IssueTypesAsync(key, cancellationToken).ConfigureAwait(false);
        JiraIssueType kind = types.FirstOrDefault(each => string.Equals(each.Name, type.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ConfigException(
                AtlassianTexts.RaiseNoType.With(new TextValue("project", key), new TextValue("type", type), new TextValue("types", string.Join(", ", types.Select(each => each.Name)))),
                AtlassianTexts.RaiseNoTypeHint.With());
        JiraSearch raised = await jira.SearchAsync($"project = {key} AND labels = {Label} ORDER BY created DESC", Raised, cancellationToken).ConfigureAwait(false);
        JiraIssue? already = raised.Issues.FirstOrDefault(issue => string.Equals(issue.Summary, line, StringComparison.Ordinal));
        JiraIssueChange row = new()
        {
            Key = $"{key} {line}",
            Name = already?.Key ?? key,
            State = already is null ? PlannedState.WillChange : PlannedState.AsAskedAlready,
            Project = key,
            Type = kind,
            Summary = line,
            Text = description,
            Labels = [Label, .. labels.Where(label => label != Label).Distinct(StringComparer.Ordinal)],
        };
        return new Plan<JiraIssueChange>([row], clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    /// <inheritdoc />
    public async Task<ChangeOutcome> SendOneAsync(JiraIssueChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(permit);
        ApiResponse answer;
        try
        {
            answer = await jira.CreateIssueAsync(change, permit).ConfigureAwait(false);
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Problem.From(error));
        }

        // The key Jira gave the issue goes where a service's word on a change goes, as a comment's id does.
        string key = JsonFields.Text(answer.Body, "key");
        return new ChangeOutcome(ChangeResult.Changed, key.Length > 0 ? key : null, null);
    }

    [GeneratedRegex(@"^[^\s\p{Cc}]{1,255}\z")]
    private static partial Regex LabelShape();

    [GeneratedRegex(@"[\p{Cc}\s]+")]
    private static partial Regex Spaces();
}
