using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Log Analytics and Sentinel workspaces.</summary>
public static partial class CloudTexts
{
    /// <summary>An ingestion step's fact: how far back it looks.</summary>
    public static readonly TextEntry IngestionLooksBack = new("ingestion.looks.back", "time range", kind: TextKind.Label);

    /// <summary>A number of days back from now.</summary>
    public static readonly TextEntry IngestionDays = new("ingestion.days", "last {days} days");

    /// <summary>An ingestion step's fact: how long without data makes a table quiet.</summary>
    public static readonly TextEntry IngestionQuietAfter = new("ingestion.quiet.after", "stale after", kind: TextKind.Label);

    /// <summary>A number of hours.</summary>
    public static readonly TextEntry IngestionHours = new("ingestion.hours", "{hours} hours");

    /// <summary>What the service said beside a partial result.</summary>
    public static readonly TextEntry IngestionWarning = new("ingestion.warning", "service warning", kind: TextKind.Label);

    /// <summary>An ingestion step with no workspace to read.</summary>
    public static readonly TextEntry IngestionNoWorkspace = new("ingestion.no.workspace", "No Log Analytics workspace is set on this step or the profile.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry IngestionNoWorkspaceHint = new("ingestion.no.workspace.hint", "Set a workspace on the step in the builder, or set workspace in the profile.");

    /// <summary>Every table has had data lately.</summary>
    public static readonly TextEntry IngestionFine = new("ingestion.fine", "All {count} tables with data in the last {days} days received data in the last {hours} hours ({gigabytes} GB, {billable} GB billable).");

    /// <summary>One table gone quiet.</summary>
    public static readonly TextEntry IngestionQuietOne = new("ingestion.quiet.one", "1 of {count} tables has had no data for over {hours} hours.");

    /// <summary>Some tables gone quiet.</summary>
    public static readonly TextEntry IngestionQuietMany = new("ingestion.quiet.many", "{quiet} of {count} tables have had no data for over {hours} hours.");

    /// <summary>A workspace where nothing arrived.</summary>
    public static readonly TextEntry IngestionEmpty = new("ingestion.empty", "No tables received data in the last {days} days. Check the workspace is correct.");

    /// <summary>How a workspace can be named, as a hint.</summary>
    public static readonly TextEntry WorkspaceHint = new("workspace.hint", "Use the Workspace ID (a GUID, on the workspace's Overview page), the resource ID (/subscriptions/.../providers/Microsoft.OperationalInsights/workspaces/NAME) or the workspace name.");

    /// <summary>Text that is none of a workspace's names.</summary>
    public static readonly TextEntry WorkspaceUnknown = new("workspace.unknown", "{text} isn't a valid Log Analytics Workspace ID, resource ID or workspace name.");

    /// <summary>A resource id of something other than a workspace.</summary>
    public static readonly TextEntry WorkspaceOtherResource = new("workspace.other.resource", "{text} is a resource ID, but not for a Log Analytics workspace.");

    /// <summary>No workspace found.</summary>
    public static readonly TextEntry WorkspaceNotFound = new("workspace.not.found", "No Log Analytics workspace found with {kind} {value}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry WorkspaceNotFoundHint = new("workspace.not.found.hint", "Check the name and that you have Reader on the workspace: only workspaces you can read are searched. Or use the Workspace ID, which doesn't need a lookup.");

    /// <summary>A name used by more than one workspace.</summary>
    public static readonly TextEntry WorkspaceAmbiguous = new("workspace.ambiguous", "{count} workspaces are named {value}: {places}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry WorkspaceAmbiguousHint = new("workspace.ambiguous.hint", "Use the resource ID or Workspace ID instead.");

    /// <summary>A workspace that has no Workspace ID in what Resource Manager gave.</summary>
    public static readonly TextEntry WorkspaceNoId = new("workspace.no.id", "Azure Resource Manager returned no Workspace ID for {value}.");

    /// <summary>The kind of name: a resource id.</summary>
    public static readonly TextEntry WorkspaceKindResourceId = new("workspace.kind.resource.id", "resource ID");

    /// <summary>The kind of name: a name.</summary>
    public static readonly TextEntry WorkspaceKindName = new("workspace.kind.name", "name");

    /// <summary>A query the service answered with an error and no table.</summary>
    public static readonly TextEntry LogsFailed = new("logs.failed", "Log Analytics query failed: {problem}");

    /// <summary>A query answered with part of its result, and why.</summary>
    public static readonly TextEntry LogsPartial = new("logs.partial", "Log Analytics returned partial results: {problem}");

    /// <summary>A runbook step's summary of a result that is only part of it: what it found, then what the service said.</summary>
    public static readonly TextEntry LogsPartialFound = new("logs.partial.found", "{found} {warning}");

    /// <summary>Hint: querying a workspace rests on Azure roles, not Graph permissions.</summary>
    public static readonly TextEntry LogsHintAccess = new("logs.hint.access", "Querying a workspace requires Log Analytics Reader, Reader or a Microsoft Sentinel role on it, assigned to you or a group you're in. Graph permissions don't apply.");

    /// <summary>Hint: a Workspace ID the service does not know.</summary>
    public static readonly TextEntry LogsHintNotFound = new("logs.hint.not.found", "No workspace with that Workspace ID exists in this cloud. Check the GUID on the workspace's Overview page.");

    /// <summary>The label of the workspace a step runs its query in.</summary>
    public static readonly TextEntry LogsWorkspace = new("logs.workspace", "workspace", kind: TextKind.Label);
}
