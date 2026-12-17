using System.Globalization;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Defender;

namespace LibreDevOps.Ldo.App.Alerts;

/// <summary>One alert on the Alerts page, and the rest of it for when it is chosen.</summary>
public sealed class AlertRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    private const string Dash = "-";
    private readonly string searched;

    /// <summary>Makes the row.</summary>
    /// <param name="alert">The alert.</param>
    /// <param name="now">The time now, for how long ago it was raised.</param>
    /// <param name="zone">The time zone its times are shown in.</param>
    public AlertRowViewModel(MachineAlert alert, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Id = alert.Id;
        Title = alert.Title.Length > 0 ? alert.Title : Dash;
        Severity = alert.Severity.ToUpperInvariant();
        SeverityText = AlertWords.Severity(alert.Severity);
        Device = alert.DeviceName.Length > 0 ? alert.DeviceName : Dash;
        Caption = string.Join(" · ", new[] { alert.Category, AlertWords.Source(alert.DetectionSource) }.Where(part => part.Length > 0));
        StatusText = AlertWords.Status(alert.Status);
        IsResolved = alert.IsResolved;
        IncidentText = alert.IncidentId.Length > 0 ? AppTexts.AlertsIncident.Format(new Core.Words.TextValue("id", alert.IncidentId)) : string.Empty;
        RaisedText = ApprovalRowViewModel.Ago(alert.Created, now);
        Facts =
        [
            new(AppTexts.AlertsStatus.Format(), StatusText),
            new(AppTexts.AlertsDevice.Format(), Device),
            new(AppTexts.AlertsFactIncident.Format(), alert.IncidentId.Length > 0 ? alert.IncidentId : Dash),
            new(AppTexts.AlertsFactCategory.Format(), Or(alert.Category)),
            new(AppTexts.AlertsFactSource.Format(), Or(AlertWords.Source(alert.DetectionSource))),
            new(AppTexts.AlertsFactTechniques.Format(), alert.Techniques.Count > 0 ? string.Join(", ", alert.Techniques) : Dash),
            new(AppTexts.AlertsFactClassification.Format(), Or(alert.Classification)),
            new(AppTexts.AlertsFactDetermination.Format(), Or(alert.Determination)),
            new(AppTexts.AlertsFactAssigned.Format(), Or(alert.AssignedTo)),
            new(AppTexts.AlertsRaised.Format(), When(alert.Created, zone)),
            new(AppTexts.AlertsFactLastActivity.Format(), When(alert.LastActivity, zone)),
            new(AppTexts.AlertsFactId.Format(), alert.Id),
        ];
        searched = string.Join(' ', alert.Title, alert.DeviceName, alert.Category, alert.IncidentId, string.Join(' ', alert.Techniques), alert.DetectionSource);
    }

    /// <summary>Its id.</summary>
    public string Id { get; }

    /// <summary>Its title.</summary>
    public string Title { get; }

    /// <summary>Its severity in capitals, for the view's colours: HIGH, MEDIUM, LOW, INFORMATIONAL.</summary>
    public string Severity { get; }

    /// <summary>Its severity in words.</summary>
    public string SeverityText { get; }

    /// <summary>The device it was raised on.</summary>
    public string Device { get; }

    /// <summary>Its category and what raised it.</summary>
    public string Caption { get; }

    /// <summary>Its status in words.</summary>
    public string StatusText { get; }

    /// <summary>Whether it is resolved.</summary>
    public bool IsResolved { get; }

    /// <summary>The incident it is in, or empty.</summary>
    public string IncidentText { get; }

    /// <summary>How long ago it was raised.</summary>
    public string RaisedText { get; }

    /// <summary>The rest of it, for when it is chosen.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Whether a word typed is in its title, device, category, incident, techniques or source.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) => searched.Contains(word, StringComparison.OrdinalIgnoreCase);

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string Or(string value) => value.Length > 0 ? value : Dash;
}

/// <summary>An alert's values as Defender sends them, in words.</summary>
internal static class AlertWords
{
    public static string Severity(string severity) => severity.ToUpperInvariant() switch
    {
        "UNSPECIFIED" or "" => AppTexts.AlertsSeverityUnspecified.Format(),
        _ => severity,
    };

    public static string Status(string status) => status.ToUpperInvariant() switch
    {
        "NEW" => AppTexts.AlertsStatusFresh.Format(),
        "INPROGRESS" => AppTexts.AlertsStatusInProgress.Format(),
        "RESOLVED" => AppTexts.AlertsStatusResolved.Format(),
        "" => Dash,
        _ => status,
    };

    // The sources Defender names most; any other as it came.
    public static string Source(string source) => source.ToUpperInvariant() switch
    {
        "WINDOWSDEFENDERATP" => AppTexts.AlertsSourceEdr.Format(),
        "WINDOWSDEFENDERAV" => AppTexts.AlertsSourceAntivirus.Format(),
        "WINDOWSDEFENDERSMARTSCREEN" => AppTexts.AlertsSourceSmartScreen.Format(),
        "CUSTOMERTI" => AppTexts.AlertsSourceIndicator.Format(),
        "CUSTOMDETECTION" => AppTexts.AlertsSourceCustom.Format(),
        "AUTOMATEDINVESTIGATION" => AppTexts.AlertsSourceInvestigation.Format(),
        _ => source,
    };

    private const string Dash = "-";
}
