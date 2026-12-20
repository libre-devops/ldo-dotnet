namespace LibreDevOps.Ldo.MicrosoftCloud.Incidents;

/// <summary>Alerts from every service, read over a window.</summary>
/// <param name="Alerts">The alerts, the newest first.</param>
/// <param name="Capped">Whether more were found than were kept: more than <see cref="Defender.AlertReader.Most" />.</param>
public sealed record SecurityAlertList(IReadOnlyList<SecurityAlert> Alerts, bool Capped);
