using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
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
/// <param name="Ticket">The ticket number PIM records with the activation, for a role whose policy requires one; else null.</param>
/// <param name="TicketSystem">The system the ticket is in, such as Jira; null when not given.</param>
public sealed record PimStepRole(PimArea Area, string Role, string? Scope, string Reason, string? Duration, string? Ticket = null, string? TicketSystem = null);

/// <summary>
/// A runbook step that activates one of the person's own roles, on the change rules: it reads
/// first, leaves a role that is active already alone, and sends the request once. A role the
/// person does not hold at all passes, needing a look, so a person with access of another kind
/// is not held up. A role that waits for approval, or cannot be activated, fails the step, so the
/// steps that need it wait. An activation PIM took and is still provisioning is not asked for
/// again: the role is read again until it is active, a short while at most, and the step fails
/// while it is not.
/// </summary>
/// <param name="id">A short fixed name, unique in its runbook.</param>
/// <param name="name">The step's name, as a person reads it.</param>
/// <param name="purpose">What the step is for.</param>
/// <param name="dependsOn">The ids of the steps that must succeed first.</param>
/// <param name="role">The role.</param>
/// <param name="session">The profile's session.</param>
/// <param name="clock">Tells the time, and the zone the end of an activation is shown in.</param>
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
        (Standing? found, Plan<PimChange>? plan) = await PlanAsync(cancellationToken).ConfigureAwait(false);
        if (found is not { } standing || plan is null)
        {
            return NotHeld();
        }

        PimChange change = plan.Rows[0];
        return change.State switch
        {
            PlannedState.AsAskedAlready => Already(standing),
            PlannedState.WillChange => await SendAsync(plan, change, cancellationToken).ConfigureAwait(false),
            PlannedState.LeftAlone when change.Why == LeftAloneWhy.ActivationInProgress => await UntilActiveAsync(null, standing.InProgress, cancellationToken).ConfigureAwait(false),
            PlannedState.LeftAlone => throw Waits(standing.Name),
            PlannedState.CannotPlan => throw Refused(standing.Name, change.Problem),
            _ => throw Refused(standing.Name, change.Problem),
        };
    }

    /// <summary>
    /// Makes the reads a run makes and the same plan, and sends nothing: what a run would send for the
    /// role (its duration, reason and ticket as planned, what Microsoft will check, and the request
    /// itself, its start set when sent), or that it is active already or being activated. Where a run
    /// would fail before it sends, the preview fails the same way: the role isn't found once, its
    /// policy refuses the request, or an earlier request waits for approval.
    /// </summary>
    /// <param name="earlier">What each step this one depends on gave in the preview, by its id.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    /// <returns>The plan, as an outcome that sent nothing.</returns>
    public override async Task<StepOutcome> PreviewAsync(IReadOnlyDictionary<string, StepOutcome> earlier, CancellationToken cancellationToken)
    {
        (Standing? found, Plan<PimChange>? plan) = await PlanAsync(cancellationToken).ConfigureAwait(false);
        if (found is not { } standing || plan is null)
        {
            return NotHeld() with { Planned = true };
        }

        PimChange change = plan.Rows[0];
        return change.State switch
        {
            PlannedState.AsAskedAlready => Already(standing) with { Planned = true },
            PlannedState.WillChange => Would(change),

            // A run reads the role again until the activation is through; a preview says so and waits for nothing.
            PlannedState.LeftAlone when change.Why == LeftAloneWhy.ActivationInProgress =>
                new StepOutcome(CloudTexts.StepPimPreviewInProgress.With(Named(standing.Name)), [], NeedsAttention: true) { Planned = true },
            PlannedState.LeftAlone => throw new AuthException(CloudTexts.StepPimWaits.With(Named(standing.Name)), CloudTexts.StepPimPreviewWaitsHint.With()),
            PlannedState.CannotPlan => throw Refused(standing.Name, change.Problem),
            _ => throw Refused(standing.Name, change.Problem),
        };
    }

    // What a run and a preview both do before anything is sent: the ask checked, the person's roles in
    // the area read, and the plan for the one role made on that read. The role, and its plan, are null
    // when the person holds no role of that name there at all.
    private async Task<(Standing? Standing, Plan<PimChange>? Plan)> PlanAsync(CancellationToken cancellationToken)
    {
        PimAsk ask = new(PimAction.Activate, [], Role.Reason, Role.Duration, Role.Ticket, Role.TicketSystem);
        if (AskRules.Check(ask with { Roles = [RoleKey.Of(Role.Area, "-", "/")] }, session.PimPlans.Options) is [{ } first, ..])
        {
            throw new InputException(CloudTexts.StepPimAsk.With(new TextValue("problem", first.Problem.Text)));
        }

        // The roles read to find this one are the ones the plan goes on: they are not read twice.
        (Standing? found, AreaRead read) = await FindAsync(cancellationToken).ConfigureAwait(false);
        if (found is not { } standing)
        {
            return (null, null);
        }

        Plan<PimChange> plan = await session.PimPlans.PlanAsync(ask with { Roles = [standing.Key] }, read, new Progress<PlanReadStep>(), cancellationToken).ConfigureAwait(false);
        return (standing, plan);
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
            // PIM took it and is still provisioning it: the steps after this one need it active.
            ChangeResult.Changed when PimRequest.IsUnderWay(outcome.ServiceStatus) => await UntilActiveAsync(lasts, null, cancellationToken).ConfigureAwait(false),
            ChangeResult.Changed => Activated(change.Name, lasts, clock.GetUtcNow() + lasts),
            ChangeResult.WaitingForApproval => throw Waits(change.Name),

            // The run was cancelled after the plan and before the send: nothing was sent.
            ChangeResult.Stopped => throw new OperationCanceledException(cancellationToken),
            ChangeResult.AcceptedAnswerUnread or ChangeResult.Failed or ChangeResult.NotAttempted => throw Refused(change.Name, outcome.Problem),
            _ => throw Refused(change.Name, outcome.Problem),
        };
    }

    // An activation PIM took is provisioned in a few seconds as a rule: the role is read again, twice
    // at most, and nothing is sent. Active, the step succeeds; still in progress, it fails, so the
    // steps that need the role wait, and a re-run finds the activation and sends nothing either.
    // Lasts is how long this step asked for, and null when the activation was in progress already;
    // known is that activation, which may end without the role becoming active.
    private async Task<StepOutcome> UntilActiveAsync(TimeSpan? lasts, PimRequest? known, CancellationToken cancellationToken)
    {
        PimOptions options = session.PimPlans.Options;
        string name = Role.Role;
        foreach (TimeSpan wait in new[] { options.FirstReRead, options.SecondReRead })
        {
            await Task.Delay(wait, clock, cancellationToken).ConfigureAwait(false);
            (Standing? found, AreaRead read) = await FindAsync(cancellationToken).ConfigureAwait(false);
            if (found is null)
            {
                continue;
            }

            name = found.Name;
            if (found.Active is { } active)
            {
                return lasts is { } span ? Activated(found.Name, span, active.Ends) : Already(found);
            }

            if (found.Waiting is not null)
            {
                throw Waits(found.Name);
            }

            // The activation found in progress ended without the role becoming active: denied, failed or cancelled.
            if (known is not null
                && read.Requests.FirstOrDefault(request => string.Equals(request.Id, known.Id, StringComparison.OrdinalIgnoreCase)) is { } now
                && Ended(now.Status))
            {
                throw Refused(found.Name, Problem.Of(CloudTexts.PimSentCameBack.With(new TextValue("name", found.Name), new TextValue("status", now.Status)), null, ProblemKind.Refused));
            }
        }

        throw new AuthException(CloudTexts.StepPimInProgress.With(Named(name)), CloudTexts.StepPimInProgressHint.With());
    }

    private static bool Ended(string status) =>
        status.Length > 0 && !PimRequest.IsUnderWay(status) && !string.Equals(status, "Provisioned", StringComparison.OrdinalIgnoreCase);

    private StepOutcome Activated(string role, TimeSpan lasts, DateTimeOffset? ends) => new(
        CloudTexts.StepPimActivated.With(Named(role), new TextValue("lasts", Durations.Compact(lasts))),
        [new StepFact(CloudTexts.StepEnds.With(), ends is { } end ? When(end) : CloudTexts.StepNoEnd.With().ToString())]);

    private StepOutcome Already(Standing standing) => new(
        CloudTexts.StepPimAlready.With(Named(standing.Name)),
        [new StepFact(CloudTexts.StepEnds.With(), standing.Active?.Ends is { } ends ? When(ends) : CloudTexts.StepNoEnd.With().ToString())]);

    private StepOutcome NotHeld() =>
        new(CloudTexts.StepPimNotHeld.With(Named(Role.Role), new TextValue("area", Role.Area.ToString())), [], NeedsAttention: true);

    // What a run would send for a role it would activate, from the plan: its duration (the maximum
    // when none was given), reason and ticket, what Microsoft will check that the app cannot, and the
    // request as the planner builds it. A role that requires approval is a warning: a run stops here.
    private StepOutcome Would(PimChange change)
    {
        string lasts = Durations.Compact(change.Duration ?? change.Longest ?? TimeSpan.Zero);
        List<StepFact> facts = [new(CloudTexts.StepLasts.With(), lasts), new(CloudTexts.StepReason.With(), change.Reason)];
        if (change.Ticket is { } ticket)
        {
            facts.Add(new(CloudTexts.StepTicket.With(), ticket));
        }

        if (change.TicketSystem is { } system)
        {
            facts.Add(new(CloudTexts.StepTicketSystem.With(), system));
        }

        facts.AddRange(change.Notes.Select(note => new StepFact(CloudTexts.StepPimNote.With(), note)));
        TextEntry said = change.RequiresApproval ? CloudTexts.StepPimWouldRequest : CloudTexts.StepPimWould;
        return new StepOutcome(said.With(Named(change.Name), new TextValue("lasts", lasts)), facts, NeedsAttention: change.RequiresApproval)
        {
            Planned = true,
            Draft = new StepDraft(CloudTexts.StepPimRequest.With(), Request(session.PimPlans.Preview(change))),
        };
    }

    // A request as it would go: its method and address, then its body laid out a field to a line. Its
    // values are the ones sent, written as they read: the wire's escapes (a reason's apostrophe as
    // \u0027) are for a web page, and this is shown in the app and a report's block of code, never in one.
    // Its lines end as the first line does on every system: Windows' own ending would split it unevenly.
    private static string Request(RequestPreview request)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (JsonDocument body = JsonDocument.Parse(request.Json))
        using (Utf8JsonWriter json = new(buffer, new JsonWriterOptions { Indented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            body.WriteTo(json);
        }

        return $"{request.Method} {request.Url.AbsoluteUri}\n{Encoding.UTF8.GetString(buffer.WrittenSpan)}";
    }

    private static AuthException Waits(string role) => new(CloudTexts.StepPimWaits.With(Named(role)), CloudTexts.StepPimWaitsHint.With());

    // A role whose policy requires ticket information gets a hint of its own: the step's file is
    // where its ticket number goes.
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
        if (AskRules.Clean(Role.Ticket) is { } ticket)
        {
            facts.Add(new(CloudTexts.StepTicket.With(), ticket));
        }

        if (AskRules.Clean(Role.TicketSystem) is { } system)
        {
            facts.Add(new(CloudTexts.StepTicketSystem.With(), system));
        }

        return facts;
    }

    private static TextValue Named(string role) => new("role", role);

    private static string Shown(Problem problem) => string.Join(' ', new[] { problem.Text, problem.Hint }.OfType<string>());

    // As the pages show a time: in the zone chosen in Settings, named, so a report read elsewhere
    // is not wrong, and with its date when that is not today's.
    private string When(DateTimeOffset moment)
    {
        TimeZoneInfo zone = clock.LocalTimeZone;
        DateTimeOffset shown = TimeZoneInfo.ConvertTime(moment, zone);
        DateTimeOffset today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
        string time = shown.ToString(shown.Date == today.Date ? "HH:mm" : "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        TimeSpan offset = shown.Offset;
        return offset == TimeSpan.Zero
            ? time + " UTC"
            : string.Create(CultureInfo.InvariantCulture, $"{time} UTC{(offset < TimeSpan.Zero ? '-' : '+')}{offset:hh\\:mm}");
    }
}
