using System.Text.Json;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>One role as it stands: one the person can activate, or one they hold now.</summary>
/// <param name="Key">The role's identity.</param>
/// <param name="State">Which list it came from.</param>
/// <param name="Role">The role's name as a person reads it. For a group, member or owner.</param>
/// <param name="Scope">Where it applies, as a person reads it.</param>
/// <param name="RoleId">The role's id as the service spelt it.</param>
/// <param name="Place">Where it applies, as the service spelt it.</param>
/// <param name="PrincipalId">Who it is given to: the person, or a group they are in.</param>
/// <param name="PrincipalName">That principal's name. Azure only: Graph does not send it.</param>
/// <param name="MemberType">How it is theirs: Direct, Group or Inherited, as received.</param>
/// <param name="AssignmentType">For an active role, Activated or Assigned. Empty for an eligible one.</param>
/// <param name="Starts">When it began or begins.</param>
/// <param name="Ends">When it ends; null when nothing ends it.</param>
/// <param name="Raw">The record exactly as received.</param>
public sealed record PimAssignment(RoleKey Key, PimState State, string Role, string Scope, string RoleId, string Place,
    string PrincipalId, string PrincipalName, string MemberType, string AssignmentType,
    DateTimeOffset? Starts, DateTimeOffset? Ends, JsonElement Raw)
{
    /// <summary>The Azure eligibility schedule an activation names. Azure, eligible only.</summary>
    public string? EligibilityScheduleId { get; init; }

    /// <summary>The Azure eligibility schedule an activated role came from, which a deactivation names. Azure, active only.</summary>
    public string? LinkedEligibilityScheduleId { get; init; }

    /// <summary>An Azure role's condition, which an activation repeats.</summary>
    public string? Condition { get; init; }

    /// <summary>The version of that condition.</summary>
    public string? ConditionVersion { get; init; }

    /// <summary>Whether nothing ends it.</summary>
    public bool Permanent => Ends is null;

    /// <summary>Whether it was activated through PIM, for a time, and so can be deactivated.</summary>
    public bool Activated => string.Equals(AssignmentType, "Activated", StringComparison.OrdinalIgnoreCase);
}
