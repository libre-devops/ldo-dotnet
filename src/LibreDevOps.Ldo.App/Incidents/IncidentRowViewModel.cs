using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Incidents;

namespace LibreDevOps.Ldo.App.Incidents;

/// <summary>One incident in the queue, and everything the details panel shows of it.</summary>
public sealed partial class IncidentRowViewModel : ObservableObject
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => Title;

    /// <summary>What a screen reader says for its tick, so that each line's sounds different.</summary>
    public string TickName => AppTexts.SpokenTick.Format(new TextValue("item", Title));

    private const string Dash = "-";

    /// <summary>Makes the row.</summary>
    /// <param name="incident">The incident as read.</param>
    /// <param name="now">The moment to count how long ago it was raised from.</param>
    /// <param name="zone">The person's time zone, for the times in the details.</param>
    public IncidentRowViewModel(Incident incident, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(incident);
        Incident = incident;
        Severity = IncidentSeverities.Name(incident.Severity);
        SeverityText = IncidentWords.Severity(incident.Severity);
        StatusText = IncidentWords.Status(incident.Status);
        Owner = incident.AssignedTo.Length > 0 ? incident.AssignedTo : AppTexts.IncidentsUnassigned.Format();
        SourcesText = string.Join(", ", incident.SourceNames);
        RaisedText = ApprovalRowViewModel.Ago(incident.Created, now);
        Facts =
        [
            new(AppTexts.IncidentsDetailsId.Format(), incident.Id),
            new(AppTexts.IncidentsSeverity.Format(), SeverityText),
            new(AppTexts.IncidentsStatus.Format(), StatusText),
            new(AppTexts.IncidentsOwner.Format(), Owner),
            new(AppTexts.IncidentsRaised.Format(), When(incident.Created, zone)),
            new(AppTexts.IncidentsDetailsUpdated.Format(), When(incident.Updated, zone)),
            new(AppTexts.IncidentsDetailsClassification.Format(), IncidentWords.Verdict(incident.Classification)),
            new(AppTexts.IncidentsDetailsDetermination.Format(), IncidentWords.Verdict(incident.Determination)),
            new(AppTexts.IncidentsDetailsSources.Format(), Listed(incident.SourceNames)),
            new(AppTexts.IncidentsDetailsDevices.Format(), Listed(incident.Devices)),
            new(AppTexts.IncidentsDetailsUsers.Format(), Listed(incident.Users)),
            new(AppTexts.IncidentsDetailsTags.Format(), Listed(incident.Tags)),
        ];
        if (incident.ResolvingComment.Length > 0)
        {
            Facts = [.. Facts, new(AppTexts.IncidentsDetailsResolved.Format(), incident.ResolvingComment)];
        }

        Alerts = [.. incident.Alerts.OrderBy(alert => alert.Created ?? DateTimeOffset.MaxValue).Select(alert => new IncidentAlertViewModel(alert, zone))];
    }

    /// <summary>The incident as read.</summary>
    public Incident Incident { get; }

    /// <summary>Its id.</summary>
    public string Id => Incident.Id;

    /// <summary>Its title.</summary>
    public string Title => Incident.Title;

    /// <summary>Its severity as Graph writes it, any case made one: what the badge is coloured by.</summary>
    public string Severity { get; }

    /// <summary>Its severity's name.</summary>
    public string SeverityText { get; }

    /// <summary>Its status's name.</summary>
    public string StatusText { get; }

    /// <summary>Who owns it, or "Unassigned".</summary>
    public string Owner { get; }

    /// <summary>The services that raised its alerts.</summary>
    public string SourcesText { get; }

    /// <summary>How long ago it was raised.</summary>
    public string RaisedText { get; }

    /// <summary>Whether it is still open.</summary>
    public bool IsOpen => Incident.IsOpen;

    /// <summary>Whether it is ticked, to change with others.</summary>
    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    /// <summary>Everything about it, for the details panel.</summary>
    public IReadOnlyList<DetailFact> Facts { get; }

    /// <summary>Its alerts, oldest first.</summary>
    public IReadOnlyList<IncidentAlertViewModel> Alerts { get; }

    /// <summary>Its comments, oldest first.</summary>
    public IReadOnlyList<string> Comments => Incident.Comments;

    /// <summary>Whether it has comments.</summary>
    public bool HasComments => Incident.Comments.Count > 0;

    /// <summary>Whether it has a page in the portal to link to.</summary>
    public bool HasLink => Incident.WebUrl is not null;

    /// <summary>Whether a word typed is in the row, case ignored: its title, id, owner, services, devices, users or tags.</summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is.</returns>
    public bool Holds(string word) =>
        new[] { Title, Id, Owner, SourcesText }.Concat(Incident.Devices).Concat(Incident.Users).Concat(Incident.Tags)
            .Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static string When(DateTimeOffset? time, TimeZoneInfo zone) =>
        time is { } at ? TimeZoneInfo.ConvertTime(at, zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Dash;

    private static string Listed(IReadOnlyList<string> names) => names.Count > 0 ? string.Join(", ", names) : Dash;
}
