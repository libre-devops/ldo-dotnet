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
}
