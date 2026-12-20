using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: hunting queries.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the query a hunting step sends.</summary>
    public static readonly TextEntry HuntingQuery = new("hunting.query", "query", kind: TextKind.Label);

    /// <summary>A query that gave nothing back.</summary>
    public static readonly TextEntry HuntingRowsNone = new("hunting.rows.none", "The query returned no results.");

    /// <summary>A query that gave one row back.</summary>
    public static readonly TextEntry HuntingRowsOne = new("hunting.rows.one", "The query returned 1 result.");

    /// <summary>A query that gave several rows back.</summary>
    public static readonly TextEntry HuntingRowsMany = new("hunting.rows.many", "The query returned {count} results.");

    /// <summary>A hunt with no query.</summary>
    public static readonly TextEntry HuntingEmpty = new("hunting.empty", "No query to run.");

    /// <summary>Hint: hunting through Graph needs its own permission.</summary>
    public static readonly TextEntry HuntingHintScope = new("hunting.hint.scope", "Advanced hunting through Microsoft Graph requires ThreatHunting.Read.All, which Azure CLI tokens don't include. Use a profile with browser sign-in and an app registration that has it.");

    /// <summary>Hint: hunting through Graph needs its own permission, on a profile that signs in as its own app registration.</summary>
    public static readonly TextEntry HuntingHintScopeApp = new("hunting.hint.scope.app", "Advanced hunting through Microsoft Graph requires ThreatHunting.Read.All. Add it to the profile's app registration and grant admin consent. The account also needs a Defender XDR role such as Security Reader.");

    /// <summary>Hint: a query that had no answer in the time a query is given.</summary>
    public static readonly TextEntry HuntingHintTimedOut = new("hunting.hint.timed.out", "The query wasn't retried because it may still be running. Narrow the query or its time range, then run it again.");

    /// <summary>A hunt step's window, as a fact's label.</summary>
    public static readonly TextEntry HuntingWindow = new("hunting.window", "time range", kind: TextKind.Label);

    /// <summary>The last hour, as a span.</summary>
    public static readonly TextEntry HuntingSpanHour = new("hunting.span.hour", "the last hour");

    /// <summary>The last 24 hours, as a span.</summary>
    public static readonly TextEntry HuntingSpanDay = new("hunting.span.day", "the last 24 hours");

    /// <summary>The last 7 days, as a span.</summary>
    public static readonly TextEntry HuntingSpanWeek = new("hunting.span.week", "the last 7 days");

    /// <summary>The last 30 days, as a span.</summary>
    public static readonly TextEntry HuntingSpanMonth = new("hunting.span.month", "the last 30 days");

    /// <summary>A hunt step's expectation, as a fact's label.</summary>
    public static readonly TextEntry HuntingExpect = new("hunting.expect", "expected", kind: TextKind.Label);

    /// <summary>The label of a list a hunt is given from an earlier step, in its plan.</summary>
    public static readonly TextEntry HuntingUses = new("hunting.uses", "uses", kind: TextKind.Label);

    /// <summary>A list a hunt is given: its name, the column and the step.</summary>
    public static readonly TextEntry HuntingUsesWhat = new("hunting.uses.what", "{name}: {column} column from {step}");

    /// <summary>The label of what a hunt was given, once run.</summary>
    public static readonly TextEntry HuntingUsed = new("hunting.used", "input", kind: TextKind.Label);

    /// <summary>What a hunt was given: one value.</summary>
    public static readonly TextEntry HuntingUsedOne = new("hunting.used.one", "{name}: {count} value from {step}");

    /// <summary>What a hunt was given: none, or several values.</summary>
    public static readonly TextEntry HuntingUsedMany = new("hunting.used.many", "{name}: {count} values from {step}");

    /// <summary>What a hunt was given when there were more values than a list holds.</summary>
    public static readonly TextEntry HuntingUsedFirst = new("hunting.used.first", "{name}: first {count} of {all} values from {step}");

    /// <summary>Said after what a hunt was given when values were left out as a query cannot hold them.</summary>
    public static readonly TextEntry HuntingUsedUnsafe = new("hunting.used.unsafe", "{count} skipped: they contain characters that can't be used in a query.");

    /// <summary>What a hunt was given when the step did not run.</summary>
    public static readonly TextEntry HuntingUsedNothing = new("hunting.used.nothing", "{name}: empty list ({step} didn't run)");

    /// <summary>What a hunt was given of what its runbook asked for at Run.</summary>
    public static readonly TextEntry HuntingGivenValue = new("hunting.given.value", "{name}: {value}");

    /// <summary>What a hunt was given of what its runbook asked for at Run, when nothing was given.</summary>
    public static readonly TextEntry HuntingGivenNothing = new("hunting.given.nothing", "{name}: empty (no value entered)");

    /// <summary>The label of the query a hunt sent, lists and all.</summary>
    public static readonly TextEntry HuntingSent = new("hunting.sent", "query sent", kind: TextKind.Label);

    /// <summary>A hunt uses a column that the step's table does not have.</summary>
    public static readonly TextEntry HuntingUsedNoColumn = new("hunting.used.no.column", "{step} has no {column} column. Available columns: {columns}.");

    /// <summary>What to do when a hunt uses a column that is not there.</summary>
    public static readonly TextEntry HuntingUsedNoColumnHint = new("hunting.used.no.column.hint", "Change the column in the builder or the runbook file to one of these.");

    /// <summary>Expecting no rows.</summary>
    public static readonly TextEntry HuntingExpectNone = new("hunting.expect.none", "no results (warning if any found)");

    /// <summary>Expecting at least one row.</summary>
    public static readonly TextEntry HuntingExpectSome = new("hunting.expect.some", "at least one result (warning if none found)");

    /// <summary>A row where none were expected.</summary>
    public static readonly TextEntry HuntingRowUnexpected = new("hunting.row.unexpected", "The query returned 1 result, expected none.");

    /// <summary>Rows where none were expected.</summary>
    public static readonly TextEntry HuntingRowsUnexpected = new("hunting.rows.unexpected", "The query returned {count} results, expected none.");

    /// <summary>No rows where some were expected.</summary>
    public static readonly TextEntry HuntingRowsMissing = new("hunting.rows.missing", "The query returned no results, expected at least one.");
}
