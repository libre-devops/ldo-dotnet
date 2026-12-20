using System.Diagnostics;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Adding a comment to an issue, under the change rules: the issue's comments are read first, and a
/// comment that says exactly this already is left alone, since a comment cannot be taken back, unless
/// the plan is to add it whatever the issue holds, as a runbook adds its record each time it runs.
/// It is sent once, never again on a timeout.
/// </summary>
public sealed class JiraComments : IChangeSender<JiraCommentChange>
{
    private readonly JiraClient jira;
    private readonly TimeProvider clock;

    internal JiraComments(JiraClient jira, TimeProvider clock)
    {
        this.jira = jira;
        this.clock = clock;
    }

    /// <summary>A comment as it is sent and compared: its lines with something in them, each trimmed.</summary>
    /// <param name="text">The comment as given.</param>
    /// <returns>The comment.</returns>
    /// <exception cref="InputException">It is empty, or holds a control character other than a tab.</exception>
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        IReadOnlyList<string> lines = AdfText.Lines(text);
        if (lines.Count == 0)
        {
            throw new InputException(AtlassianTexts.CommentEmpty.With());
        }

        if (lines.Any(line => line.Any(letter => char.IsControl(letter) && letter != '\t')))
        {
            throw new InputException(AtlassianTexts.CommentControl.With());
        }

        return string.Join('\n', lines);
    }

    /// <summary>Plans a comment on an issue: one row, left alone if a comment says exactly this already.</summary>
    /// <param name="issueKey">The issue's key.</param>
    /// <param name="text">The comment.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    public Task<Plan<JiraCommentChange>> PlanAsync(string issueKey, string text, CancellationToken cancellationToken) =>
        PlanAsync(issueKey, text, repeat: false, cancellationToken);

    /// <summary>
    /// Plans a comment on an issue: one row, saying how many of the issue's comments say exactly this
    /// already. Such a comment is left alone, unless <paramref name="repeat" /> asks for it to be added
    /// again, as a runbook's record is each time the runbook runs.
    /// </summary>
    /// <param name="issueKey">The issue's key.</param>
    /// <param name="text">The comment.</param>
    /// <param name="repeat">Whether the comment is added even when the issue has one that says exactly this.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    public async Task<Plan<JiraCommentChange>> PlanAsync(string issueKey, string text, bool repeat, CancellationToken cancellationToken)
    {
        string key = IssueKeys.Require(issueKey);
        string comment = Clean(text);
        IReadOnlyList<string> said = await jira.CommentsAsync(key, cancellationToken).ConfigureAwait(false);
        int existing = said.Count(each => string.Equals(each, comment, StringComparison.Ordinal));
        JiraCommentChange row = new()
        {
            Key = key,
            Name = key,
            State = existing > 0 && !repeat ? PlannedState.AsAskedAlready : PlannedState.WillChange,
            Text = comment,
            Existing = existing,
        };
        return new Plan<JiraCommentChange>([row], clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    /// <inheritdoc />
    public async Task<ChangeOutcome> SendOneAsync(JiraCommentChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(permit);
        ApiResponse answer;
        try
        {
            answer = await jira.AddCommentAsync(change.Key, change.Text, permit).ConfigureAwait(false);
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Problem.From(error));
        }

        string id = JsonFields.Text(answer.Body, "id");
        return new ChangeOutcome(ChangeResult.Changed, id.Length > 0 ? id : null, null);
    }
}
