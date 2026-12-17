using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The app's sentences. This part: the incidents page.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry IncidentsName = new("incidents.name", "Incidents");

    /// <summary>The command the page stands for.</summary>
    public static readonly TextEntry IncidentsPrompt = new("incidents.prompt", "$ ldo xdr incidents", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry IncidentsTitle = new("incidents.title", "Incident queue");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry IncidentsIntro = new("incidents.intro", "Defender XDR incidents, including Microsoft Sentinel incidents, sorted by severity. Select an incident to see its alerts, or select several to update them together.");

    /// <summary>Before the queue is read.</summary>
    public static readonly TextEntry IncidentsNotRead = new("incidents.not.read", "Not loaded yet.");

    /// <summary>How many open incidents were raised in the window.</summary>
    public static readonly TextEntry IncidentsCountOpen = new("incidents.count.open", "{count} open incident created in {span}.", "{count} open incidents created in {span}.");

    /// <summary>How many incidents were raised in the window.</summary>
    public static readonly TextEntry IncidentsCountAll = new("incidents.count.all", "{count} incident created in {span}.", "{count} incidents created in {span}.");

    /// <summary>No open incident in the window.</summary>
    public static readonly TextEntry IncidentsNoneOpen = new("incidents.none.open", "No open incidents created in {span}.");

    /// <summary>No incident in the window.</summary>
    public static readonly TextEntry IncidentsNoneAll = new("incidents.none.all", "No incidents created in {span}.");

    /// <summary>How many rows the filter and chips leave.</summary>
    public static readonly TextEntry IncidentsShown = new("incidents.shown", "Showing {shown} of {count}");

    /// <summary>The rail's note while open high incidents wait.</summary>
    public static readonly TextEntry IncidentsMark = new("incidents.mark", "{count} open high-severity incident", "{count} open high-severity incidents");

    /// <summary>The refresh button.</summary>
    public static readonly TextEntry IncidentsRefresh = new("incidents.refresh", "Refresh");

    /// <summary>The note while reading.</summary>
    public static readonly TextEntry IncidentsLoading = new("incidents.loading", "Loading incidents...");

    /// <summary>The chip that keeps to open incidents.</summary>
    public static readonly TextEntry IncidentsOpenOnly = new("incidents.open.only", "Open only");

    /// <summary>What the open chip means.</summary>
    public static readonly TextEntry IncidentsOpenOnlyTip = new("incidents.open.only.tip", "Show only incidents that are active, in progress or awaiting action");

    /// <summary>The filter box's prompt.</summary>
    public static readonly TextEntry IncidentsFilter = new("incidents.filter", "Filter by title, ID, owner, device or user");

    /// <summary>Clears the filter and the chips.</summary>
    public static readonly TextEntry IncidentsClearFilters = new("incidents.clear.filters", "Clear filters");

    /// <summary>What a window chip means here.</summary>
    public static readonly TextEntry IncidentsWindowTip = new("incidents.window.tip", "Show incidents created in {span}");

    /// <summary>The palette's entry.</summary>
    public static readonly TextEntry PaletteIncidents = new("palette.incidents", "Refresh incidents");

    /// <summary>A part of the queue that could not be read.</summary>
    public static readonly TextEntry IncidentsWarning = new("incidents.warning", "Couldn't load incidents: {problem}");

    /// <summary>Column: severity.</summary>
    public static readonly TextEntry IncidentsSeverity = new("incidents.severity", "Severity", kind: TextKind.Label);

    /// <summary>Column: the incident.</summary>
    public static readonly TextEntry IncidentsIncident = new("incidents.incident", "Incident", kind: TextKind.Label);

    /// <summary>Column: status.</summary>
    public static readonly TextEntry IncidentsStatus = new("incidents.status", "Status", kind: TextKind.Label);

    /// <summary>Column: owner.</summary>
    public static readonly TextEntry IncidentsOwner = new("incidents.owner", "Owner", kind: TextKind.Label);

    /// <summary>Column: when it was raised.</summary>
    public static readonly TextEntry IncidentsRaised = new("incidents.raised", "Created", kind: TextKind.Label);

    /// <summary>No owner.</summary>
    public static readonly TextEntry IncidentsUnassigned = new("incidents.unassigned", "Unassigned");

    /// <summary>A severity: high.</summary>
    public static readonly TextEntry IncidentsSeverityHigh = new("incidents.severity.high", "High");

    /// <summary>A severity: medium.</summary>
    public static readonly TextEntry IncidentsSeverityMedium = new("incidents.severity.medium", "Medium");

    /// <summary>A severity: low.</summary>
    public static readonly TextEntry IncidentsSeverityLow = new("incidents.severity.low", "Low");

    /// <summary>A severity: informational.</summary>
    public static readonly TextEntry IncidentsSeverityInformational = new("incidents.severity.informational", "Informational");

    /// <summary>A status: active.</summary>
    public static readonly TextEntry IncidentsStatusActive = new("incidents.status.active", "Active");

    /// <summary>A status: in progress.</summary>
    public static readonly TextEntry IncidentsStatusInProgress = new("incidents.status.in.progress", "In progress");

    /// <summary>A status: awaiting action.</summary>
    public static readonly TextEntry IncidentsStatusAwaiting = new("incidents.status.awaiting", "Awaiting action");

    /// <summary>A status: resolved.</summary>
    public static readonly TextEntry IncidentsStatusResolved = new("incidents.status.resolved", "Resolved");

    /// <summary>A status: merged into another.</summary>
    public static readonly TextEntry IncidentsStatusRedirected = new("incidents.status.redirected", "Merged");

    /// <summary>A classification not yet given.</summary>
    public static readonly TextEntry IncidentsNotSet = new("incidents.not.set", "Not set");

    /// <summary>Details: the incident's ID.</summary>
    public static readonly TextEntry IncidentsDetailsId = new("incidents.details.id", "ID");

    /// <summary>Details: when it last changed.</summary>
    public static readonly TextEntry IncidentsDetailsUpdated = new("incidents.details.updated", "Last updated");

    /// <summary>Details: its classification.</summary>
    public static readonly TextEntry IncidentsDetailsClassification = new("incidents.details.classification", "Classification");

    /// <summary>Details: its determination.</summary>
    public static readonly TextEntry IncidentsDetailsDetermination = new("incidents.details.determination", "Determination");

    /// <summary>Details: the services that raised its alerts.</summary>
    public static readonly TextEntry IncidentsDetailsSources = new("incidents.details.sources", "Service sources");

    /// <summary>Details: the devices its alerts name.</summary>
    public static readonly TextEntry IncidentsDetailsDevices = new("incidents.details.devices", "Devices");

    /// <summary>Details: the users its alerts name.</summary>
    public static readonly TextEntry IncidentsDetailsUsers = new("incidents.details.users", "Users");

    /// <summary>Details: its tags.</summary>
    public static readonly TextEntry IncidentsDetailsTags = new("incidents.details.tags", "Tags");

    /// <summary>Details: why it was resolved.</summary>
    public static readonly TextEntry IncidentsDetailsResolved = new("incidents.details.resolved", "Resolving comment");

    /// <summary>The details' heading for the incident.</summary>
    public static readonly TextEntry IncidentsDetailsIncident = new("incidents.details.incident", "Incident", kind: TextKind.Label);

    /// <summary>The details' heading for the alerts.</summary>
    public static readonly TextEntry IncidentsDetailsAlerts = new("incidents.details.alerts", "Alerts", kind: TextKind.Label);

    /// <summary>The details' heading for the comments.</summary>
    public static readonly TextEntry IncidentsDetailsComments = new("incidents.details.comments", "Comments", kind: TextKind.Label);

    /// <summary>One alert's line under its title.</summary>
    public static readonly TextEntry IncidentsAlertLine = new("incidents.alert.line", "{source}, {severity}, {time}");

    /// <summary>Copies the incident's link to the Defender portal.</summary>
    public static readonly TextEntry IncidentsCopyLink = new("incidents.copy.link", "Copy portal link");

    /// <summary>The link was copied.</summary>
    public static readonly TextEntry IncidentsLinkCopied = new("incidents.link.copied", "Link to incident {id} copied.");

    /// <summary>The clipboard was busy.</summary>
    public static readonly TextEntry IncidentsLinkNotCopied = new("incidents.link.not.copied", "Couldn't copy the link: the clipboard is in use. Try again.");
}
