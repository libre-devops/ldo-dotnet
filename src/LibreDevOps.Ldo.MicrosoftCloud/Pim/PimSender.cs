using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Fields;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>
/// Sends one PIM change, once, and reads what PIM made of it. The body is built here, so its start
/// time is the moment it goes.
/// </summary>
public sealed class PimSender : IChangeSender<PimChange>
{
    // Statuses that mean a request will not happen: compared ignoring case.
    private static readonly HashSet<string> WillNotHappen = new(StringComparer.OrdinalIgnoreCase)
    {
        "Denied", "AdminDenied", "Failed", "FailedAsResourceIsLocked", "Canceled", "Revoked", "TimedOut", "Invalid",
    };

    private static readonly HashSet<string> Waiting = new(StringComparer.OrdinalIgnoreCase) { "PendingApproval", "PendingAdminDecision" };

    // Microsoft's only worked self-deactivation is answered Revoked: for a deactivation, that is what success looks like.
    private static readonly HashSet<string> DeactivationDone = new(StringComparer.OrdinalIgnoreCase) { "Revoked", "PendingRevocation" };

    // Not in Microsoft's reference: what its refusals have been seen to hold. Tried in this order; only ever used to give a hint.
    private static readonly (string Marker, TextEntry Hint)[] Refusals =
    [
        ("MfaRule", CloudTexts.PimRefusedMfa),
        ("AcrsValidationFailed", CloudTexts.PimRefusedContext),
        ("ActiveDurationTooShort", CloudTexts.PimRefusedTooSoon),
        ("RoleAssignmentExists", CloudTexts.PimRefusedExists),
        ("PendingRoleAssignmentRequest", CloudTexts.PimRefusedPending),
        ("JustificationRule", CloudTexts.PimRefusedReason),
        ("TicketingRule", CloudTexts.PimRefusedTicket),
        ("ExpirationRule", CloudTexts.PimRefusedExpiration),
    ];

    private readonly ApiClient resourceManager;
    private readonly ApiClient graph;
    private readonly TimeProvider clock;
    private readonly SignInMethod signIn;

    internal PimSender(ApiClient resourceManager, ApiClient graph, TimeProvider clock, SignInMethod signIn = SignInMethod.AzureCli)
    {
        this.resourceManager = resourceManager;
        this.graph = graph;
        this.clock = clock;
        this.signIn = signIn;
    }

    /// <inheritdoc />
    public async Task<ChangeOutcome> SendOneAsync(PimChange change, WritePermit permit)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(permit);
        WriteRequest request = PimBodies.Build(change, clock.GetUtcNow(), Guid.NewGuid());
        ApiClient client = change.Role.Area == PimArea.Azure ? resourceManager : graph;
        ApiResponse answer;
        try
        {
            answer = await client.WriteAsync(request, permit).ConfigureAwait(false);
        }
        catch (ApiException error) when (error is not AcceptedUnreadException)
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Explained(change.Role.Area, error, signIn));
        }

        string status = StatusOf(change.Role.Area, answer.Body);
        return Outcome(change, status);
    }

    /// <summary>What a status PIM answered with means for this change.</summary>
    internal static ChangeOutcome Outcome(PimChange change, string status)
    {
        if (change.Action == PimAction.Deactivate && DeactivationDone.Contains(status))
        {
            return new ChangeOutcome(ChangeResult.Changed, status, null);
        }

        if (WillNotHappen.Contains(status))
        {
            Phrase cameBack = CloudTexts.PimSentCameBack.With(new TextValue("name", change.Name), new TextValue("status", status));
            return new ChangeOutcome(ChangeResult.Failed, status, Problem.Of(cameBack, null, ProblemKind.Refused));
        }

        return new ChangeOutcome(Waiting.Contains(status) ? ChangeResult.WaitingForApproval : ChangeResult.Changed, status, null);
    }

    /// <summary>Gives a refusal the hint it can be given: a marker's own first, else the area's for how the profile signs in, else the service's.</summary>
    internal static Problem Explained(PimArea area, LdoException error, SignInMethod signIn = SignInMethod.AzureCli)
    {
        Problem problem = Problem.From(error);
        string said = problem.ServiceCode + " " + problem.Text;
        foreach ((string marker, TextEntry hint) in Refusals)
        {
            if (said.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return problem with { Hint = hint.With().ToString(), HintCode = hint.Id };
            }
        }

        return PimReader.AreaHint(area, problem, signIn);
    }

    private static string StatusOf(PimArea area, JsonElement body)
    {
        JsonElement holder = area == PimArea.Azure ? JsonFields.Mapping(body, "properties") : body;
        return JsonFields.Text(holder, "status");
    }
}
