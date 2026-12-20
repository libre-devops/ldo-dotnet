using System.Globalization;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook's record: the person's own comment and what its checks found, added to one issue as a
/// comment. It follows the change rules: the issue's comments are read first, and a comment that
/// says the same already (the same text, the same day, the same findings) is left alone, so running
/// it again changes nothing.
/// </summary>
public sealed class JiraRecordStep : RunbookStep
{
    // How much of the comment's first line the plan shows.
    private const int Shown = 80;

    private readonly string issue;
    private readonly string heading;
    private readonly IReadOnlyList<RunbookStep> checks;
    private readonly string? comment;
    private readonly bool results;
    private readonly AtlassianSession session;
    private readonly TimeProvider clock;
    private readonly RunInputs inputs;

    /// <summary>Makes the step.</summary>
    /// <param name="id">The step's id in its runbook.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="purpose">Why it is there.</param>
    /// <param name="record">The issue, the person's comment, the results' heading, and the checks it records, which it waits for.</param>
    /// <param name="session">The Atlassian profile's session.</param>
    /// <param name="clock">The clock, for the day's date.</param>
    /// <param name="inputs">What its runbook asks for at Run, which the comment's placeholders name; nothing when not given.</param>
    /// <exception cref="InputException">The issue's key is not one.</exception>
    public JiraRecordStep(string id, Phrase name, Phrase purpose, JiraRecord record, AtlassianSession session, TimeProvider clock, RunInputs? inputs = null)
        : base(id, StepKind.Record, name, purpose, Ids(record))
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(clock);
        issue = IssueKeys.Require(record.Issue);
        heading = record.Heading;
        checks = record.Checks;
        comment = string.IsNullOrWhiteSpace(record.Comment) ? null : record.Comment;
        results = record.Results;
        this.session = session;
        this.clock = clock;
        this.inputs = inputs ?? RunInputs.None;
    }

    /// <inheritdoc />
    public override bool Changes => true;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new(AtlassianTexts.StepSite.With(), session.Profile.Site.Host),
        new(AtlassianTexts.StepIssue.With(), issue),
        new(AtlassianTexts.StepAdds.With(), (results ? AtlassianTexts.StepAddsComment : AtlassianTexts.StepAddsCommentOnly).Format()),

        // The comment as written, placeholders and all: its first line, which is enough to know it by.
        .. comment is null ? [] : new[] { new StepFact(AtlassianTexts.StepComment.With(), Shorten.To(AdfText.Lines(comment)[0], Shown)) },
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        cancellationToken.ThrowIfCancellationRequested();
        (string text, int findings, int ran) = Record(earlier);
        Plan<JiraCommentChange> plan = await session.Comments.PlanAsync(issue, text, cancellationToken).ConfigureAwait(false);
        TextValue[] values = [new("issue", issue), new("findings", findings), new("checks", ran)];
        if (plan.Rows[0].State == PlannedState.AsAskedAlready)
        {
            return Outcome(AtlassianTexts.StepAlready.With(values));
        }

        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        return Ended(report.Rows[0].Outcome, values, cancellationToken);
    }

    /// <summary>The comment, the person's text above what the checks gave; how many rows they found between them, and how many of them ran.</summary>
    /// <param name="earlier">What each check gave, by its id.</param>
    /// <returns>The comment and the counts.</returns>
    internal (string Text, int Findings, int Ran) Record(IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        string day = clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string own = comment is null ? string.Empty : RunText.Fill(comment, RunText.Values(heading, day, inputs));
        return JiraWriting.Compose(own, results, heading, day, checks, earlier);
    }

    /// <summary>
    /// What the step gives once the change runner is done with the comment. What became of the comment
    /// decides, not the token: a comment that was added stays added, even when the run was cancelled
    /// while it was being sent.
    /// </summary>
    /// <param name="outcome">What became of the comment.</param>
    /// <param name="values">The issue and the counts, for the summary.</param>
    /// <param name="cancellationToken">The run's token, for a comment the runner stopped before sending it.</param>
    /// <returns>The step's outcome.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled before the comment was sent: nothing was.</exception>
    /// <exception cref="ApiException">The site refused the comment, or its answer couldn't be read.</exception>
    internal StepOutcome Ended(ChangeOutcome outcome, TextValue[] values, CancellationToken cancellationToken) => outcome.Result switch
    {
        ChangeResult.Changed => Outcome(AtlassianTexts.StepRecorded.With(values)),
        ChangeResult.Stopped => throw new OperationCanceledException(cancellationToken),
        ChangeResult.Failed or ChangeResult.AcceptedAnswerUnread or ChangeResult.WaitingForApproval or ChangeResult.NotAttempted or _ => throw Refused(outcome.Problem),
    };

    private static string[] Ids(JiraRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return [.. record.Checks.Select(check => check.Id)];
    }

    private StepOutcome Outcome(Phrase summary) => new(
        summary,
        [
            new StepFact(AtlassianTexts.StepIssue.With(), issue),
            new StepFact(AtlassianTexts.StepLink.With(), $"https://{session.Profile.Site.Host}/browse/{issue}"),
        ]);

    private ApiException Refused(Problem? problem)
    {
        string why = problem is null ? string.Empty : string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
        return new ApiException(AtlassianTexts.StepRefused.With(new TextValue("issue", issue), new TextValue("problem", why)))
        {
            Api = JiraApi.Name,
            Status = problem?.Status,
            ServiceCode = problem?.ServiceCode,
            RequestId = problem?.RequestId,
        };
    }
}
