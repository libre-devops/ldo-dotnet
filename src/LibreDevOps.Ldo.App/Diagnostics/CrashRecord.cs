namespace LibreDevOps.Ldo.App.Diagnostics;

/// <summary>What became of a failure nothing else caught.</summary>
/// <param name="File">The report written, or null when it could not be.</param>
/// <param name="CarryOn">Whether the app may carry on: not when it is one of a storm of them.</param>
/// <param name="Note">What to tell the person, for the corner of the window.</param>
public sealed record CrashRecord(string? File, bool CarryOn, string Note);
