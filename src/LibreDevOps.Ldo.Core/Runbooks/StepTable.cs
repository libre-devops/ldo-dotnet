namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>A table a step got back.</summary>
/// <param name="Columns">The column names, in order.</param>
/// <param name="Rows">The rows. Each has one value for each column, as text.</param>
public sealed record StepTable(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);
