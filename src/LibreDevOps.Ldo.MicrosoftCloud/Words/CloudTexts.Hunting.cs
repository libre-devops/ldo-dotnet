using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.MicrosoftCloud.Words;

/// <summary>The Microsoft layer's sentences. This part: hunting queries.</summary>
public static partial class CloudTexts
{
    /// <summary>The label of the query a hunting step sends.</summary>
    public static readonly TextEntry HuntingQuery = new("hunting.query", "query", kind: TextKind.Label);

    /// <summary>A query that gave nothing back.</summary>
    public static readonly TextEntry HuntingRowsNone = new("hunting.rows.none", "The query gave no rows.");

    /// <summary>A query that gave one row back.</summary>
    public static readonly TextEntry HuntingRowsOne = new("hunting.rows.one", "The query gave 1 row.");

    /// <summary>A query that gave several rows back.</summary>
    public static readonly TextEntry HuntingRowsMany = new("hunting.rows.many", "The query gave {count} rows.");

    /// <summary>A hunt with no query.</summary>
    public static readonly TextEntry HuntingEmpty = new("hunting.empty", "There is no query to run.");

    /// <summary>Hint: hunting through Graph needs its own permission.</summary>
    public static readonly TextEntry HuntingHintScope = new("hunting.hint.scope", "Hunting through Graph needs ThreatHunting.Read.All on the sign-in, which the Azure CLI's sign-in never carries: sign in with an app that has it.");

    /// <summary>A hunt step's window, as a fact's label.</summary>
    public static readonly TextEntry HuntingWindow = new("hunting.window", "looks back over", kind: TextKind.Label);

    /// <summary>The last hour, as a span.</summary>
    public static readonly TextEntry HuntingSpanHour = new("hunting.span.hour", "the last hour");

    /// <summary>The last 24 hours, as a span.</summary>
    public static readonly TextEntry HuntingSpanDay = new("hunting.span.day", "the last 24 hours");

    /// <summary>The last 7 days, as a span.</summary>
    public static readonly TextEntry HuntingSpanWeek = new("hunting.span.week", "the last 7 days");

    /// <summary>The last 30 days, as a span.</summary>
    public static readonly TextEntry HuntingSpanMonth = new("hunting.span.month", "the last 30 days");

    /// <summary>A hunt step's expectation, as a fact's label.</summary>
    public static readonly TextEntry HuntingExpect = new("hunting.expect", "expects", kind: TextKind.Label);

    /// <summary>The label of a list a hunt is given from an earlier step, in its plan.</summary>
    public static readonly TextEntry HuntingUses = new("hunting.uses", "uses", kind: TextKind.Label);

    /// <summary>A list a hunt is given: its name, the column and the step.</summary>
    public static readonly TextEntry HuntingUsesWhat = new("hunting.uses.what", "{name}: the {column} column of {step}");

    /// <summary>The label of what a hunt was given, once run.</summary>
    public static readonly TextEntry HuntingUsed = new("hunting.used", "given", kind: TextKind.Label);

    /// <summary>What a hunt was given: one value.</summary>
    public static readonly TextEntry HuntingUsedOne = new("hunting.used.one", "{name}: {count} value from {step}");

    /// <summary>What a hunt was given: none, or several values.</summary>
    public static readonly TextEntry HuntingUsedMany = new("hunting.used.many", "{name}: {count} values from {step}");

    /// <summary>What a hunt was given when there were more values than a list holds.</summary>
    public static readonly TextEntry HuntingUsedFirst = new("hunting.used.first", "{name}: the first {count} of {all} values from {step}");

    /// <summary>Said after what a hunt was given when values were left out as a query cannot hold them.</summary>
    public static readonly TextEntry HuntingUsedUnsafe = new("hunting.used.unsafe", "{count} left out: they hold characters a query cannot.");

    /// <summary>What a hunt was given when the step did not run.</summary>
    public static readonly TextEntry HuntingUsedNothing = new("hunting.used.nothing", "{name}: an empty list, as {step} did not run");

    /// <summary>What a hunt was given of what its runbook asked for at Run.</summary>
    public static readonly TextEntry HuntingGivenValue = new("hunting.given.value", "{name}: {value}, as given at Run");

    /// <summary>What a hunt was given of what its runbook asked for at Run, when nothing was given.</summary>
    public static readonly TextEntry HuntingGivenNothing = new("hunting.given.nothing", "{name}: nothing given at Run, so empty");

    /// <summary>The label of the query a hunt sent, lists and all.</summary>
    public static readonly TextEntry HuntingSent = new("hunting.sent", "query sent", kind: TextKind.Label);

    /// <summary>A hunt uses a column that the step's table does not have.</summary>
    public static readonly TextEntry HuntingUsedNoColumn = new("hunting.used.no.column", "{step} gave no {column} column. It gave {columns}.");

    /// <summary>What to do when a hunt uses a column that is not there.</summary>
    public static readonly TextEntry HuntingUsedNoColumnHint = new("hunting.used.no.column.hint", "Change the column the hunt uses, in the builder or the runbook's file, to one of those.");

    /// <summary>Expecting no rows.</summary>
    public static readonly TextEntry HuntingExpectNone = new("hunting.expect.none", "no rows: any row needs a look");

    /// <summary>Expecting at least one row.</summary>
    public static readonly TextEntry HuntingExpectSome = new("hunting.expect.some", "at least one row: none needs a look");

    /// <summary>A row where none were expected.</summary>
    public static readonly TextEntry HuntingRowUnexpected = new("hunting.row.unexpected", "The query gave 1 row, where none were expected.");

    /// <summary>Rows where none were expected.</summary>
    public static readonly TextEntry HuntingRowsUnexpected = new("hunting.rows.unexpected", "The query gave {count} rows, where none were expected.");

    /// <summary>No rows where some were expected.</summary>
    public static readonly TextEntry HuntingRowsMissing = new("hunting.rows.missing", "The query gave no rows, where some were expected.");
}
