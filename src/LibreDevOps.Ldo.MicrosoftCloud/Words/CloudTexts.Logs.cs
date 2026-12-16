using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: Log Analytics and Sentinel workspaces.</summary>
public static partial class CloudTexts
{
    /// <summary>An ingestion step's fact: how far back it looks.</summary>
    public static readonly TextEntry IngestionLooksBack = new("ingestion.looks.back", "looks back", kind: TextKind.Label);

    /// <summary>A number of days.</summary>
    public static readonly TextEntry IngestionDays = new("ingestion.days", "{days} days");

    /// <summary>An ingestion step's fact: how long without data makes a table quiet.</summary>
    public static readonly TextEntry IngestionQuietAfter = new("ingestion.quiet.after", "quiet after", kind: TextKind.Label);

    /// <summary>A number of hours.</summary>
    public static readonly TextEntry IngestionHours = new("ingestion.hours", "{hours} hours");

    /// <summary>What the service said beside a partial result.</summary>
    public static readonly TextEntry IngestionWarning = new("ingestion.warning", "the service said", kind: TextKind.Label);

    /// <summary>An ingestion step with no workspace to read.</summary>
    public static readonly TextEntry IngestionNoWorkspace = new("ingestion.no.workspace", "This step names no Log Analytics workspace, and the profile has none.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry IngestionNoWorkspaceHint = new("ingestion.no.workspace.hint", "Give the step a workspace in the builder, or set workspace on the profile.");

    /// <summary>Every table has had data lately.</summary>
    public static readonly TextEntry IngestionFine = new("ingestion.fine", "All {count} tables that received data in the last {days} days have had some in the last {hours} hours: {gigabytes} GB, {billable} GB billable.");

    /// <summary>One table gone quiet.</summary>
    public static readonly TextEntry IngestionQuietOne = new("ingestion.quiet.one", "1 table of {count} has received nothing for over {hours} hours.");

    /// <summary>Some tables gone quiet.</summary>
    public static readonly TextEntry IngestionQuietMany = new("ingestion.quiet.many", "{quiet} tables of {count} have received nothing for over {hours} hours.");

    /// <summary>A workspace where nothing arrived.</summary>
    public static readonly TextEntry IngestionEmpty = new("ingestion.empty", "No table received data in the last {days} days. Check this is the workspace you meant.");

    /// <summary>How a workspace can be named, as a hint.</summary>
    public static readonly TextEntry WorkspaceHint = new("workspace.hint", "Give the workspace's Workspace ID (a GUID, on its Overview page), its resource id (/subscriptions/.../providers/Microsoft.OperationalInsights/workspaces/NAME), or its name.");

    /// <summary>Text that is none of a workspace's names.</summary>
    public static readonly TextEntry WorkspaceUnknown = new("workspace.unknown", "{text} is not a Log Analytics workspace's Workspace ID, resource id or name.");

    /// <summary>A resource id of something other than a workspace.</summary>
    public static readonly TextEntry WorkspaceOtherResource = new("workspace.other.resource", "{text} is a resource id, but not a Log Analytics workspace's.");

    /// <summary>No workspace found.</summary>
    public static readonly TextEntry WorkspaceNotFound = new("workspace.not.found", "No Log Analytics workspace was found with the {kind} {value}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry WorkspaceNotFoundHint = new("workspace.not.found.hint", "Check the name, and that you have Reader on the workspace in Azure: the app looks only where you can read. Or give its Workspace ID, which needs no looking up.");

    /// <summary>A name used by more than one workspace.</summary>
    public static readonly TextEntry WorkspaceAmbiguous = new("workspace.ambiguous", "{count} workspaces are named {value}: {places}.");

    /// <summary>What to do about it.</summary>
    public static readonly TextEntry WorkspaceAmbiguousHint = new("workspace.ambiguous.hint", "Give the one you mean by its resource id or Workspace ID.");

    /// <summary>A workspace that has no Workspace ID in what Resource Manager gave.</summary>
    public static readonly TextEntry WorkspaceNoId = new("workspace.no.id", "Resource Manager gave no Workspace ID for {value}.");

    /// <summary>The kind of name: a resource id.</summary>
    public static readonly TextEntry WorkspaceKindResourceId = new("workspace.kind.resource.id", "resource id");

    /// <summary>The kind of name: a name.</summary>
    public static readonly TextEntry WorkspaceKindName = new("workspace.kind.name", "name");

    /// <summary>A query the service answered with an error and no table.</summary>
    public static readonly TextEntry LogsFailed = new("logs.failed", "Log Analytics did not run the query: {problem}");

    /// <summary>A query answered with part of its result, and why.</summary>
    public static readonly TextEntry LogsPartial = new("logs.partial", "Log Analytics gave part of the result: {problem}");

    /// <summary>Hint: querying a workspace rests on Azure roles, not Graph permissions.</summary>
    public static readonly TextEntry LogsHintAccess = new("logs.hint.access", "Querying a workspace needs Log Analytics Reader (or Reader, or a Microsoft Sentinel role) on it in Azure, given to you or a group you are in. No Graph permission is involved.");

    /// <summary>Hint: a Workspace ID the service does not know.</summary>
    public static readonly TextEntry LogsHintNotFound = new("logs.hint.not.found", "No workspace has that Workspace ID in this cloud: check the GUID on the workspace's Overview page.");

    /// <summary>The label of the workspace a step runs its query in.</summary>
    public static readonly TextEntry LogsWorkspace = new("logs.workspace", "workspace", kind: TextKind.Label);
}
