using System.Text.Json;
using LibreDevOps.Ldo.Core.Changes;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

/// <summary>Made-up roles in the three areas, as a read would give them.</summary>
internal static class PimRoles
{
    public const string Me = "0b0b0b0b-0000-0000-0000-000000000001";
    public const string Prod = "/subscriptions/cccccccc-0000-0000-0000-000000000001";
    public const string Owner = Prod + "/providers/Microsoft.Authorization/roleDefinitions/ffffffff-0000-0000-0000-000000000001";
    public const string Schedule = "aaaaaaaa-0000-0000-0000-00000000000e";
    public static readonly DateTimeOffset Noon = new(2026, 9, 24, 12, 0, 0, TimeSpan.Zero);

    public static Standing Entra(PimAssignment? eligible = null, PimAssignment? active = null, PimRequest? waiting = null) =>
        Of(PimArea.Entra, "dddddddd-0000-0000-0000-000000000002", "/", "Security Administrator", "Directory", eligible, active, waiting);

    public static Standing Group(string access = "member", PimAssignment? eligible = null, PimAssignment? active = null) =>
        Of(PimArea.Groups, access, "eeeeeeee-0000-0000-0000-000000000001", access, "Contoso Platform Admins", eligible, active, null) with { Role = access };

    public static Standing Azure(PimAssignment? eligible = null, PimAssignment? active = null) =>
        Of(PimArea.Azure, Owner, Prod, "Owner", "sub-contoso-platform-prod", eligible, active, null);

    /// <summary>A record for a row: eligible or active, activated or assigned outright.</summary>
    public static PimAssignment Held(PimState state, string assignmentType = "Activated", DateTimeOffset? starts = null) =>
        new(RoleKey.Of(PimArea.Entra, "r", "/"), state, "role", "scope", "r", "/", Me, "Alex Example", "User", assignmentType, starts ?? Noon.AddHours(-1), null, default);

    public static PimRequest Waits() =>
        new(RoleKey.Of(PimArea.Entra, "r", "/"), "q1", "SelfActivate", "PendingApproval", "role", "scope", Me, "Alex Example", "on call", Noon, null, null, "PT8H", string.Empty, default);

    public static PimChange Change(Standing role, PimAction action, TimeSpan? duration = null, string? ticket = null, string? system = null, string? linked = null) => new()
    {
        Key = role.Key.ToString(),
        Name = role.Name,
        State = PlannedState.WillChange,
        Role = role.Key,
        Action = action,
        Reason = action == PimAction.Activate ? "Incident 42" : string.Empty,
        PrincipalId = Me,
        Standing = role,
        Duration = duration,
        Ticket = ticket,
        TicketSystem = system,
        LinkedEligibilityId = linked,
    };

    public static JsonElement Json(string text)
    {
        using JsonDocument document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    private static Standing Of(PimArea area, string roleId, string place, string role, string scope, PimAssignment? eligible, PimAssignment? active, PimRequest? waiting) =>
        new(RoleKey.Of(area, roleId, place), role, scope, roleId, place, eligible, active, waiting);
}
