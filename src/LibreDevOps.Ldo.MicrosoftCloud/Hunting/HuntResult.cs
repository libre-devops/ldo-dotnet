namespace LibreDevOps.Ldo.MicrosoftCloud.Hunting;

/// <summary>What a hunting query gave back: a table.</summary>
/// <param name="Columns">The column names, in order.</param>
/// <param name="Rows">The rows. Each has one value for each column, as text.</param>
/// <param name="Took">How long the service took to answer, or zero when that was not measured.</param>
public sealed record HuntResult(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, TimeSpan Took);
