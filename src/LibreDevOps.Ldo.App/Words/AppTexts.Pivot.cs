using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Words;

/// <summary>The Pivot page's words.</summary>
public static partial class AppTexts
{
    /// <summary>The page's name.</summary>
    public static readonly TextEntry PivotName = new("pivot.name", "Pivot");

    /// <summary>The page's prompt.</summary>
    public static readonly TextEntry PivotPrompt = new("pivot.prompt", "$ ldo xdr pivot", kind: TextKind.Decoration);

    /// <summary>The page's title.</summary>
    public static readonly TextEntry PivotTitle = new("pivot.title", "Indicator search");

    /// <summary>The page's introduction.</summary>
    public static readonly TextEntry PivotIntro = new("pivot.intro", "Search every Defender XDR table that has a column for the given IP addresses, file hashes or users, in one hunting query. Select a result to get a query for its events.");

    /// <summary>The palette's action.</summary>
    public static readonly TextEntry PalettePivot = new("palette.pivot", "Search for an IP address, file hash or user");

    /// <summary>The kind's label.</summary>
    public static readonly TextEntry PivotKindLabel = new("pivot.kind.label", "Indicator type");

    /// <summary>Addresses.</summary>
    public static readonly TextEntry PivotKindIp = new("pivot.kind.ip", "IP addresses");

    /// <summary>Hashes.</summary>
    public static readonly TextEntry PivotKindHash = new("pivot.kind.hash", "File hashes");

    /// <summary>Users.</summary>
    public static readonly TextEntry PivotKindUser = new("pivot.kind.user", "Users");

    /// <summary>The window's label.</summary>
    public static readonly TextEntry PivotWindowLabel = new("pivot.window.label", "Time range");

    /// <summary>The indicators box's label.</summary>
    public static readonly TextEntry PivotIndicatorsLabel = new("pivot.indicators.label", "Indicators");

    /// <summary>The indicators box's hint.</summary>
    public static readonly TextEntry PivotIndicatorsHint = new("pivot.indicators.hint", "One per line or comma-separated");

    /// <summary>The search button.</summary>
    public static readonly TextEntry PivotFind = new("pivot.find", "Search");

    /// <summary>Before a search.</summary>
    public static readonly TextEntry PivotNotRead = new("pivot.not.read", "Enter IP addresses, file hashes (MD5, SHA-1 or SHA-256) or UPNs to search for.");

    /// <summary>What was seen and searched.</summary>
    public static readonly TextEntry PivotCount = new("pivot.count", "{seen} of {count} indicator found in the last {window}. Searched {columns} columns in {tables} tables.", "{seen} of {count} indicators found in the last {window}. Searched {columns} columns in {tables} tables.");

    /// <summary>The indicators seen nowhere.</summary>
    public static readonly TextEntry PivotNotSeen = new("pivot.not.seen", "Not found: {indicators}.");

    /// <summary>The first few, and how many more.</summary>
    public static readonly TextEntry PivotAndMore = new("pivot.and.more", "{named} and {more} more");

    /// <summary>Tables the tenant does not have.</summary>
    public static readonly TextEntry PivotMissingTables = new("pivot.missing.tables", "Skipped tables not in this tenant: {tables}.");

    /// <summary>Columns its tables lack.</summary>
    public static readonly TextEntry PivotMissingColumns = new("pivot.missing.columns", "Skipped columns not in this tenant: {columns}.");

    /// <summary>No table searched at all.</summary>
    public static readonly TextEntry PivotNothingSearched = new("pivot.nothing.searched", "None of these tables exist in this tenant: {tables}. Check that the profile uses the right tenant.");

    /// <summary>The indicator column and fact.</summary>
    public static readonly TextEntry PivotIndicator = new("pivot.indicator", "Indicator");

    /// <summary>The table column and fact.</summary>
    public static readonly TextEntry PivotTable = new("pivot.table", "Table");

    /// <summary>The column column and fact.</summary>
    public static readonly TextEntry PivotColumn = new("pivot.column", "Column");

    /// <summary>The events column.</summary>
    public static readonly TextEntry PivotEventsLabel = new("pivot.events.label", "Events");

    /// <summary>The last seen column.</summary>
    public static readonly TextEntry PivotLastLabel = new("pivot.last.label", "Last seen");

    /// <summary>How many events.</summary>
    public static readonly TextEntry PivotEvents = new("pivot.events", "{count} event", "{count} events");

    /// <summary>The kind fact.</summary>
    public static readonly TextEntry PivotFactKind = new("pivot.fact.kind", "Type");

    /// <summary>The events fact.</summary>
    public static readonly TextEntry PivotFactEvents = new("pivot.fact.events", "Events");

    /// <summary>The first seen fact.</summary>
    public static readonly TextEntry PivotFactFirst = new("pivot.fact.first", "First seen");

    /// <summary>The last seen fact.</summary>
    public static readonly TextEntry PivotFactLast = new("pivot.fact.last", "Last seen");

    /// <summary>An address.</summary>
    public static readonly TextEntry PivotFamilyIp = new("pivot.family.ip", "IP address");

    /// <summary>A user.</summary>
    public static readonly TextEntry PivotFamilyUser = new("pivot.family.user", "User");

    /// <summary>The hunt's label.</summary>
    public static readonly TextEntry PivotHuntLabel = new("pivot.hunt.label", "Hunting query");

    /// <summary>The copy button.</summary>
    public static readonly TextEntry PivotCopyQuery = new("pivot.copy.query", "Copy query");

    /// <summary>The open button.</summary>
    public static readonly TextEntry PivotOpenHunt = new("pivot.open.hunt", "Open in Hunting");

    /// <summary>The toast after copying.</summary>
    public static readonly TextEntry PivotQueryCopied = new("pivot.query.copied", "Query copied.");
}
