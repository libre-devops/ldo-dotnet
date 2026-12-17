using System.Globalization;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>One alert in the incident chosen, for the details panel.</summary>
public sealed class IncidentAlertViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>Makes the alert's lines.</summary>
    /// <param name="alert">The alert as read.</param>
    /// <param name="zone">The person's time zone.</param>
    public IncidentAlertViewModel(IncidentAlert alert, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Title = alert.Title;
        string time = alert.Created is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "-";
        Line = AppTexts.IncidentsAlertLine.Format(new TextValue("source", alert.SourceName), new TextValue("severity", IncidentWords.Severity(alert.Severity)), new TextValue("time", time));
        Named = string.Join(", ", alert.Devices.Concat(alert.Users));
    }

    /// <summary>Its title.</summary>
    public string Title { get; }

    /// <summary>Who raised it, how severe, and when.</summary>
    public string Line { get; }

    /// <summary>The devices and users it names.</summary>
    public string Named { get; }

    /// <summary>Whether it names any.</summary>
    public bool HasNamed => Named.Length > 0;
}
