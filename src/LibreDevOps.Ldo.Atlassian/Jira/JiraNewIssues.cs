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

    /// <summary>
    /// Plans raising an issue: one row, left alone if the app raised one with this summary in the
    /// project already (once a day), or one that is still open (only if none is open). The type and
    /// its create screen are read first, and an issue the screen can't take as asked is refused
    /// before anything is sent.
    /// </summary>
    /// <param name="asked">The issue as the step asks for it.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="InputException">The project is not a key, the summary is empty, the description holds a control character, a label is not one, or the assignee is not one.</exception>
    /// <exception cref="ConfigException">The project has no issue type of that name, or its create screen can't take the issue as asked (<see cref="JiraCreateScreen.Refuses" />).</exception>
    public async Task<Plan<JiraIssueChange>> PlanAsync(JiraNewIssue asked, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asked);
        string key = JiraQueries.RequireProject(asked.Project);
        ArgumentNullException.ThrowIfNull(asked.Type);
        ArgumentNullException.ThrowIfNull(asked.Labels);
        string line = Summary(asked.Summary);
        if (line.Length == 0)
        {
            throw new InputException(AtlassianTexts.RaiseSummaryEmpty.With(), AtlassianTexts.RaiseSummaryEmptyHint.With());
        }

        // An issue may go without a description: Clean refuses an empty comment, not an empty one of these.
        AdfDocument description = asked.Description is { } laidOut ? JiraComments.Checked(laidOut)
            : AdfText.Lines(asked.Text).Count == 0 ? AdfDocument.Empty
            : AdfDocument.Paragraphs(JiraComments.Clean(asked.Text));
        if (asked.Labels.FirstOrDefault(label => !IsLabel(label)) is { } bad)
        {
            throw new InputException(AtlassianTexts.RaiseLabelBad.With(new TextValue("label", bad)));
        }

        if (asked.Assignee is not null && !JiraNewIssue.IsAssignee(asked.Assignee))
        {
            throw new InputException(AtlassianTexts.RaiseAssigneeBad.With(), AtlassianTexts.RaiseAssigneeBadHint.With());
        }

        IReadOnlyList<JiraIssueType> types = await jira.IssueTypesAsync(key, cancellationToken).ConfigureAwait(false);
        JiraIssueType kind = types.FirstOrDefault(each => string.Equals(each.Name, asked.Type.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ConfigException(
                AtlassianTexts.RaiseNoType.With(new TextValue("project", key), new TextValue("type", asked.Type), new TextValue("types", string.Join(", ", types.Select(each => each.Name)))),
                AtlassianTexts.RaiseNoTypeHint.With());
        JiraCreateScreen screen = new(await jira.CreateFieldsAsync(key, kind.Id, cancellationToken).ConfigureAwait(false));
        if (screen.Refuses(key, kind.Name, asked.Priority, asked.Assignee is not null, description.Text.Length > 0) is { } refused)
        {
            throw refused;
        }

        // Only if none is open: a done issue with the summary is no reason not to create another.
        string open = asked.Once == JiraOnce.WhileOpen ? " AND statusCategory != Done" : string.Empty;
        JiraSearch raised = await jira.SearchAsync($"project = {key} AND labels = {Label}{open} ORDER BY created DESC", Raised, cancellationToken).ConfigureAwait(false);
        JiraIssue? already = raised.Issues.FirstOrDefault(issue => string.Equals(issue.Summary, line, StringComparison.Ordinal) && !(asked.Once == JiraOnce.WhileOpen && issue.IsDone));
        JiraIssueChange row = new()
        {
            Key = $"{key} {line}",
            Name = already?.Key ?? key,
            State = already is null ? PlannedState.WillChange : PlannedState.AsAskedAlready,
            Project = key,
            Type = kind,
            Summary = line,
            Body = description,
            Labels = [Label, .. asked.Labels.Where(label => label != Label).Distinct(StringComparer.Ordinal)],
            Priority = asked.Priority is null ? null : screen.Priority(asked.Priority),

            // Who "me" is, is read only when there is an issue to give them.
            Assignee = already is null ? await AssigneeAsync(asked, cancellationToken).ConfigureAwait(false) : null,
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

    // The assignee as it is sent: the account's own for "me", nobody, a person, or the project's default.
    private async Task<JiraAssignee?> AssigneeAsync(JiraNewIssue asked, CancellationToken cancellationToken)
    {
        switch (asked.Assignee)
        {
            case null:
                return null;
            case JiraNewIssue.Nobody:
                return JiraAssignee.Nobody;
            case JiraNewIssue.Myself:
                JiraPerson me = await jira.MyselfAsync(cancellationToken).ConfigureAwait(false);
                return new JiraAssignee(me.AccountId, me.DisplayName);
            default:
                return new JiraAssignee(asked.Assignee, asked.AssigneeName);
        }
    }

    [GeneratedRegex(@"^[^\s\p{Cc}]{1,255}\z")]
    private static partial Regex LabelShape();

    [GeneratedRegex(@"[\p{Cc}\s]+")]
    private static partial Regex Spaces();
}
