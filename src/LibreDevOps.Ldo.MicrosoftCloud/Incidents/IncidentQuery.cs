namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>Which incidents to read: those raised in a window, open ones only or all, of some severities.</summary>
/// <param name="Since">The start of the window: incidents raised (or changed, with <paramref name="ByUpdated" />) from then; null for any time.</param>
/// <param name="OpenOnly">Whether only open incidents are read: active, in progress, or awaiting action.</param>
/// <param name="Severities">The severities read, or empty for every one.</param>
/// <param name="ByUpdated">Whether the window is on when each last changed, rather than when it was raised.</param>
public sealed record IncidentQuery(DateTimeOffset? Since, bool OpenOnly, IReadOnlyList<string> Severities, bool ByUpdated = false)
{
    /// <summary>
    /// Only incidents with this owner, by the name Graph keeps in assignedTo (a user principal name,
    /// compared without regard to case), or empty for those with no owner; null for any owner.
    /// </summary>
    public string? AssignedTo { get; init; }

    /// <summary>Only incidents with an alert from one of these services, by Graph's serviceSource values; empty for any.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];
}
