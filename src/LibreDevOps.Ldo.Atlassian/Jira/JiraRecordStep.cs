using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook's record: the person's own comment and what its checks found, added to one issue as a
/// comment each time the runbook runs, whatever comments the issue has already, since each run is
/// an event of its own and a day with nothing new is worth recording too. It follows the change
/// rules: the issue's comments are read first, and the comment is sent once, never again on a
/// timeout. A try that got no clear answer from Jira (none at all, or a server error) is
/// remembered, so the next try with the same text, as Re-run failed steps makes it, reads whether
/// Jira took it: the issue holds one more comment that says it. Then it isn't sent again, and the
/// record is never added twice for one run. With the check results it runs once any check
/// succeeded, and a check that failed has a line saying so and why; with only the person's own text
/// it records no check, so it waits for every check, as any step does.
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
    private readonly Lock gate = new();

    // The last comment sent without a clear answer from Jira, with how many of the issue's comments
    // said exactly that before it was sent; null when every try had a clear answer.
    private (string Text, int Existing)? unanswered;

    /// <summary>Makes the step.</summary>
    /// <param name="id">The step's id in its runbook.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="purpose">Why it is there.</param>
    /// <param name="record">The issue, the person's comment, the results' heading, and the checks it records, which it waits for.</param>
    /// <param name="session">The Atlassian profile's session.</param>
    /// <param name="clock">The clock, for the day's date in its time zone: the app's gives the one chosen in Settings.</param>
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
    public override bool Records => results;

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
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        CommentAsync(JiraFindings.Succeeded(earlier), cancellationToken);

    /// <inheritdoc />
    public override Task<StepOutcome> RecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        CommentAsync(JiraSaid.Ended(waited), cancellationToken);

    /// <summary>
    /// Reads the issue's comments as a run does and adds nothing: the outcome says what a run would
    /// add, and its draft is the comment as it would be sent.
    /// </summary>
    /// <param name="earlier">What each check gave in the preview, by its id.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>What a run would do, as an outcome that sent nothing.</returns>
    public override Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        PreviewCommentAsync(JiraFindings.Succeeded(earlier), cancellationToken);

    /// <summary>As <see cref="PreviewAsync" />, told what became of each check in the preview, as <see cref="RecordAsync" /> is.</summary>
    /// <param name="waited">What became of each check, in order.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>What a run would do, as an outcome that sent nothing.</returns>
    public override Task<StepOutcome> PreviewRecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        PreviewCommentAsync(JiraSaid.Ended(waited), cancellationToken);

    /// <summary>The comment, the person's text above what the checks gave; how many rows they found between them, and how many of them ran.</summary>
    /// <param name="earlier">What each check gave, by its id.</param>
    /// <returns>The comment and the counts.</returns>
    internal (AdfDocument Document, int Findings, int Ran) Record(IReadOnlyDictionary<string, StepOutcome> earlier) => Record(JiraFindings.Succeeded(earlier));

    /// <summary>The comment, the person's text above what became of the checks; how many rows they found between them, and how many of them ran. It is dated today where the person is (<see cref="JiraWriting.Today" />).</summary>
    /// <param name="ended">What became of each check, by its id.</param>
    /// <returns>The comment and the counts.</returns>
    internal (AdfDocument Document, int Findings, int Ran) Record(IReadOnlyDictionary<string, StepReport> ended)
    {
        string day = JiraWriting.Today(clock);
        string own = comment is null ? string.Empty : RunText.Fill(comment, RunText.Values(heading, day, inputs));
        return JiraWriting.Compose(own, results, heading, day, checks, ended);
    }

    /// <summary>
    /// What the step gives once the change runner is done with the comment. What became of the comment
    /// decides, not the token: a comment that was added stays added, even when the run was cancelled
    /// while it was being sent, and one Jira took but whose answer couldn't be read was added too.
    /// </summary>
    /// <param name="outcome">What became of the comment.</param>
    /// <param name="said">What the summary says: the counts, and how many checks didn't succeed.</param>
    /// <param name="cancellationToken">The run's token, for a comment the runner stopped before sending it.</param>
    /// <returns>The step's outcome: a warning when a check it records didn't succeed.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled before the comment was sent: nothing was.</exception>
    /// <exception cref="ApiException">The site refused the comment, or gave no answer.</exception>
    internal StepOutcome Ended(ChangeOutcome outcome, JiraSaid said, CancellationToken cancellationToken) => outcome.Result switch
    {
        ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread => Outcome(said.Of(AtlassianTexts.StepRecorded, AtlassianTexts.StepRecordedOnly, new TextValue("issue", issue)), said.Missing > 0),
        ChangeResult.Stopped => throw new OperationCanceledException(cancellationToken),
        ChangeResult.Failed or ChangeResult.WaitingForApproval or ChangeResult.NotAttempted or _ => throw Refused(outcome.Problem),
    };

    // The comment is added every time, whatever the issue holds, but never twice for one try: when
    // the last try with this text got no clear answer and the issue now holds more comments that say
    // it than it did before that try, Jira took it, and it isn't sent again.
    private async Task<StepOutcome> CommentAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        (Plan<JiraCommentChange> plan, JiraSaid said) = await PlanAsync(ended, cancellationToken).ConfigureAwait(false);
        JiraCommentChange row = plan.Rows[0];
        if (Took(row))
        {
            return Outcome(said.Of(AtlassianTexts.StepRecordedEarlier, AtlassianTexts.StepRecordedEarlierOnly, new TextValue("issue", issue)), said.Missing > 0);
        }

        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        ChangeOutcome outcome = report.Rows[0].Outcome;
        Remember(row, outcome);
        return Ended(outcome, said, cancellationToken);
    }

    // A preview reads and plans as a run does, and sends nothing: what it says is what the run would,
    // the comment as it would be sent with it. What the step remembers of an earlier try is left as it was.
    private async Task<StepOutcome> PreviewCommentAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        (Plan<JiraCommentChange> plan, JiraSaid said) = await PlanAsync(ended, cancellationToken).ConfigureAwait(false);
        JiraCommentChange row = plan.Rows[0];
        TextValue named = new("issue", issue);
        return Taken(row)
            ? Outcome(said.Of(AtlassianTexts.StepRecordedEarlier, AtlassianTexts.StepRecordedEarlierOnly, named), said.Missing > 0) with { Planned = true }
            : Outcome(said.Of(AtlassianTexts.StepPreviewComment, AtlassianTexts.StepPreviewCommentOnly, named), said.Missing > 0) with
            {
                Planned = true,
                Draft = new StepDraft(AtlassianTexts.StepComment.With(), JiraDrafts.Text(row.Body)),
            };
    }

    // What a run and a preview read before anything is sent: the comment for what became of the checks,
    // the issue's comments, and what the summary says.
    private async Task<(Plan<JiraCommentChange> Plan, JiraSaid Said)> PlanAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        (AdfDocument document, int findings, int ran) = Record(ended);
        Plan<JiraCommentChange> plan = await session.Comments.PlanAsync(issue, document, repeat: true, cancellationToken).ConfigureAwait(false);
        return (plan, new JiraSaid(results, checks, ended, findings, ran));
    }

    // Whether Jira took the last try, which got no clear answer: this is its text, and the issue holds
    // more comments that say it than it did before that try. Taken, the try is done with.
    private bool Took(JiraCommentChange row)
    {
        lock (gate)
        {
            bool took = Says(row);
            if (took)
            {
                unanswered = null;
            }

            return took;
        }
    }

    // Whether Jira took the last try, as Took asks, without being done with it: a preview's question.
    private bool Taken(JiraCommentChange row)
    {
        lock (gate)
        {
            return Says(row);
        }
    }

    // Asked holding the gate: whether the issue now holds more comments saying the last unanswered try's text than it did then.
    private bool Says(JiraCommentChange row) =>
        unanswered is { } earlier && string.Equals(earlier.Text, row.Text, StringComparison.Ordinal) && row.Existing > earlier.Existing;

    // A try that got no clear answer (no answer at all, or a server error) is remembered with what the
    // issue held before it; a clear answer, taken or refused, forgets it, so the next try is sent. A
    // try stopped before it was sent tells nothing new.
    private void Remember(JiraCommentChange row, ChangeOutcome outcome)
    {
        lock (gate)
        {
            unanswered = outcome.Result switch
            {
                ChangeResult.Failed when outcome.Problem?.Status is null or >= 500 => (row.Text, row.Existing),
                ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread or ChangeResult.Failed => null,
                ChangeResult.Stopped or ChangeResult.NotAttempted or ChangeResult.WaitingForApproval or _ => unanswered,
            };
        }
    }

    private static string[] Ids(JiraRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return [.. record.Checks.Select(check => check.Id)];
    }

    private StepOutcome Outcome(Phrase summary, bool warns) => new(
        summary,
        [
            new StepFact(AtlassianTexts.StepIssue.With(), issue),
            .. IssuePages.LinkFact(session.Profile.Site, issue),
        ],
        NeedsAttention: warns);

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
