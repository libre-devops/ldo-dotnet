using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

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

    /// <summary>Whether the service said the table is only part of the result: a step that read it could not read everything.</summary>
    public bool IsPartial => Warnings.Count > 0;

    /// <summary>
    /// A runbook step's summary of the result: what it found, then, when the result is only part of
    /// it, what the service said, since a Jira record carries the summary and not the facts.
    /// </summary>
    /// <param name="found">What the step found, in a sentence.</param>
    /// <returns>The summary.</returns>
    public Phrase Summary(Phrase found) => IsPartial
        ? CloudTexts.LogsPartialFound.With(new TextValue("found", found.ToString()), new TextValue("warning", string.Join(' ', Warnings)))
        : found;

    /// <summary>A column's type, or null when it is not known.</summary>
    /// <param name="index">Where the column is, counting from 0.</param>
    /// <returns>The type, or null.</returns>
    public string? TypeOf(int index) => index >= 0 && index < ColumnTypes.Count && ColumnTypes[index].Length > 0 ? ColumnTypes[index] : null;
}
