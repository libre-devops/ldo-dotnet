using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.MicrosoftCloud.Pim;

/// <summary>What one area's read gave. An area that could not be read has no rows and a warning; the others are read all the same.</summary>
/// <param name="Area">The area.</param>
/// <param name="Roles">One row for each role, eligible ones first.</param>
/// <param name="Requests">The person's requests, newest first.</param>
/// <param name="Warning">Why the area could not be read, or null.</param>
/// <param name="ReadAt">When it was read.</param>
public sealed record AreaRead(PimArea Area, IReadOnlyList<Standing> Roles, IReadOnlyList<PimRequest> Requests, Problem? Warning, DateTimeOffset ReadAt);
