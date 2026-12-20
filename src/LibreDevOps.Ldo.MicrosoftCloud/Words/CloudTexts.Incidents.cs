using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Defender XDR's incidents.</summary>
public static partial class CloudTexts
{
    /// <summary>Incidents refused for want of a permission.</summary>
    public static readonly TextEntry IncidentHintScope = new("incident.hint.scope", "Reading incidents requires SecurityIncident.Read.All, which Azure CLI tokens don't include. Use a profile with browser sign-in and an app registration that has it. The account also needs a Defender XDR role such as Security Reader.");

    /// <summary>Incidents refused for want of a permission, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry IncidentHintScopeApp = new("incident.hint.scope.app", "Reading incidents requires SecurityIncident.Read.All. Add it to the profile's app registration and grant admin consent. The account also needs a Defender XDR role such as Security Reader.");

    /// <summary>The label of a step's status choice.</summary>
    public static readonly TextEntry IncidentStepStatus = new("incident.step.status", "status", kind: TextKind.Label);

    /// <summary>A step that reads open incidents only.</summary>
    public static readonly TextEntry IncidentStepOpen = new("incident.step.open", "open (active, in progress or awaiting action)");

    /// <summary>A step that reads incidents of any status.</summary>
    public static readonly TextEntry IncidentStepAny = new("incident.step.any", "all");

    /// <summary>The label of a step's severity choice.</summary>
    public static readonly TextEntry IncidentStepSeverity = new("incident.step.severity", "severity", kind: TextKind.Label);

    /// <summary>A step that reads every severity.</summary>
    public static readonly TextEntry IncidentStepEverySeverity = new("incident.step.every.severity", "all");

    /// <summary>A step that reads from a severity up.</summary>
    public static readonly TextEntry IncidentStepFrom = new("incident.step.from", "{severity} and above");

    /// <summary>A step that reads open incidents whenever they were created.</summary>
    public static readonly TextEntry IncidentStepAnyTime = new("incident.step.any.time", "any time");

    /// <summary>A step whose time range is on when each incident was last updated.</summary>
    public static readonly TextEntry IncidentStepUpdatedIn = new("incident.step.updated.in", "last updated in {span}");

    /// <summary>The label of a step's owner choice.</summary>
    public static readonly TextEntry IncidentStepOwner = new("incident.step.owner", "owner", kind: TextKind.Label);

    /// <summary>A step that reads incidents with no owner only.</summary>
    public static readonly TextEntry IncidentStepUnassigned = new("incident.step.unassigned", "unassigned");

    /// <summary>A step that reads the signed-in user's incidents only.</summary>
    public static readonly TextEntry IncidentStepMe = new("incident.step.me", "me (the signed-in user)");

    /// <summary>The label of a step's service sources.</summary>
    public static readonly TextEntry IncidentStepSources = new("incident.step.sources", "service sources", kind: TextKind.Label);

    /// <summary>A step that reads the signed-in user's incidents, on a profile that signs in as an app.</summary>
    public static readonly TextEntry IncidentStepNoMe = new("incident.step.no.me", "Couldn't read incidents assigned to me: this profile signs in as an app, not a user.");

    /// <summary>What to do about a step that reads the signed-in user's incidents on a profile that signs in as an app.</summary>
    public static readonly TextEntry IncidentStepNoMeHint = new("incident.step.no.me.hint", "Set Owner to Anyone or Unassigned, or run the runbook on a profile that signs in with a user account.");

    /// <summary>An owner that can't go into Graph's filter.</summary>
    public static readonly TextEntry IncidentOwnerBad = new("incident.owner.bad", "Couldn't read incidents: the owner's name contains characters that can't be used in a filter.");

    /// <summary>A step that expects none.</summary>
    public static readonly TextEntry IncidentStepExpectNone = new("incident.step.expect.none", "none (warning if any found)");

    /// <summary>A step that expects some.</summary>
    public static readonly TextEntry IncidentStepExpectSome = new("incident.step.expect.some", "at least one (warning if none found)");

    /// <summary>A step that found none.</summary>
    public static readonly TextEntry IncidentStepNone = new("incident.step.none", "No incidents.");

    /// <summary>A step that found one.</summary>
    public static readonly TextEntry IncidentStepFoundOne = new("incident.step.found.one", "1 incident.");

    /// <summary>A step that found several.</summary>
    public static readonly TextEntry IncidentStepFoundMany = new("incident.step.found.many", "{count} incidents.");

    /// <summary>A step that found one where it expected none.</summary>
    public static readonly TextEntry IncidentStepUnexpectedOne = new("incident.step.unexpected.one", "1 incident found, expected none.");

    /// <summary>A step that found several where it expected none.</summary>
    public static readonly TextEntry IncidentStepUnexpectedMany = new("incident.step.unexpected.many", "{count} incidents found, expected none.");

    /// <summary>A step that found none where it expected some.</summary>
    public static readonly TextEntry IncidentStepMissing = new("incident.step.missing", "No incidents found, expected at least one.");

    /// <summary>Where an incident's row leads: its page in the Defender portal.</summary>
    public static readonly TextEntry IncidentStepPortal = new("incident.step.portal", "Defender", kind: TextKind.Label);

    /// <summary>Changing an incident refused for want of a permission.</summary>
    public static readonly TextEntry IncidentHintWrite = new("incident.hint.write", "Updating incidents requires SecurityIncident.ReadWrite.All, which Azure CLI tokens don't include. Use a profile with browser sign-in and an app registration that has it. The account also needs a role that can manage incidents, such as Security Operator.");

    /// <summary>Changing an incident refused for want of a permission, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry IncidentHintWriteApp = new("incident.hint.write.app", "Updating incidents requires SecurityIncident.ReadWrite.All. Add it to the profile's app registration and grant admin consent. The account also needs a role that can manage incidents, such as Security Operator.");

    /// <summary>A plan's row for an incident.</summary>
    public static readonly TextEntry IncidentRowName = new("incident.row.name", "{id} {title}");

    /// <summary>An incident merged into another, which is left alone.</summary>
    public static readonly TextEntry IncidentMerged = new("incident.merged", "Incident {id} was merged into {into}. Update {into} instead.");

    /// <summary>A profile that signs in as an app, asked to assign to "me".</summary>
    public static readonly TextEntry IncidentNoMe = new("incident.no.me", "Can't assign to me: this profile signs in as an app. Enter the owner's user principal name instead.");

    /// <summary>An ask of nothing.</summary>
    public static readonly TextEntry IncidentAskNothing = new("incident.ask.nothing", "No changes selected. Set an owner, status, classification, tags or a comment.");

    /// <summary>A status a person may not give.</summary>
    public static readonly TextEntry IncidentAskStatus = new("incident.ask.status", "'{status}' isn't a valid status. Use active, in progress or resolved.");

    /// <summary>A classification not known.</summary>
    public static readonly TextEntry IncidentAskClassification = new("incident.ask.classification", "'{classification}' isn't a valid classification.");

    /// <summary>A determination that does not go with the classification.</summary>
    public static readonly TextEntry IncidentAskDetermination = new("incident.ask.determination", "Select a determination that matches the classification.");

    /// <summary>A determination with no classification.</summary>
    public static readonly TextEntry IncidentAskDeterminationAlone = new("incident.ask.determination.alone", "A determination requires a classification.");

    /// <summary>A resolving comment without resolving.</summary>
    public static readonly TextEntry IncidentAskResolvingOnly = new("incident.ask.resolving.only", "A resolving comment can only be added when resolving the incident.");

    /// <summary>An owner or tag over more than one line.</summary>
    public static readonly TextEntry IncidentAskOneLine = new("incident.ask.one.line", "Owner and tags must be single lines, and tags can't be empty.");

    /// <summary>A tag both added and taken away.</summary>
    public static readonly TextEntry IncidentAskTagBoth = new("incident.ask.tag.both", "Tag '{tag}' is both added and removed.");

    /// <summary>No incident with an id.</summary>
    public static readonly TextEntry IncidentNotFound = new("incident.not.found", "Incident {id} not found.");

    /// <summary>An id that is not an incident's.</summary>
    public static readonly TextEntry IncidentIdBad = new("incident.id.bad", "'{id}' isn't a valid incident ID. Incident IDs are numeric.");
}
