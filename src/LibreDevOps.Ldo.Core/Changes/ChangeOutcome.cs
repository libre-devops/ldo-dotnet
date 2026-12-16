using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>What became of one change.</summary>
/// <param name="Result">The result.</param>
/// <param name="ServiceStatus">The status the service gave the change, such as Provisioned, when it gave one.</param>
/// <param name="Problem">What went wrong, when something did.</param>
public sealed record ChangeOutcome(ChangeResult Result, string? ServiceStatus, Problem? Problem);
