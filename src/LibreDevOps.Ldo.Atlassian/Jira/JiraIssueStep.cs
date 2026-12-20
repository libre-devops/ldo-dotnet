using System.Globalization;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook's issue: what its checks found, raised as a new issue in a project, once a day. Its
/// summary is the title, what the runbook was given at Run, and the day, so running it again the
/// same day finds the issue it raised and raises nothing; a run for another device raises another.
/// To raise one only when something was found, give it only_if.
/// </summary>
public sealed class JiraIssueStep : RunbookStep
{
    // How much of what was given at Run a summary keeps at least, when the title is so long that one
    // of them has to be cut: enough for a SHA-256 hash, the longest value of a kind other than text.
    private const int GivenAtLeast = 64;

    private readonly JiraRaise raise;
    private readonly AtlassianSession session;
    private readonly TimeProvider clock;
    private readonly RunInputs inputs;

    /// <summary>Makes the step.</summary>
    /// <param name="id">The step's id in its runbook.</param>
    /// <param name="name">What it is called.</param>
    /// <param name="purpose">Why it is there.</param>
    /// <param name="raise">The project, the kind of issue, the title, labels, and the checks it tells of, which it waits for.</param>
    /// <param name="session">The Atlassian profile's session.</param>
    /// <param name="clock">The clock, for the day's date.</param>
    /// <param name="inputs">What its runbook asks for at Run, which goes in the summary; nothing when not given.</param>
    /// <exception cref="InputException">The project is not a key.</exception>
    public JiraIssueStep(string id, Phrase name, Phrase purpose, JiraRaise raise, AtlassianSession session, TimeProvider clock, RunInputs? inputs = null)
        : base(id, StepKind.Record, name, purpose, Ids(raise))
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(clock);
        this.raise = raise with { Project = JiraQueries.RequireProject(raise.Project) };
        this.session = session;
        this.clock = clock;
        this.inputs = inputs ?? RunInputs.None;
    }

    /// <summary>The project it raises the issue in.</summary>
    public string Project => raise.Project;

    /// <inheritdoc />
    public override bool Changes => true;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan =>
    [
        new(AtlassianTexts.StepSite.With(), session.Profile.Site.Host),
        new(AtlassianTexts.StepProject.With(), raise.Project),
        new(AtlassianTexts.StepAdds.With(), AtlassianTexts.StepAddsIssue.Format(new TextValue("type", raise.Type))),
    ];

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        cancellationToken.ThrowIfCancellationRequested();
        string day = clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        (string text, int findings, int ran) = JiraFindings.Of(raise.Title, day, raise.Checks, earlier);
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(raise.Project, raise.Type, SummaryFor(day), text, raise.Labels, cancellationToken).ConfigureAwait(false);
        JiraIssueChange row = plan.Rows[0];
        TextValue[] counts = [new("project", raise.Project), new("findings", findings), new("checks", ran)];
        if (row.State == PlannedState.AsAskedAlready)
        {
            return Outcome(AtlassianTexts.StepRaisedAlready.With([new("issue", row.Name), .. counts]), row.Name);
        }

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        return Ended(report.Rows[0].Outcome, counts, cancellationToken);
    }

    /// <summary>
    /// The summary for a day: the title, what the runbook was given at Run in brackets, and the day.
    /// One too long for Jira has what was given shortened, then the title too if it leaves too little
    /// room, each ending "...": the date, which tells one day's issue from another's, is always last.
    /// </summary>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <returns>The summary, as it is sent.</returns>
    internal string SummaryFor(string day)
    {
        string given = string.Join(", ", inputs.Asked.Select(input => inputs.Values.GetValueOrDefault(input.Name) ?? string.Empty).Where(value => value.Length > 0));
        string whole = JiraNewIssues.OneLine(Summary(raise.Title, given, day));
        if (whole.Length <= JiraNewIssues.LongestSummary)
        {
            return whole;
        }

        string title = JiraNewIssues.OneLine(raise.Title);
        string values = JiraNewIssues.OneLine(given);

        // The room the title and what was given share: all but what the summary's text adds to them
        // (the brackets when something was given, the comma and the date).
        int room = JiraNewIssues.LongestSummary - Summary(string.Empty, values, day).Length + values.Length;
        title = Shorten.To(title, room - Math.Min(values.Length, GivenAtLeast));
        return JiraNewIssues.Summary(Summary(title, Shorten.To(values, room - title.Length), day));
    }

    /// <summary>
    /// What the step gives once the change runner is done with the issue. What became of the issue
    /// decides, not the token: an issue that was raised stays raised, even when the run was cancelled
    /// while it was being sent, and its key is kept.
    /// </summary>
    /// <param name="outcome">What became of the issue.</param>
    /// <param name="counts">The project and the counts, for the summary.</param>
    /// <param name="cancellationToken">The run's token, for an issue the runner stopped before sending it.</param>
    /// <returns>The step's outcome, with the issue's key.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled before the issue was sent: nothing was.</exception>
    /// <exception cref="ApiException">The site refused the issue, or didn't give its key.</exception>
    internal StepOutcome Ended(ChangeOutcome outcome, TextValue[] counts, CancellationToken cancellationToken) => outcome switch
    {
        { Result: ChangeResult.Changed, ServiceStatus: { } key } => Outcome(AtlassianTexts.StepRaised.With([new("issue", key), .. counts]), key),
        { Result: ChangeResult.Stopped } => throw new OperationCanceledException(cancellationToken),
        _ => throw Refused(outcome.Problem),
    };

    // The summary as its text says, with what was given at Run when there is any.
    private static string Summary(string title, string given, string day) => given.Length == 0
        ? AtlassianTexts.RaiseSummary.Format(new TextValue("title", title), new TextValue("date", day))
        : AtlassianTexts.RaiseSummaryGiven.Format(new TextValue("title", title), new TextValue("given", given), new TextValue("date", day));

    private static string[] Ids(JiraRaise raise)
    {
        ArgumentNullException.ThrowIfNull(raise);
        return [.. raise.Checks.Select(check => check.Id)];
    }

    private StepOutcome Outcome(Phrase summary, string issue) => new(
        summary,
        [
            new StepFact(AtlassianTexts.StepIssue.With(), issue),
            new StepFact(AtlassianTexts.StepLink.With(), $"https://{session.Profile.Site.Host}/browse/{issue}"),
        ]);

    private ApiException Refused(Problem? problem)
    {
        string why = problem is null ? string.Empty : string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());
        return new ApiException(AtlassianTexts.StepRaiseRefused.With(new TextValue("project", raise.Project), new TextValue("problem", why)))
        {
            Api = JiraApi.Name,
            Status = problem?.Status,
            ServiceCode = problem?.ServiceCode,
            RequestId = problem?.RequestId,
        };
    }
}
