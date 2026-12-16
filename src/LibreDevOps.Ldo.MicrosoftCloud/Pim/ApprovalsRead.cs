using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>The requests in one area waiting on the signed-in person to approve them.</summary>
/// <param name="Area">The area.</param>
/// <param name="Requests">The requests still waiting, newest first, each with who made it.</param>
/// <param name="Warning">Why the area could not be read, or null.</param>
/// <param name="ReadAt">When it was read.</param>
public sealed record ApprovalsRead(PimArea Area, IReadOnlyList<PimRequest> Requests, Problem? Warning, DateTimeOffset ReadAt);
