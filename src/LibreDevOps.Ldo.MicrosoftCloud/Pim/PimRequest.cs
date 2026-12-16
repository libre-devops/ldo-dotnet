using System.Text.Json;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>Something asked of PIM: an activation, a deactivation, an administrator's assignment.</summary>
/// <param name="Key">The role it is for.</param>
/// <param name="Id">The request's id: Graph's own, or Azure's whole resource id.</param>
/// <param name="Action">What was asked, as received, such as SelfActivate.</param>
/// <param name="Status">Where it has got to, as received, such as PendingApproval.</param>
/// <param name="Role">The role's name.</param>
/// <param name="Scope">Where it applies.</param>
/// <param name="PrincipalId">Who it is for.</param>
/// <param name="PrincipalName">Their name. Azure only.</param>
/// <param name="Reason">The reason given.</param>
/// <param name="Created">When it was made.</param>
/// <param name="Starts">When the access asked for starts.</param>
/// <param name="Ends">When it ends, if an end was asked for.</param>
/// <param name="Duration">How long was asked for, such as PT8H; empty when none.</param>
/// <param name="Ticket">The ticket number given.</param>
/// <param name="Raw">The record exactly as received.</param>
public sealed record PimRequest(RoleKey Key, string Id, string Action, string Status, string Role, string Scope,
    string PrincipalId, string PrincipalName, string Reason, DateTimeOffset? Created, DateTimeOffset? Starts,
    DateTimeOffset? Ends, string Duration, string Ticket, JsonElement Raw)
{
    /// <summary>Whether it waits on a person: an approver, or an administrator's decision.</summary>
    public bool Waiting =>
        string.Equals(Status, "PendingApproval", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Status, "PendingAdminDecision", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether it asked to activate a role for the person who made it.</summary>
    public bool SelfActivation => string.Equals(Action, "SelfActivate", StringComparison.OrdinalIgnoreCase);
}
