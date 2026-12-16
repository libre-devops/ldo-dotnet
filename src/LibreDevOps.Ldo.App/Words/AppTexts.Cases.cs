using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

public static partial class AppTexts
{
    /// <summary>The Cases page's name.</summary>
    public static readonly TextEntry CasesName = new("cases.name", "Cases");

    /// <summary>What the page reads: the CLI has no cases command yet.</summary>
    public static readonly TextEntry CasesPrompt = new("cases.prompt", "# GET /beta/security/caseManagement/cases", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry CasesTitle = new("cases.title", "Cases in Defender XDR");

    /// <summary>What the page is for.</summary>
    public static readonly TextEntry CasesIntro = new("cases.intro", "The cases Defender made for incidents and those people made, with their service levels, tasks and activity. Nothing here changes a case.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PaletteCases = new("palette.cases", "Read the cases");

    /// <summary>The button that reads them.</summary>
    public static readonly TextEntry CasesRead = new("cases.read", "Read cases");

    /// <summary>Before they are read.</summary>
    public static readonly TextEntry CasesNotRead = new("cases.not.read", "Read the tenant's cases.");

    /// <summary>The filter's hint.</summary>
    public static readonly TextEntry CasesFilterHint = new("cases.filter.hint", "Filter by name, status, person or incident");

    /// <summary>Chip: every case.</summary>
    public static readonly TextEntry CasesShowAll = new("cases.show.all", "All");

    /// <summary>Chip: past or near their service level.</summary>
    public static readonly TextEntry CasesShowSla = new("cases.show.sla", "Breached or at risk");

    /// <summary>Chip: assigned to nobody.</summary>
    public static readonly TextEntry CasesShowUnassigned = new("cases.show.unassigned", "Unassigned");

    /// <summary>Chip: made for incidents.</summary>
    public static readonly TextEntry CasesShowIncidents = new("cases.show.incidents", "From incidents");

    /// <summary>Chip: made by people.</summary>
    public static readonly TextEntry CasesShowGeneric = new("cases.show.generic", "Made by people");

    /// <summary>How many were read, and shown.</summary>
    public static readonly TextEntry CasesCount = new("cases.count", "{count} case: {incidents} from incidents, {generic} made by people. Service levels: {breached} breached, {risk} at risk. {shown} shown.", "{count} cases: {incidents} from incidents, {generic} made by people. Service levels: {breached} breached, {risk} at risk. {shown} shown.");

    /// <summary>The rail's mark while a case is past its service level.</summary>
    public static readonly TextEntry CasesMark = new("cases.mark", "{count} case past its service level", "{count} cases past their service level");

    /// <summary>Column: the case.</summary>
    public static readonly TextEntry CasesCase = new("cases.case", "Case", kind: TextKind.Label);

    /// <summary>Column: its status.</summary>
    public static readonly TextEntry CasesStatus = new("cases.status", "Status", kind: TextKind.Label);

    /// <summary>Column: its service level.</summary>
    public static readonly TextEntry CasesSla = new("cases.sla", "Service level", kind: TextKind.Label);

    /// <summary>Column: who has it.</summary>
    public static readonly TextEntry CasesAssigned = new("cases.assigned", "Assigned", kind: TextKind.Label);

    /// <summary>Column: when it changed.</summary>
    public static readonly TextEntry CasesChanged = new("cases.changed", "Changed", kind: TextKind.Label);

    /// <summary>A case made for an incident.</summary>
    public static readonly TextEntry CasesKindIncident = new("cases.kind.incident", "Incident {id}");

    /// <summary>A case a person made.</summary>
    public static readonly TextEntry CasesKindGeneric = new("cases.kind.generic", "Case");

    /// <summary>A case of a kind this does not know.</summary>
    public static readonly TextEntry CasesKindOther = new("cases.kind.other", "Other");

    /// <summary>Nobody has it.</summary>
    public static readonly TextEntry CasesUnassigned = new("cases.unassigned", "Unassigned");

    /// <summary>A service level breached and still open.</summary>
    public static readonly TextEntry CasesSlaBreached = new("cases.sla.breached", "Breached {span} ago");

    /// <summary>A service level close to being breached.</summary>
    public static readonly TextEntry CasesSlaAtRisk = new("cases.sla.at.risk", "At risk: {span} left");

    /// <summary>A service level being met.</summary>
    public static readonly TextEntry CasesSlaActive = new("cases.sla.active", "On track: {span} left");

    /// <summary>A service level paused.</summary>
    public static readonly TextEntry CasesSlaPaused = new("cases.sla.paused", "Paused");

    /// <summary>A service level met.</summary>
    public static readonly TextEntry CasesSlaMet = new("cases.sla.met", "Met");

    /// <summary>A service level closed after a breach.</summary>
    public static readonly TextEntry CasesSlaClosedBreached = new("cases.sla.closed.breached", "Breached, closed");

    /// <summary>Minutes, for a span.</summary>
    public static readonly TextEntry CasesSpanMinutes = new("cases.span.minutes", "{minutes} min");

    /// <summary>Hours and minutes, for a span.</summary>
    public static readonly TextEntry CasesSpanHours = new("cases.span.hours", "{hours} h {minutes} min");

    /// <summary>Days, for a span.</summary>
    public static readonly TextEntry CasesSpanDays = new("cases.span.days", "{days} d");

    /// <summary>Fact: its ID.</summary>
    public static readonly TextEntry CasesId = new("cases.id", "ID", kind: TextKind.Label);

    /// <summary>Fact: what kind.</summary>
    public static readonly TextEntry CasesKind = new("cases.kind", "Kind", kind: TextKind.Label);

    /// <summary>Fact: an incident's severity.</summary>
    public static readonly TextEntry CasesSeverity = new("cases.severity", "Severity", kind: TextKind.Label);

    /// <summary>Fact: a person's case's priority.</summary>
    public static readonly TextEntry CasesPriority = new("cases.priority", "Priority", kind: TextKind.Label);

    /// <summary>Fact: when it is due.</summary>
    public static readonly TextEntry CasesDue = new("cases.due", "Due", kind: TextKind.Label);

    /// <summary>Fact: an incident's alerts.</summary>
    public static readonly TextEntry CasesAlerts = new("cases.alerts", "Alerts", kind: TextKind.Label);

    /// <summary>How many alerts, and how many active.</summary>
    public static readonly TextEntry CasesAlertsCount = new("cases.alerts.count", "{active} active of {total}");

    /// <summary>Fact: the assets an incident touches.</summary>
    public static readonly TextEntry CasesAssets = new("cases.assets", "Assets", kind: TextKind.Label);

    /// <summary>Fact: an incident's classification and determination.</summary>
    public static readonly TextEntry CasesVerdict = new("cases.verdict", "Verdict", kind: TextKind.Label);

    /// <summary>Fact: made.</summary>
    public static readonly TextEntry CasesCreated = new("cases.created", "Created", kind: TextKind.Label);

    /// <summary>A moment and who.</summary>
    public static readonly TextEntry CasesWhenBy = new("cases.when.by", "{when} by {who}");

    /// <summary>Heading: the service levels.</summary>
    public static readonly TextEntry CasesSlas = new("cases.slas", "Service levels", kind: TextKind.Label);

    /// <summary>Heading: the tasks.</summary>
    public static readonly TextEntry CasesTasks = new("cases.tasks", "Tasks", kind: TextKind.Label);

    /// <summary>How many tasks are done.</summary>
    public static readonly TextEntry CasesTasksDone = new("cases.tasks.done", "{done} of {count} done", "{done} of {count} done");

    /// <summary>A case with no tasks.</summary>
    public static readonly TextEntry CasesNoTasks = new("cases.no.tasks", "No tasks.");

    /// <summary>Heading: the activity.</summary>
    public static readonly TextEntry CasesActivity = new("cases.activity", "Activity", kind: TextKind.Label);

    /// <summary>An audit log's line.</summary>
    public static readonly TextEntry CasesAudit = new("cases.audit", "{who}: {action}");

    /// <summary>While a case's tasks and activity are read.</summary>
    public static readonly TextEntry CasesReadingCase = new("cases.reading.case", "Reading its tasks and activity...");

    /// <summary>The button that copies the case's ID.</summary>
    public static readonly TextEntry CasesCopyId = new("cases.copy.id", "Copy ID");

    /// <summary>The button that opens the incident in the Defender portal.</summary>
    public static readonly TextEntry CasesOpenPortal = new("cases.open.portal", "Open in Defender");

    /// <summary>The ID copied.</summary>
    public static readonly TextEntry CasesIdCopied = new("cases.id.copied", "Case ID copied.");

    /// <summary>The portal could not be opened.</summary>
    public static readonly TextEntry CasesNotOpened = new("cases.not.opened", "The Defender portal could not be opened.");
}
