namespace LibreDevOps.Ldo.App.Builder;

/// <summary>What a read of a pick list gave.</summary>
/// <param name="Options">What can be picked, in order.</param>
/// <param name="Warning">What could not be read, when part of it could not; else null.</param>
public sealed record PickRead(IReadOnlyList<PickOption> Options, string? Warning = null);
