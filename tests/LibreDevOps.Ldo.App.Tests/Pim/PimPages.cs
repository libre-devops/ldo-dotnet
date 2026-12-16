using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.App.Tests.Pim;

/// <summary>What the PIM page tests share: the made-up tenant's own moment, and roles made by hand.</summary>
internal static class PimPages
{
    /// <summary>The moment the made-up tenant was recorded at, so its dates are as written.</summary>
    public static readonly DateTimeOffset Morning = new(2026, 12, 15, 9, 30, 0, TimeSpan.Zero);

    public static Standing Role(PimArea area, string role, PimAssignment? eligible = null, PimAssignment? active = null, PimRequest? waiting = null) =>
        new(RoleKey.Of(area, area == PimArea.Groups ? role : "dddddddd-0000-0000-0000-000000000001", area == PimArea.Groups ? "eeeeeeee-0000-0000-0000-000000000001" : "/"), role, "Directory", role, "/", eligible, active, waiting);

    public static PimAssignment Held(string assignmentType, DateTimeOffset? ends) =>
        new(RoleKey.Of(PimArea.Entra, "r", "/"), PimState.Active, "role", "scope", "r", "/", "p", "n", "Direct", assignmentType, Morning.AddHours(-1), ends, default);

    public static PimRequest Waits() =>
        new(RoleKey.Of(PimArea.Entra, "r", "/"), "q", "SelfActivate", "PendingApproval", "role", "scope", "p", "n", "why", Morning, null, null, "PT1H", string.Empty, default);
}
