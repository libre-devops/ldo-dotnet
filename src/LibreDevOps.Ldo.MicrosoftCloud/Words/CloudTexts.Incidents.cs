using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Defender XDR's incidents.</summary>
public static partial class CloudTexts
{
    /// <summary>Incidents refused for want of a permission.</summary>
    public static readonly TextEntry IncidentHintScope = new("incident.hint.scope", "Incidents need SecurityIncident.Read.All on the sign-in, which the Azure CLI's sign-in never carries: use a profile that signs in in a browser with an app that has it. The account also needs a Defender XDR role, such as Security Reader.");

    /// <summary>The label of a step's status choice.</summary>
    public static readonly TextEntry IncidentStepStatus = new("incident.step.status", "status", kind: TextKind.Label);

    /// <summary>A step that reads open incidents only.</summary>
    public static readonly TextEntry IncidentStepOpen = new("incident.step.open", "open only: active, in progress or awaiting action");

    /// <summary>A step that reads incidents of any status.</summary>
    public static readonly TextEntry IncidentStepAny = new("incident.step.any", "any status");

    /// <summary>The label of a step's severity choice.</summary>
    public static readonly TextEntry IncidentStepSeverity = new("incident.step.severity", "severity", kind: TextKind.Label);

    /// <summary>A step that reads every severity.</summary>
    public static readonly TextEntry IncidentStepEverySeverity = new("incident.step.every.severity", "every severity");

    /// <summary>A step that reads from a severity up.</summary>
    public static readonly TextEntry IncidentStepFrom = new("incident.step.from", "{severity} and above");

    /// <summary>A step that expects none.</summary>
    public static readonly TextEntry IncidentStepExpectNone = new("incident.step.expect.none", "none: any incident needs a look");

    /// <summary>A step that expects some.</summary>
    public static readonly TextEntry IncidentStepExpectSome = new("incident.step.expect.some", "at least one: none needs a look");

    /// <summary>A step that found none.</summary>
    public static readonly TextEntry IncidentStepNone = new("incident.step.none", "No incidents.");

    /// <summary>A step that found one.</summary>
    public static readonly TextEntry IncidentStepFoundOne = new("incident.step.found.one", "1 incident.");

    /// <summary>A step that found several.</summary>
    public static readonly TextEntry IncidentStepFoundMany = new("incident.step.found.many", "{count} incidents.");

    /// <summary>A step that found one where it expected none.</summary>
    public static readonly TextEntry IncidentStepUnexpectedOne = new("incident.step.unexpected.one", "1 incident, where none was expected.");

    /// <summary>A step that found several where it expected none.</summary>
    public static readonly TextEntry IncidentStepUnexpectedMany = new("incident.step.unexpected.many", "{count} incidents, where none were expected.");

    /// <summary>A step that found none where it expected some.</summary>
    public static readonly TextEntry IncidentStepMissing = new("incident.step.missing", "No incidents, where some were expected.");

    /// <summary>Changing an incident refused for want of a permission.</summary>
    public static readonly TextEntry IncidentHintWrite = new("incident.hint.write", "Changing an incident needs SecurityIncident.ReadWrite.All on the sign-in, which the Azure CLI's sign-in never carries: use a profile that signs in in a browser with an app that has it. The account also needs a role that may manage incidents, such as Security Operator.");

    /// <summary>A plan's row for an incident.</summary>
    public static readonly TextEntry IncidentRowName = new("incident.row.name", "{id} {title}");

    /// <summary>An incident merged into another, which is left alone.</summary>
    public static readonly TextEntry IncidentMerged = new("incident.merged", "Incident {id} was merged into {into}: change that one instead.");

    /// <summary>A profile that signs in as an app, asked to assign to "me".</summary>
    public static readonly TextEntry IncidentNoMe = new("incident.no.me", "This profile signs in as an app, which is nobody to give an incident to. Name the owner instead.");

    /// <summary>An ask of nothing.</summary>
    public static readonly TextEntry IncidentAskNothing = new("incident.ask.nothing", "Choose something to change: an owner, a status, a classification, tags or a comment.");

    /// <summary>A status a person may not give.</summary>
    public static readonly TextEntry IncidentAskStatus = new("incident.ask.status", "'{status}' is not a status you can give: use active, in progress or resolved.");

    /// <summary>A classification not known.</summary>
    public static readonly TextEntry IncidentAskClassification = new("incident.ask.classification", "'{classification}' is not a classification.");

    /// <summary>A determination that does not go with the classification.</summary>
    public static readonly TextEntry IncidentAskDetermination = new("incident.ask.determination", "Choose a determination that goes with the classification.");

    /// <summary>A determination with no classification.</summary>
    public static readonly TextEntry IncidentAskDeterminationAlone = new("incident.ask.determination.alone", "A determination is given with its classification.");

    /// <summary>A resolving comment without resolving.</summary>
    public static readonly TextEntry IncidentAskResolvingOnly = new("incident.ask.resolving.only", "Why it was resolved is given only when resolving it.");

    /// <summary>An owner or tag over more than one line.</summary>
    public static readonly TextEntry IncidentAskOneLine = new("incident.ask.one.line", "An owner and each tag are one line of text, and a tag is not empty.");

    /// <summary>A tag both added and taken away.</summary>
    public static readonly TextEntry IncidentAskTagBoth = new("incident.ask.tag.both", "The tag '{tag}' is both added and taken away.");

    /// <summary>No incident with an id.</summary>
    public static readonly TextEntry IncidentNotFound = new("incident.not.found", "There is no incident {id}.");

    /// <summary>An id that is not an incident's.</summary>
    public static readonly TextEntry IncidentIdBad = new("incident.id.bad", "'{id}' is not an incident ID: they are numbers.");
}
