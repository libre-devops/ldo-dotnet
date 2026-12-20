using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// Sends one planned change to an issue, a request for each row. Every one is sent again only
/// when Jira said it did not take it, the rule all writes keep: a comment sent twice is there
/// twice, and a transition taken twice may move the issue on again.
/// </summary>
public sealed class JiraSender : IChangeSender<JiraChange>
{
    private readonly JiraClient jira;

    internal JiraSender(JiraClient jira) => this.jira = jira;

    /// <inheritdoc/>
    public async Task<ChangeOutcome> SendOneAsync(JiraChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(permit);
        if (change.State != PlannedState.WillChange || change.Kind is not { } kind)
        {
            throw new ArgumentException("Only a row that will change is sent.", nameof(change));
        }

        string key = change.Issue.Key;
        ApiResponse answer;
        try
        {
            answer = kind switch
            {
                JiraChangeKind.Assignee => await jira.AssignAsync(key, change.AccountId ?? string.Empty, permit).ConfigureAwait(false),
                JiraChangeKind.Labels => await jira.LabelAsync(key, change.LabelsRemoved, change.LabelsAdded, permit).ConfigureAwait(false),
                JiraChangeKind.Status => await jira.TransitionAsync(key, change.Transition?.Id ?? throw new ArgumentException("A status row carries its transition.", nameof(change)), permit).ConfigureAwait(false),
                JiraChangeKind.Comment => await jira.AddCommentAsync(key, AdfDocument.Paragraphs(change.Comment ?? throw new ArgumentException("A comment row carries its text.", nameof(change))), permit).ConfigureAwait(false),
                _ => throw new ArgumentException("A row changes one of the kinds there are.", nameof(change)),
            };
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Explained(error));
        }

        string id = answer.Body.ValueKind == System.Text.Json.JsonValueKind.Object ? JsonFields.Text(answer.Body, "id") : string.Empty;
        return new ChangeOutcome(ChangeResult.Changed, id.Length > 0 ? id : null, null);
    }

    // A refusal for want of the project's permission says what changing an issue takes.
    private static Problem Explained(ApiException error) => error.Status == 403
        ? Problem.From(error) with { Hint = AtlassianTexts.HintWrite.Format(), HintCode = AtlassianTexts.HintWrite.Id }
        : Problem.From(error);
}
