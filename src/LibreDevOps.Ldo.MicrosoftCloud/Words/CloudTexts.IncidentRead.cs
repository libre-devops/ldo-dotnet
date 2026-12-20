using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: a runbook step reading one incident, named at Run.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the incident a step reads.</summary>
    public static readonly TextEntry IncidentReadLabel = new("incident.read.label", "incident", kind: TextKind.Label);

    /// <summary>The label of an incident's title.</summary>
    public static readonly TextEntry IncidentReadTitle = new("incident.read.title", "title", kind: TextKind.Label);

    /// <summary>The label of what an incident was classified as.</summary>
    public static readonly TextEntry IncidentReadClassification = new("incident.read.classification", "classification", kind: TextKind.Label);

    /// <summary>The label of an incident's determination.</summary>
    public static readonly TextEntry IncidentReadDetermination = new("incident.read.determination", "determination", kind: TextKind.Label);

    /// <summary>A classification or determination not given, or given as unknown.</summary>
    public static readonly TextEntry IncidentReadNotSet = new("incident.read.not.set", "not set");

    /// <summary>An incident's status, when Graph gave none.</summary>
    public static readonly TextEntry IncidentReadUnknown = new("incident.read.unknown", "unknown");

    /// <summary>The label of the incident one was merged into.</summary>
    public static readonly TextEntry IncidentReadMergedInto = new("incident.read.merged.into", "merged into", kind: TextKind.Label);

    /// <summary>The label of an incident's page in the Defender portal.</summary>
    public static readonly TextEntry IncidentReadLink = new("incident.read.link", "link", kind: TextKind.Label);

    /// <summary>What an incident's page is, for the button that opens it: Open incident 4127.</summary>
    public static readonly TextEntry IncidentReadLinkName = new("incident.read.link.name", "incident {id}");

    /// <summary>A number of alerts, in a summary.</summary>
    public static readonly TextEntry IncidentReadAlerts = new("incident.read.alerts", "{count} alert", "{count} alerts");

    /// <summary>An open incident read: active, in progress or awaiting action.</summary>
    public static readonly TextEntry IncidentReadOpen = new("incident.read.open", "Incident {id} is open, with {alerts}.");

    /// <summary>A resolved incident read.</summary>
    public static readonly TextEntry IncidentReadResolved = new("incident.read.resolved", "Incident {id} is resolved, with {alerts}.");

    /// <summary>An incident read that was merged into another.</summary>
    public static readonly TextEntry IncidentReadMerged = new("incident.read.merged", "Incident {id} was merged into {into}, with {alerts}.");

    /// <summary>An incident read in any other status, as Graph names it.</summary>
    public static readonly TextEntry IncidentReadStatus = new("incident.read.status", "Incident {id} has status {status}, with {alerts}.");

    /// <summary>The label of the note that the table lists only some of the alerts.</summary>
    public static readonly TextEntry IncidentReadShowing = new("incident.read.showing", "showing", kind: TextKind.Label);

    /// <summary>The table lists only some of the alerts.</summary>
    public static readonly TextEntry IncidentReadFirst = new("incident.read.first", "first {most} of {count} alerts, most severe first");

    /// <summary>No incident ID given at Run, for an input that may be left empty: nothing was read.</summary>
    public static readonly TextEntry IncidentReadNoId = new("incident.read.no.id", "No incident ID given, so no incident was read.");

    /// <summary>Hint: no incident has the ID given.</summary>
    public static readonly TextEntry IncidentReadNotFoundHint = new("incident.read.not.found.hint", "Check the incident ID, and that this profile signs in to the tenant the incident is in.");
}
