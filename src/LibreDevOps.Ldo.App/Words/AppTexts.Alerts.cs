using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Alerts page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry AlertsName = new("alerts.name", "Alerts");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry AlertsPrompt = new("alerts.prompt", "$ ldo xdr alerts", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry AlertsTitle = new("alerts.title", "Alerts in Defender for Endpoint");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry AlertsIntro = new("alerts.intro", "The alerts Defender for Endpoint raised lately on the devices you can see, the newest first. Choose one to see the rest of it. Nothing here changes an alert.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteAlerts = new("palette.alerts", "Read the alerts Defender for Endpoint raised lately");

    /// <summary>The window's label.</summary>
    public static readonly TextEntry AlertsWindowLabel = new("alerts.window.label", "Raised in the last");

    /// <summary>A day.</summary>
    public static readonly TextEntry AlertsWindowDay = new("alerts.window.day", "24 hours");

    /// <summary>A week.</summary>
    public static readonly TextEntry AlertsWindowWeek = new("alerts.window.week", "7 days");

    /// <summary>A month.</summary>
    public static readonly TextEntry AlertsWindowMonth = new("alerts.window.month", "30 days");

    /// <summary>The severity's label.</summary>
    public static readonly TextEntry AlertsSeverityLabel = new("alerts.severity.label", "Severity");

    /// <summary>Any severity.</summary>
    public static readonly TextEntry AlertsSeverityAny = new("alerts.severity.any", "Any");

    /// <summary>Medium and up.</summary>
    public static readonly TextEntry AlertsSeverityMedium = new("alerts.severity.medium", "Medium and up");

    /// <summary>High only.</summary>
    public static readonly TextEntry AlertsSeverityHigh = new("alerts.severity.high", "High");

    /// <summary>The resolved toggle.</summary>
    public static readonly TextEntry AlertsResolved = new("alerts.resolved", "Resolved too");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry AlertsFilterHint = new("alerts.filter.hint", "Filter by words in the alert");

    /// <summary>The read button.</summary>
    public static readonly TextEntry AlertsRead = new("alerts.read", "Read alerts");

    /// <summary>Before a read.</summary>
    public static readonly TextEntry AlertsNotRead = new("alerts.not.read", "Read the alerts raised lately.");

    /// <summary>What was read and is shown.</summary>
    public static readonly TextEntry AlertsCount = new("alerts.count", "{count} alert raised in the last {window}, {open} open. {shown} shown.", "{count} alerts raised in the last {window}, {open} open. {shown} shown.");

    /// <summary>More than were read.</summary>
    public static readonly TextEntry AlertsCapped = new("alerts.capped", "Only the newest {most} were read: choose a shorter window to see the rest.");

    /// <summary>The rail's mark.</summary>
    public static readonly TextEntry AlertsMark = new("alerts.mark", "{count} open high-severity alert", "{count} open high-severity alerts");

    /// <summary>The severity column.</summary>
    public static readonly TextEntry AlertsSeverity = new("alerts.severity", "Severity");

    /// <summary>The alert column.</summary>
    public static readonly TextEntry AlertsAlert = new("alerts.alert", "Alert");

    /// <summary>The device column and fact.</summary>
    public static readonly TextEntry AlertsDevice = new("alerts.device", "Device");

    /// <summary>The status column and fact.</summary>
    public static readonly TextEntry AlertsStatus = new("alerts.status", "Status");

    /// <summary>The raised column and fact.</summary>
    public static readonly TextEntry AlertsRaised = new("alerts.raised", "Raised");

    /// <summary>The incident an alert is in.</summary>
    public static readonly TextEntry AlertsIncident = new("alerts.incident", "Incident {id}");

    /// <summary>The incident fact.</summary>
    public static readonly TextEntry AlertsFactIncident = new("alerts.fact.incident", "Incident");

    /// <summary>The category fact.</summary>
    public static readonly TextEntry AlertsFactCategory = new("alerts.fact.category", "Category");

    /// <summary>The source fact.</summary>
    public static readonly TextEntry AlertsFactSource = new("alerts.fact.source", "Raised by");

    /// <summary>The techniques fact.</summary>
    public static readonly TextEntry AlertsFactTechniques = new("alerts.fact.techniques", "Techniques");

    /// <summary>The classification fact.</summary>
    public static readonly TextEntry AlertsFactClassification = new("alerts.fact.classification", "Classification");

    /// <summary>The determination fact.</summary>
    public static readonly TextEntry AlertsFactDetermination = new("alerts.fact.determination", "Determination");

    /// <summary>The assigned fact.</summary>
    public static readonly TextEntry AlertsFactAssigned = new("alerts.fact.assigned", "Assigned to");

    /// <summary>The last activity fact.</summary>
    public static readonly TextEntry AlertsFactLastActivity = new("alerts.fact.last.activity", "Last activity");

    /// <summary>The id fact.</summary>
    public static readonly TextEntry AlertsFactId = new("alerts.fact.id", "Alert ID");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry AlertsCopyId = new("alerts.copy.id", "Copy alert ID");

    /// <summary>The toast after copying.</summary>
    public static readonly TextEntry AlertsIdCopied = new("alerts.id.copied", "Alert ID copied.");

    /// <summary>A severity Defender did not give.</summary>
    public static readonly TextEntry AlertsSeverityUnspecified = new("alerts.severity.unspecified", "Unspecified");

    /// <summary>A new alert.</summary>
    public static readonly TextEntry AlertsStatusFresh = new("alerts.status.new", "New");

    /// <summary>An alert in progress.</summary>
    public static readonly TextEntry AlertsStatusInProgress = new("alerts.status.in.progress", "In progress");

    /// <summary>A resolved alert.</summary>
    public static readonly TextEntry AlertsStatusResolved = new("alerts.status.resolved", "Resolved");

    /// <summary>Raised by EDR.</summary>
    public static readonly TextEntry AlertsSourceEdr = new("alerts.source.edr", "EDR");

    /// <summary>Raised by antivirus.</summary>
    public static readonly TextEntry AlertsSourceAntivirus = new("alerts.source.antivirus", "Antivirus");

    /// <summary>Raised by SmartScreen.</summary>
    public static readonly TextEntry AlertsSourceSmartScreen = new("alerts.source.smartscreen", "SmartScreen");

    /// <summary>Raised by a custom indicator.</summary>
    public static readonly TextEntry AlertsSourceIndicator = new("alerts.source.indicator", "Custom indicator");

    /// <summary>Raised by a custom detection.</summary>
    public static readonly TextEntry AlertsSourceCustom = new("alerts.source.custom", "Custom detection");

    /// <summary>Raised by an automated investigation.</summary>
    public static readonly TextEntry AlertsSourceInvestigation = new("alerts.source.investigation", "Automated investigation");
}
