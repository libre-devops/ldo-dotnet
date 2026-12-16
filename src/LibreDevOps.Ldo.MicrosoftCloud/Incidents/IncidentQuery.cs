namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>Which incidents to read: those raised in a window, open ones only or all, of some severities.</summary>
/// <param name="Since">The start of the window: incidents raised (or changed, with <paramref name="ByUpdated" />) from then.</param>
/// <param name="OpenOnly">Whether only open incidents are read: active, in progress, or awaiting action.</param>
/// <param name="Severities">The severities read, or empty for every one.</param>
/// <param name="ByUpdated">Whether the window is on when each last changed, rather than when it was raised.</param>
public sealed record IncidentQuery(DateTimeOffset Since, bool OpenOnly, IReadOnlyList<string> Severities, bool ByUpdated = false);
