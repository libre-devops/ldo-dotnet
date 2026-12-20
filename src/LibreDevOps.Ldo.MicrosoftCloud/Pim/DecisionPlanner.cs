using System.Diagnostics;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Plans decisions on requests waiting on the person: reads each request's approval, finds the
/// step assigned to them, and decides each row. Nothing is sent. A request whose approval cannot
/// be read is a row that blocks the plan until it is left out.
/// </summary>
public sealed class DecisionPlanner
{
    /// <summary>The longest reason taken.</summary>
    public const int MostReason = 500;

    private readonly ApprovalSteps steps;
    private readonly TimeProvider clock;
    private readonly SignInMethod signIn;

    internal DecisionPlanner(ApprovalSteps steps, TimeProvider clock, SignInMethod signIn = SignInMethod.AzureCli)
    {
        this.steps = steps;
        this.clock = clock;
        this.signIn = signIn;
    }

    /// <summary>What is wrong with a reason, or null when it can be used.</summary>
    /// <param name="reason">The reason as typed.</param>
    /// <returns>The problem, or null.</returns>
    public static Phrase? ReasonProblem(string? reason)
    {
        string text = reason?.Trim() ?? string.Empty;
        return text.Length switch
        {
            0 => CloudTexts.DecisionReasonMissing.With(),
            > MostReason => CloudTexts.DecisionReasonTooLong.With(new TextValue("most", MostReason)),
            _ => null,
        };
    }

    /// <summary>Reads each request's approval and plans the decision on it, one row a request.</summary>
    /// <param name="requests">The requests, as read on the approvals page.</param>
    /// <param name="decision">Approve or deny.</param>
    /// <param name="reason">The reason PIM records. It must pass <see cref="ReasonProblem" /> first.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentException">The reason has a problem the form should have shown.</exception>
    public async Task<Plan<DecisionChange>> PlanAsync(IReadOnlyList<PimRequest> requests, PimDecision decision, string reason, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (ReasonProblem(reason) is not null)
        {
            throw new ArgumentException("Check the reason with ReasonProblem before planning.", nameof(reason));
        }

        List<DecisionChange> rows = [];
        foreach (PimRequest request in requests.DistinctBy(request => request.Id))
        {
            rows.Add(await PlanOneAsync(request, decision, reason.Trim(), cancellationToken).ConfigureAwait(false));
        }

        return new Plan<DecisionChange>(rows, clock.GetUtcNow(), Activity.Current?.Context ?? default);
    }

    private async Task<DecisionChange> PlanOneAsync(PimRequest request, PimDecision decision, string reason, CancellationToken cancellationToken)
    {
        DecisionChange row = new()
        {
            Key = request.Id,
            Name = CloudTexts.DecisionName.With(new TextValue("who", request.PrincipalName.Length > 0 ? request.PrincipalName : request.PrincipalId), new TextValue("role", request.Role)).ToString(),
            State = PlannedState.CannotPlan,
            Request = request,
            Decision = decision,
            Reason = reason,
        };

        IReadOnlyList<ApprovalStep>? read;
        try
        {
            read = await steps.ReadAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (LdoException error)
        {
            return row with { Problem = PimReader.AreaHint(request.Key.Area, Problem.From(error), signIn) };
        }

        if (read is null)
        {
            return row with { Problem = Problem.Of(CloudTexts.DecisionNoApproval.With(), null, ProblemKind.Other) };
        }

        return Decide(row, read.FirstOrDefault(step => step.AssignedToMe && step.InProgress) ?? read.FirstOrDefault(step => step.AssignedToMe && step.Reviewed));
    }

    // Decided already as asked is left as it is; decided the other way, or not the person's to decide now, is left alone.
    private static DecisionChange Decide(DecisionChange row, ApprovalStep? step)
    {
        if (step is null || (!step.InProgress && !step.Reviewed))
        {
            return row with { State = PlannedState.LeftAlone, Problem = Problem.Of(CloudTexts.DecisionNotYours.With(), CloudTexts.DecisionNotYoursHint.With(), ProblemKind.Refused) };
        }

        if (step.Reviewed)
        {
            bool same = step.ReviewResult.StartsWith(row.Decision == PimDecision.Approve ? "Approve" : "Den", StringComparison.OrdinalIgnoreCase);
            return same
                ? row with { State = PlannedState.AsAskedAlready }
                : row with { State = PlannedState.LeftAlone, Problem = Problem.Of(CloudTexts.DecisionDecided.With(new TextValue("result", step.ReviewResult)), null, ProblemKind.Refused) };
        }

        return row with { State = PlannedState.WillChange, StepTemplate = step.Template, StepPath = step.Path };
    }
}
