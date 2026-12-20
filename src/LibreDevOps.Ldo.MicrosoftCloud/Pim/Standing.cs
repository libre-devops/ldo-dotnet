using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>One role as it stands for the person: eligible, active, waiting for approval, or more than one of those.</summary>
/// <param name="Key">The role's identity.</param>
/// <param name="Role">Its name.</param>
/// <param name="Scope">Where it applies.</param>
/// <param name="RoleId">Its id as the service spelt it.</param>
/// <param name="Place">Where it applies, as the service spelt it.</param>
/// <param name="Eligible">The record that makes it eligible, if any.</param>
/// <param name="Active">The record that makes it active, if any: the activated one when there are two.</param>
/// <param name="Waiting">An activation of it waiting on an approver, if any.</param>
public sealed record Standing(RoleKey Key, string Role, string Scope, string RoleId, string Place,
    PimAssignment? Eligible, PimAssignment? Active, PimRequest? Waiting)
{
    /// <summary>
    /// The person's own activation of it that PIM took and is still carrying out, such as one
    /// granted and not yet provisioned, if any: the role is not active yet, and asking again would
    /// be a second request.
    /// </summary>
    public PimRequest? InProgress { get; init; }

    /// <summary>The role's name as a person reads it: a group's is "member of" the group.</summary>
    public string Name => Key.Area == PimArea.Groups
        ? CloudTexts.PimGroupRole.With(new TextValue("access", Role), new TextValue("group", Scope)).ToString()
        : Role;
}
