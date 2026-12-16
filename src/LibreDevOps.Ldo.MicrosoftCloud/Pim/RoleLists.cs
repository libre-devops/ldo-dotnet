namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>The three lists an area's read gives, before they are joined.</summary>
internal sealed record RoleLists(IReadOnlyList<PimAssignment> Eligible, IReadOnlyList<PimAssignment> Active, IReadOnlyList<PimRequest> Requests);
