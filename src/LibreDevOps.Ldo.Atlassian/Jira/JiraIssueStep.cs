using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// A runbook's issue: the person's own summary and description, and what its checks found, raised
/// as a new issue in a project, once a day or only while none is open. Its summary tells one run's
/// issue from another's (what the runbook was given at Run, and the day), so running it again finds
/// the issue it raised and raises nothing; a run for another device raises another. To raise one
/// only when something was found, give it only_if. With the check results it runs once any check
/// succeeded, and a check that failed has a line saying so and why; with only the person's own text
/// it waits for every check, as any step does.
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
    /// <param name="clock">The clock, for the day's date in its time zone: the app's gives the one chosen in Settings.</param>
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
    public override bool Records => raise.Results;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan
    {
        get
        {
            // What will be on the ticket, as written: placeholders stay as they are until the run.
            TextValue type = new("type", raise.Type);
            List<StepFact> facts =
            [
                new(AtlassianTexts.StepSite.With(), session.Profile.Site.Host),
                new(AtlassianTexts.StepProject.With(), raise.Project),
                new(AtlassianTexts.StepAdds.With(), (raise.Results ? AtlassianTexts.StepAddsIssue : AtlassianTexts.StepAddsIssueOnly).Format(type)),
                new(AtlassianTexts.StepSummary.With(), raise.Summary is { } written && !string.IsNullOrWhiteSpace(written) ? JiraNewIssues.OneLine(written) : raise.Title),
            ];
            if (raise.Priority is { } priority)
            {
                facts.Add(new(AtlassianTexts.StepPriority.With(), priority));
            }

            if (raise.Assignee is { } assignee)
            {
                string who = assignee switch
                {
                    JiraNewIssue.Myself => AtlassianTexts.StepAssigneeMe.Format(),
                    JiraNewIssue.Nobody => AtlassianTexts.StepAssigneeNobody.Format(),
                    _ => raise.AssigneeName is { Length: > 0 } name ? name : assignee,
                };
                facts.Add(new(AtlassianTexts.StepAssignee.With(), who));
            }

            facts.Add(new(AtlassianTexts.StepLabels.With(), string.Join(' ', [JiraNewIssues.Label, .. raise.Labels.Where(label => label != JiraNewIssues.Label).Distinct(StringComparer.Ordinal)])));
            facts.Add(new(AtlassianTexts.StepCreated.With(), (raise.Once == JiraOnce.WhileOpen ? AtlassianTexts.StepOnceWhileOpen : AtlassianTexts.StepOncePerDay).Format()));
            return facts;
        }
    }

    /// <inheritdoc />
    public override Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        RaiseAsync(JiraFindings.Succeeded(earlier), cancellationToken);

    /// <inheritdoc />
    public override Task<StepOutcome> RecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        RaiseAsync(JiraSaid.Ended(waited), cancellationToken);

    /// <summary>
    /// Reads what a run reads (the project's kinds of issue, the create screen, the issues it raised,
    /// and who "me" is when the issue is given to them) and creates nothing: the outcome says what a
    /// run would create, with its fields, and its draft is the description as it would be sent; or the
    /// issue its once rule would leave alone.
    /// </summary>
    /// <param name="earlier">What each check gave in the preview, by its id.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>What a run would do, as an outcome that sent nothing.</returns>
    public override Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken) =>
        PreviewRaiseAsync(JiraFindings.Succeeded(earlier), cancellationToken);

    /// <summary>As <see cref="PreviewAsync" />, told what became of each check in the preview, as <see cref="RecordAsync" /> is.</summary>
    /// <param name="waited">What became of each check, in order.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>What a run would do, as an outcome that sent nothing.</returns>
    public override Task<StepOutcome> PreviewRecordAsync(IReadOnlyList<StepReport> waited, CancellationToken cancellationToken) =>
        PreviewRaiseAsync(JiraSaid.Ended(waited), cancellationToken);

    /// <summary>
    /// A new issue's summary, as it is sent:
    /// <list type="number">
    /// <item>the summary as written with its placeholders filled, or the runbook's name;</item>
    /// <item>when the runbook has inputs and the written summary names none of them, what was given at Run in brackets;</item>
    /// <item>once a day, the day at the end, unless the written summary has <c>{date}</c> itself;</item>
    /// <item>one line, cut to Jira's 255. The day and what was given tell one issue from another, so they are what is kept:
    /// what was given keeps at least 64 characters of each, and the day is never cut.</item>
    /// </list>
    /// The builder shows it with each input as its placeholder; a run, with what it was given.
    /// </summary>
    /// <param name="title">The runbook's name: the summary when none is written. It is never read for placeholders.</param>
    /// <param name="written">The summary as written, or null or blank for the runbook's name.</param>
    /// <param name="inputs">The names of what the runbook asks for at Run, in order.</param>
    /// <param name="values">What fills each placeholder, by name (<see cref="RunText.Values(string, string, RunInputs)" />), each input's among them.</param>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <param name="once">When the issue is created: once a day puts the day in the summary.</param>
    /// <returns>The summary.</returns>
    public static string SummaryOf(string title, string? written, IReadOnlyList<string> inputs, IReadOnlyDictionary<string, string> values, string day, JiraOnce once)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(day);
        string? own = string.IsNullOrWhiteSpace(written) ? null : written;
        IReadOnlyList<string> named = own is null ? [] : RunText.Names(own);
        bool namesInput = named.Any(name => inputs.Contains(name, StringComparer.Ordinal));
        string given = namesInput ? string.Empty : string.Join(", ", inputs.Select(input => values.GetValueOrDefault(input) ?? string.Empty).Where(value => value.Length > 0));

        // {date} written in the summary puts the day where the person wants it; an input named date is not the day.
        bool dated = once == JiraOnce.PerDay && !(named.Contains(RunText.DateName, StringComparer.Ordinal) && !inputs.Contains(RunText.DateName, StringComparer.Ordinal));
        string whole = JiraNewIssues.OneLine(Summary(own is null ? title : RunText.Fill(own, values), given, day, dated));
        if (whole.Length <= JiraNewIssues.LongestSummary)
        {
            return whole;
        }

        if (own is null || !namesInput)
        {
            string head = JiraNewIssues.OneLine(own is null ? title : RunText.Fill(own, values));
            string shown = JiraNewIssues.OneLine(given);

            // The room the head and what was given share: all but what the summary's text adds to
            // them (the brackets when something was given, the comma and the date).
            int room = JiraNewIssues.LongestSummary - Summary(string.Empty, shown, day, dated).Length + shown.Length;
            head = Shorten.To(head, room - Math.Min(shown.Length, GivenAtLeast));
            return JiraNewIssues.Summary(Summary(head, Shorten.To(shown, room - head.Length), day, dated));
        }

        // The summary names what was given: each value is cut to the same length, no shorter than
        // the least kept, as long as it can be with the day still in; past that the end is cut.
        int space = JiraNewIssues.LongestSummary - Summary(string.Empty, string.Empty, day, dated).Length;
        int longest = named.Where(values.ContainsKey).Select(name => JiraNewIssues.OneLine(values[name]).Length).DefaultIfEmpty(0).Max();
        int low = GivenAtLeast;
        int high = Math.Max(longest, GivenAtLeast);
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (Filled(own, values, named, middle, inputs).Length <= space)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return JiraNewIssues.Summary(Summary(Shorten.To(Filled(own, values, named, low, inputs), space), string.Empty, day, dated));
    }

    /// <summary>
    /// The summary for a day, as it is sent (<see cref="SummaryOf" />), with what the run was given:
    /// but a note, several lines of the person's own words, which goes in the description, never in
    /// the summary nor among what was given.
    /// </summary>
    /// <param name="day">The day, as yyyy-MM-dd.</param>
    /// <returns>The summary, as it is sent.</returns>
    internal string SummaryFor(string day) =>
        SummaryOf(raise.Title, raise.Summary, [.. inputs.Asked.Where(input => input.Kind != RunInputKind.Note).Select(input => input.Name)], RunText.Values(raise.Title, day, inputs, notes: false), day, raise.Once);

    /// <summary>
    /// What the step gives once the change runner is done with the issue. What became of the issue
    /// decides, not the token: an issue that was raised stays raised, even when the run was cancelled
    /// while it was being sent, and its key is kept.
    /// </summary>
    /// <param name="outcome">What became of the issue.</param>
    /// <param name="said">What the summary says: the counts, and how many checks didn't succeed.</param>
    /// <param name="cancellationToken">The run's token, for an issue the runner stopped before sending it.</param>
    /// <returns>The step's outcome, with the issue's key: a warning when a check it records didn't succeed, or when Jira took the issue but its key couldn't be read.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled before the issue was sent: nothing was.</exception>
    /// <exception cref="ApiException">The site refused the issue.</exception>
    internal StepOutcome Ended(ChangeOutcome outcome, JiraSaid said, CancellationToken cancellationToken) => outcome switch
    {
        { Result: ChangeResult.Changed, ServiceStatus: { } key } => Outcome(said.Of(AtlassianTexts.StepRaised, AtlassianTexts.StepRaisedOnly, new("issue", key), new("project", raise.Project)), key, said.Missing > 0),

        // Jira took the issue, but its key couldn't be read from the answer: the issue is there, so
        // the step is not failed, which would invite a second; its warning says to find it first.
        { Result: ChangeResult.Changed or ChangeResult.AcceptedAnswerUnread } => new StepOutcome(said.Of(AtlassianTexts.StepRaisedUnread, AtlassianTexts.StepRaisedUnreadOnly, new TextValue("project", raise.Project)), [], NeedsAttention: true),
        { Result: ChangeResult.Stopped } => throw new OperationCanceledException(cancellationToken),
        _ => throw Refused(outcome.Problem),
    };

    private async Task<StepOutcome> RaiseAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        (Plan<JiraIssueChange> plan, JiraSaid said) = await PlanAsync(ended, cancellationToken).ConfigureAwait(false);
        JiraIssueChange row = plan.Rows[0];
        if (row.State == PlannedState.AsAskedAlready)
        {
            return Already(row, said);
        }

        ChangeReport<JiraIssueChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.NewIssues, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        return Ended(report.Rows[0].Outcome, said, cancellationToken);
    }

    // A preview reads and plans as a run does, and sends nothing: the issue a run would create, each
    // field as it would be sent, and its description as the draft; or the issue the once rule leaves alone.
    private async Task<StepOutcome> PreviewRaiseAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        (Plan<JiraIssueChange> plan, JiraSaid said) = await PlanAsync(ended, cancellationToken).ConfigureAwait(false);
        JiraIssueChange row = plan.Rows[0];
        if (row.State == PlannedState.AsAskedAlready)
        {
            return Already(row, said) with { Planned = true };
        }

        List<StepFact> facts =
        [
            new(AtlassianTexts.StepProject.With(), row.Project),
            new(AtlassianTexts.StepIssueType.With(), row.Type.Name),
            new(AtlassianTexts.StepSummary.With(), row.Summary),
        ];
        if (row.Priority is { } priority)
        {
            facts.Add(new(AtlassianTexts.StepPriority.With(), priority.Name));
        }

        if (row.Assignee is { } assignee)
        {
            facts.Add(new(AtlassianTexts.StepAssignee.With(), assignee.IsNobody ? AtlassianTexts.StepAssigneeNobody.Format() : assignee.Name ?? assignee.AccountId));
        }

        facts.Add(new(AtlassianTexts.StepLabels.With(), string.Join(' ', row.Labels)));
        return new StepOutcome(said.Of(AtlassianTexts.StepPreviewRaise, AtlassianTexts.StepPreviewRaiseOnly, new TextValue("project", row.Project)), facts, NeedsAttention: said.Missing > 0)
        {
            Planned = true,
            Draft = row.Body.Blocks.Count == 0 ? null : new StepDraft(AtlassianTexts.StepIssueDescription.With(), JiraDrafts.Text(row.Body)),
        };
    }

    // What a run and a preview read before anything is sent: the description for what became of the
    // checks, then the plan, which reads the project, its create screen and the issues raised already.
    private async Task<(Plan<JiraIssueChange> Plan, JiraSaid Said)> PlanAsync(IReadOnlyDictionary<string, StepReport> ended, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string day = JiraWriting.Today(clock);
        string own = raise.Description is { } description ? RunText.Fill(description, RunText.Values(raise.Title, day, inputs)) : string.Empty;
        (AdfDocument laidOut, int findings, int ran) = JiraWriting.Compose(own, raise.Results, raise.Title, day, raise.Checks, ended);
        JiraNewIssue asked = new(raise.Project, raise.Type, SummaryFor(day), laidOut.Text, raise.Labels)
        {
            Priority = raise.Priority,
            Assignee = raise.Assignee,
            AssigneeName = raise.AssigneeName,
            Once = raise.Once,
            Description = laidOut,
        };
        Plan<JiraIssueChange> plan = await session.NewIssues.PlanAsync(asked, cancellationToken).ConfigureAwait(false);
        return (plan, new JiraSaid(raise.Results, raise.Checks, ended, findings, ran));
    }

    // The issue the once rule leaves alone: raised today already, or still open.
    private StepOutcome Already(JiraIssueChange row, JiraSaid said)
    {
        (TextEntry counted, TextEntry plain) = raise.Once == JiraOnce.WhileOpen
            ? (AtlassianTexts.StepRaisedOpen, AtlassianTexts.StepRaisedOpenOnly)
            : (AtlassianTexts.StepRaisedAlready, AtlassianTexts.StepRaisedAlreadyOnly);
        return Outcome(said.Of(counted, plain, new("issue", row.Name), new("project", raise.Project)), row.Name, said.Missing > 0);
    }

    // The summary as its text says, with what was given at Run when there is any, and the day when dated.
    private static string Summary(string title, string given, string day, bool dated) => (given.Length > 0, dated) switch
    {
        (false, true) => AtlassianTexts.RaiseSummary.Format(new TextValue("title", title), new TextValue("date", day)),
        (true, true) => AtlassianTexts.RaiseSummaryGiven.Format(new TextValue("title", title), new TextValue("given", given), new TextValue("date", day)),
        (true, false) => AtlassianTexts.RaiseSummaryWith.Format(new TextValue("title", title), new TextValue("given", given)),
        (false, false) => title,
    };

    // The written summary filled, each value but the day cut to at most so many characters.
    private static string Filled(string written, IReadOnlyDictionary<string, string> values, IReadOnlyList<string> named, int most, IReadOnlyList<string> inputs)
    {
        Dictionary<string, string> cut = new(values, StringComparer.Ordinal);
        foreach (string name in named.Where(values.ContainsKey))
        {
            bool day = name == RunText.DateName && !inputs.Contains(name, StringComparer.Ordinal);
            cut[name] = day ? values[name] : Shorten.To(JiraNewIssues.OneLine(values[name]), most);
        }

        return JiraNewIssues.OneLine(RunText.Fill(written, cut));
    }

    private static string[] Ids(JiraRaise raise)
    {
        ArgumentNullException.ThrowIfNull(raise);
        return [.. raise.Checks.Select(check => check.Id)];
    }

    private StepOutcome Outcome(Phrase summary, string issue, bool warns) => new(
        summary,
        [
            new StepFact(AtlassianTexts.StepIssue.With(), issue),
            .. IssuePages.LinkFact(session.Profile.Site, issue),
        ],
        NeedsAttention: warns);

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
