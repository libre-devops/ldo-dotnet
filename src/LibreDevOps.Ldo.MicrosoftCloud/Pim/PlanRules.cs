using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Decides what to do for one role, from how it stands, what is asked and its settings. Pure: everything was read first.</summary>
internal static class PlanRules
{
    public static PimChange Plan(PimAsk ask, Standing role, string principalId, SettingsRead? settings, DateTimeOffset now, PimOptions options)
    {
        PimChange start = new()
        {
            Key = role.Key.ToString(),
            Name = role.Name,
            State = PlannedState.WillChange,
            Role = role.Key,
            Action = ask.Action,
            Reason = ask.Action == PimAction.Activate ? ask.Reason.Trim() : string.Empty,
            PrincipalId = principalId,
            Standing = role,
        };
        return ask.Action == PimAction.Activate ? Activation(ask, start, settings) : Deactivation(start, now, options);
    }

    /// <summary>A row for a role that could not be found or read: it blocks the plan until it is left out.</summary>
    public static PimChange CannotPlan(PimAsk ask, RoleKey key, string name, Standing? role, Problem problem) => new()
    {
        Key = key.ToString(),
        Name = name,
        State = PlannedState.CannotPlan,
        Problem = problem,
        Role = key,
        Action = ask.Action,
        Reason = ask.Reason.Trim(),
        PrincipalId = string.Empty,
        Standing = role,
    };

    private static PimChange Activation(PimAsk ask, PimChange start, SettingsRead? read)
    {
        Standing role = start.Standing!;
        if (role.Active is not null)
        {
            return start with { State = PlannedState.AsAskedAlready };
        }

        if (role.Waiting is not null)
        {
            return start with { State = PlannedState.LeftAlone, Why = LeftAloneWhy.WaitingForApproval };
        }

        if (read?.Settings is not { } settings)
        {
            return Cannot(start, read?.Problem ?? throw new ArgumentException("An activation is planned with the role's settings read.", nameof(read)));
        }

        TextValue name = new("name", role.Name);
        TimeSpan? asked = string.IsNullOrWhiteSpace(ask.Duration) ? null : Durations.Parse(ask.Duration);
        TimeSpan? longest = settings.Longest;
        Problem? problem = (asked, longest) switch
        {
            (_, { } zero) when zero <= TimeSpan.Zero => Problem.Of(CloudTexts.PimPlanZeroLongest.With(name), null, ProblemKind.Input),
            (null, null) => Problem.Of(CloudTexts.PimPlanNoLongest.With(name), CloudTexts.PimPlanNoLongestHint.With(), ProblemKind.Input),
            ({ } wanted, { } most) when wanted > most => Problem.Of(CloudTexts.PimPlanTooLong.With(name, new TextValue("longest", Durations.Largest(most))), CloudTexts.PimPlanTooLongHint.With(), ProblemKind.Input),
            _ when settings.RequiresTicket && AskRules.Clean(ask.Ticket) is null => Problem.Of(CloudTexts.PimPlanTicket.With(name), CloudTexts.PimPlanTicketHint.With(), ProblemKind.Input),
            _ => null,
        };
        if (problem is not null)
        {
            return Cannot(start, problem) with { Longest = longest };
        }

        PimChange planned = start with
        {
            Duration = asked ?? longest,
            Longest = longest,
            DurationWasChosen = asked is not null,
            Ticket = AskRules.Clean(ask.Ticket),
            TicketSystem = AskRules.Clean(ask.TicketSystem),
            Notes = Notes(role.Name, settings),
        };
        return Linked(planned);
    }

    private static PimChange Deactivation(PimChange start, DateTimeOffset now, PimOptions options)
    {
        PimAssignment? active = start.Standing!.Active;
        if (active is null)
        {
            return start with { State = PlannedState.AsAskedAlready };
        }

        if (!active.Activated)
        {
            return start with { State = PlannedState.LeftAlone, Why = LeftAloneWhy.AssignedOutright };
        }

        // Microsoft refuses a deactivation in a role's first five minutes; a start not yet come is too soon as well.
        if (active.Starts is { } began && now - began < options.DeactivateNotBefore)
        {
            return start with { State = PlannedState.LeftAlone, Why = LeftAloneWhy.ActivatedTooRecently };
        }

        return Linked(start);
    }

    // An Azure request names the eligibility it comes from, as a GUID.
    private static PimChange Linked(PimChange planned)
    {
        if (planned.Role.Area != PimArea.Azure)
        {
            return planned;
        }

        Standing role = planned.Standing!;
        string schedule = Either(role.Eligible?.EligibilityScheduleId, role.Active?.LinkedEligibilityScheduleId).Trim().TrimEnd('/');
        string last = schedule[(schedule.LastIndexOf('/') + 1)..];
        return Guids.IsGuid(last)
            ? planned with { LinkedEligibilityId = Guids.Require(last, "an eligibility's id") }
            : Cannot(planned, Problem.Of(CloudTexts.PimPlanNoEligibility.With(new TextValue("name", role.Name)), null, ProblemKind.Other));
    }

    private static List<string> Notes(string name, PimSettings settings)
    {
        TextValue role = new("name", name);
        List<string> notes = [];
        if (settings.RequiresApproval)
        {
            notes.Add((settings.Approvers.Count > 0
                ? CloudTexts.PimNoteApprovalBy.With(role, new TextValue("approvers", string.Join(", ", settings.Approvers)))
                : CloudTexts.PimNoteApproval.With(role)).ToString());
        }

        if (settings.RequiresMfa)
        {
            notes.Add(CloudTexts.PimNoteMfa.With(role).ToString());
        }

        if (settings.AuthenticationContext.Length > 0)
        {
            notes.Add(CloudTexts.PimNoteContext.With(role, new TextValue("claim", settings.AuthenticationContext)).ToString());
        }

        return notes;
    }

    private static PimChange Cannot(PimChange planned, Problem problem) => planned with { State = PlannedState.CannotPlan, Problem = problem };

    private static string Either(string? first, string? second) => !string.IsNullOrWhiteSpace(first) ? first : second ?? string.Empty;
}
