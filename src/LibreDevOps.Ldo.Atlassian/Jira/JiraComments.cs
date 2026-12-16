using System.Diagnostics;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Adding a comment to an issue, under the change rules: the issue's comments are read first, and a
/// comment that says exactly this already is left alone, since a comment cannot be taken back. It
/// is sent once, never again on a timeout.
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
    public async Task<Plan<JiraCommentChange>> PlanAsync(string issueKey, string text, CancellationToken cancellationToken)
    {
        string key = IssueKeys.Require(issueKey);
        string comment = Clean(text);
        IReadOnlyList<string> said = await jira.CommentsAsync(key, cancellationToken).ConfigureAwait(false);
        JiraCommentChange row = new()
        {
            Key = key,
            Name = key,
            State = said.Contains(comment, StringComparer.Ordinal) ? PlannedState.AsAskedAlready : PlannedState.WillChange,
            Text = comment,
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
