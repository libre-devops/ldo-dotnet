namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>What a hunting query gave back: a table.</summary>
/// <param name="Columns">The column names, in order.</param>
/// <param name="Rows">The rows. Each has one value for each column, as text.</param>
/// <param name="Took">How long the service took to answer, or zero when that was not measured.</param>
public sealed record HuntResult(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, TimeSpan Took)
{
    /// <summary>Each column's type as the answer's schema gave it (such as <c>String</c> or <c>DateTime</c>), in order; empty when it gave none.</summary>
    public IReadOnlyList<string> ColumnTypes { get; init; } = [];

    /// <summary>What the service said beside the table, such as that it is only part of the result.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>A column's type, or null when it is not known.</summary>
    /// <param name="index">Where the column is, counting from 0.</param>
    /// <returns>The type, or null.</returns>
    public string? TypeOf(int index) => index >= 0 && index < ColumnTypes.Count && ColumnTypes[index].Length > 0 ? ColumnTypes[index] : null;
}
