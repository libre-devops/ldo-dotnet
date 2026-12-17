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
        (string text, int findings) = JiraFindings.Of(raise.Title, day, raise.Checks, earlier);
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(raise.Project, raise.Type, SummaryFor(day), text, raise.Labels, cancellationToken).ConfigureAwait(false);
        JiraIssueChange row = plan.Rows[0];
        TextValue[] counts = [new("project", raise.Project), new("findings", findings), new("checks", raise.Checks.Count)];
        if (row.State == PlannedState.AsAskedAlready)
        {
            return Outcome(AtlassianTexts.StepRaisedAlready.With([new("issue", row.Name), .. counts]), row.Name);
        }

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        ChangeOutcome outcome = report.Rows[0].Outcome;
        cancellationToken.ThrowIfCancellationRequested();
        return outcome.Result == ChangeResult.Changed && outcome.ServiceStatus is { } key
            ? Outcome(AtlassianTexts.StepRaised.With([new("issue", key), .. counts]), key)
            : throw Refused(outcome.Problem);
    }

    /// <summary>The summary for a day: the title, what the runbook was given at Run in brackets, and the day.</summary>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <returns>The summary, as it is sent.</returns>
    internal string SummaryFor(string day)
    {
        string[] given = [.. inputs.Asked.Select(input => inputs.Values.GetValueOrDefault(input.Name) ?? string.Empty).Where(value => value.Length > 0)];
        TextValue title = new("title", raise.Title);
        TextValue date = new("date", day);
        return JiraNewIssues.Summary(given.Length == 0
            ? AtlassianTexts.RaiseSummary.Format(title, date)
            : AtlassianTexts.RaiseSummaryGiven.Format(title, new TextValue("given", string.Join(", ", given)), date));
    }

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
