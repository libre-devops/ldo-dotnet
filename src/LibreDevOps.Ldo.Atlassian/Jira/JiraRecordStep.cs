using System.Globalization;
using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook's record: what its checks found, added to one issue as a comment. It follows the change
/// rules: the issue's comments are read first, and a comment that says the same already (the same
/// day, the same findings) is left alone, so running it again changes nothing.
/// </summary>
public sealed partial class JiraRecordStep : RunbookStep
{
    // A check's rows past this many are counted, not listed: the comment is a record, not the data.
    private const int RowsListed = 20;

    private readonly string issue;
    private readonly string heading;
    private readonly IReadOnlyList<RunbookStep> checks;
    private readonly AtlassianSession session;
    private readonly TimeProvider clock;

    /// <summary>Makes the step.</summary>
    /// <param name="id">The step's id in its runbook.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="purpose">Why it is there.</param>
    /// <param name="record">The issue, the comment's first line, and the checks it records, which it waits for.</param>
    /// <param name="session">The Atlassian profile's session.</param>
    /// <param name="clock">The clock, for the day's date.</param>
    /// <exception cref="InputException">The issue's key is not one.</exception>
    public JiraRecordStep(string id, Phrase name, Phrase purpose, JiraRecord record, AtlassianSession session, TimeProvider clock)
        : base(id, StepKind.Record, name, purpose, Ids(record))
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(clock);
        issue = IssueKeys.Require(record.Issue);
        heading = record.Heading;
        checks = record.Checks;
        this.session = session;
        this.clock = clock;
    }

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new(AtlassianTexts.StepSite.With(), session.Profile.Site.Host),
        new(AtlassianTexts.StepIssue.With(), issue),
        new(AtlassianTexts.StepAdds.With(), AtlassianTexts.StepAddsComment.Format()),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        cancellationToken.ThrowIfCancellationRequested();
        (string text, int findings) = Record(earlier);
        Plan<JiraCommentChange> plan = await session.Comments.PlanAsync(issue, text, cancellationToken).ConfigureAwait(false);
        TextValue[] values = [new("issue", issue), new("findings", findings), new("checks", checks.Count)];
        if (plan.Rows[0].State == PlannedState.AsAskedAlready)
        {
            return Outcome(AtlassianTexts.StepAlready.With(values));
        }

        ChangeReport<JiraCommentChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.Comments, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        ChangeOutcome outcome = report.Rows[0].Outcome;
        cancellationToken.ThrowIfCancellationRequested();
        return outcome.Result == ChangeResult.Changed
            ? Outcome(AtlassianTexts.StepRecorded.With(values))
            : throw Refused(outcome.Problem);
    }

    /// <summary>The comment for what the checks gave, and how many rows they found between them.</summary>
    /// <param name="earlier">What each check gave, by its id.</param>
    /// <returns>The comment and the count.</returns>
    internal (string Text, int Findings) Record(IReadOnlyDictionary<string, StepOutcome> earlier)
    {
        string day = clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        List<string> lines = [AtlassianTexts.RecordHeading.Format(new TextValue("title", heading), new TextValue("date", day))];
        int findings = 0;
        foreach (RunbookStep check in checks)
        {
            if (!earlier.TryGetValue(check.Id, out StepOutcome? outcome))
            {
                continue;
            }

            lines.Add(AtlassianTexts.RecordCheck.Format(new TextValue("name", check.Name.ToString()), new TextValue("summary", outcome.Summary.ToString())));
            if (outcome.Table is { } table)
            {
                findings += table.Rows.Count;
                lines.AddRange(table.Rows.Take(RowsListed).Select(row => "- " + Row(table.Columns, row)));
                if (table.Rows.Count > RowsListed)
                {
                    lines.Add(AtlassianTexts.RecordMore.Format(new TextValue("count", table.Rows.Count - RowsListed)));
                }
            }
        }

        lines.Add(AtlassianTexts.RecordTotal.Format(new TextValue("checks", checks.Count), new TextValue("findings", findings)));
        return (string.Join('\n', lines), findings);
    }

    private static string[] Ids(JiraRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return [.. record.Checks.Select(check => check.Id)];
    }

    // A value from a check can hold line breaks or control characters, which a comment's line cannot.
    private static string Row(IReadOnlyList<string> columns, IReadOnlyList<string> row) =>
        string.Join("; ", columns.Zip(row, (column, value) => $"{column}: {Unbroken().Replace(value, " ").Trim()}"));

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

    [GeneratedRegex(@"[\p{Cc}\s]+")]
    private static partial Regex Unbroken();
}
