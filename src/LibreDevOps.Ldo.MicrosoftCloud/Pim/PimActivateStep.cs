using System.Globalization;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>The role a runbook step activates, found among the person's own by its name.</summary>
/// <param name="Area">Where the role is.</param>
/// <param name="Role">The role's name, matched without regard to case.</param>
/// <param name="Scope">The scope's name or place, when the name alone matches more than one role; else null.</param>
/// <param name="Reason">Why, as PIM records it.</param>
/// <param name="Duration">How long, as typed; null for the longest the role allows.</param>
public sealed record PimStepRole(PimArea Area, string Role, string? Scope, string Reason, string? Duration);

/// <summary>
/// A runbook step that activates one of the person's own roles, on the change rules: it reads
/// first, leaves a role that is active already alone, and sends the request once. A role the
/// person does not hold at all passes, needing a look, so a person with access of another kind
/// is not held up. A role that waits for approval, or cannot be activated, fails the step, so the
/// steps that need it wait.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps that must succeed first.</param>
/// <param name="role">The role.</param>
/// <param name="session">The profile's session.</param>
/// <param name="clock">Tells the time.</param>
public sealed class PimActivateStep(string id, Phrase name, Phrase purpose, IReadOnlyList<string> dependsOn, PimStepRole role, ProfileSession session, TimeProvider clock)
    : RunbookStep(id, StepKind.Elevate, name, purpose, dependsOn)
{
    /// <summary>The role the step activates.</summary>
    public PimStepRole Role { get; } = role;

    /// <inheritdoc />
    public override bool Changes => true;

    /// <inheritdoc />
    public override IReadOnlyList<StepFact> Plan => Facts();

    /// <inheritdoc />
    public override async Task<StepOutcome> RunAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        PimAsk ask = new(PimAction.Activate, [], Role.Reason, Role.Duration, null, null);
        if (AskRules.Check(ask with { Roles = [RoleKey.Of(Role.Area, "-", "/")] }, PimOptions.Default) is [{ } first, ..])
        {
            throw new InputException(CloudTexts.StepPimAsk.With(new TextValue("problem", first.Problem.Text)));
        }

        // The roles read to find this one are the ones the plan goes on: they are not read twice.
        (Standing? found, AreaRead read) = await FindAsync(cancellationToken).ConfigureAwait(false);
        if (found is not { } standing)
        {
            return new StepOutcome(CloudTexts.StepPimNotHeld.With(Named(Role.Role), new TextValue("area", Role.Area.ToString())), [], NeedsAttention: true);
        }

        Plan<PimChange> plan = await session.PimPlans.PlanAsync(ask with { Roles = [standing.Key] }, read, new Progress<PlanReadStep>(), cancellationToken).ConfigureAwait(false);
        PimChange change = plan.Rows[0];
        return change.State switch
        {
            PlannedState.AsAskedAlready => Already(standing),
            PlannedState.WillChange => await SendAsync(plan, change, cancellationToken).ConfigureAwait(false),
            PlannedState.LeftAlone => throw new AuthException(CloudTexts.StepPimWaits.With(Named(standing.Name)), CloudTexts.StepPimWaitsHint.With()),
            PlannedState.CannotPlan => throw Refused(standing.Name, change.Problem),
            _ => throw Refused(standing.Name, change.Problem),
        };
    }

    // The role, or null when the person holds no role of that name there at all.
    private async Task<(Standing? Standing, AreaRead Read)> FindAsync(CancellationToken cancellationToken)
    {
        AreaRead read = await session.Pim.ReadAreaAsync(Role.Area, cancellationToken).ConfigureAwait(false);
        if (read.Warning is { } warning)
        {
            throw new ApiException(CloudTexts.StepPimUnread.With(new TextValue("area", Role.Area.ToString()), new TextValue("problem", Shown(warning))))
            {
                Api = Role.Area.ToString(),
                Status = warning.Status,
                ServiceCode = warning.ServiceCode,
                RequestId = warning.RequestId,
            };
        }

        List<Standing> matches = [.. read.Roles.Where(Matches)];
        return matches switch
        {
            [Standing one] => (one, read),
            [] => (null, read),
            _ => throw new InputException(CloudTexts.StepPimSeveral.With(new TextValue("count", matches.Count), Named(Role.Role)), CloudTexts.StepPimSeveralHint.With()),
        };
    }

    private bool Matches(Standing standing) =>
        string.Equals(standing.Role, Role.Role, StringComparison.OrdinalIgnoreCase)
        && (Role.Scope is null
            || string.Equals(standing.Scope, Role.Scope, StringComparison.OrdinalIgnoreCase)
            || string.Equals(standing.Place, Role.Scope, StringComparison.OrdinalIgnoreCase));

    private async Task<StepOutcome> SendAsync(Plan<PimChange> plan, PimChange change, CancellationToken cancellationToken)
    {
        ChangeReport<PimChange> report = await ChangeRunner.RunAsync(plan.Confirm(clock), session.PimChanges, new Progress<ChangeProgress>(), cancellationToken).ConfigureAwait(false);
        ChangeOutcome outcome = report.Rows[0].Outcome;
        TimeSpan lasts = change.Duration ?? change.Longest ?? TimeSpan.Zero;
        return outcome.Result switch
        {
            ChangeResult.Changed => new StepOutcome(
                CloudTexts.StepPimActivated.With(Named(change.Name), new TextValue("lasts", Durations.Compact(lasts))),
                [new StepFact(CloudTexts.StepEnds.With(), Clock(clock.GetUtcNow() + lasts))]),
            ChangeResult.WaitingForApproval => throw new AuthException(CloudTexts.StepPimWaits.With(Named(change.Name)), CloudTexts.StepPimWaitsHint.With()),

            // The run was cancelled after the plan and before the send: nothing was sent.
            ChangeResult.Stopped => throw new OperationCanceledException(cancellationToken),
            ChangeResult.AcceptedAnswerUnread or ChangeResult.Failed or ChangeResult.NotAttempted => throw Refused(change.Name, outcome.Problem),
            _ => throw Refused(change.Name, outcome.Problem),
        };
    }

    private static StepOutcome Already(Standing standing) => new(
        CloudTexts.StepPimAlready.With(Named(standing.Name)),
        [new StepFact(CloudTexts.StepEnds.With(), standing.Active?.Ends is { } ends ? Clock(ends) : CloudTexts.StepNoEnd.With().ToString())]);

    // A role whose policy requires ticket information gets a hint of its own: the PIM page's asks
    // for a ticket number, which a runbook has nowhere to give.
    private static AuthException Refused(string role, Problem? problem) =>
        problem is not null && string.Equals(problem.Code, CloudTexts.PimPlanTicket.Id, StringComparison.Ordinal)
            ? new(CloudTexts.StepPimRefused.With(Named(role), new TextValue("problem", problem.Text)), CloudTexts.StepPimTicketHint.With())
            : new(CloudTexts.StepPimRefused.With(Named(role), new TextValue("problem", problem is null ? string.Empty : Shown(problem))));

    private List<StepFact> Facts()
    {
        List<StepFact> facts = [new(CloudTexts.StepRole.With(), Role.Role), new(CloudTexts.StepArea.With(), Role.Area.ToString())];
        if (Role.Scope is { } scope)
        {
            facts.Add(new(CloudTexts.StepScope.With(), scope));
        }

        facts.Add(new(CloudTexts.StepLasts.With(), Role.Duration ?? CloudTexts.StepLongest.With().ToString()));
        facts.Add(new(CloudTexts.StepReason.With(), Role.Reason));
        return facts;
    }

    private static TextValue Named(string role) => new("role", role);

    private static string Shown(Problem problem) => string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());

    private static string Clock(DateTimeOffset moment) => moment.UtcDateTime.ToString("HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
