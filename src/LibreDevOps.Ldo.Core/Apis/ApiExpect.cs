namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>What an HTTP request step expects of the rows it lists: a step that finds otherwise needs someone to look.</summary>
public enum ApiExpect
{
    /// <summary>Whatever it lists is fine: the rows are the point.</summary>
    Anything,

    /// <summary>No rows: any row is a finding, such as a change with no approval.</summary>
    NoRows,

    /// <summary>At least one row: none means something stopped, such as a feed that is empty today.</summary>
    SomeRows,
}
