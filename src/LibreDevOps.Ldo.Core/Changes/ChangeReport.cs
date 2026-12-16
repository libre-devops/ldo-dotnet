namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>What became of a confirmed plan.</summary>
/// <typeparam name="TChange">The feature's own row.</typeparam>
/// <param name="Rows">Each change that was to be sent, in order, with what became of it.</param>
/// <param name="LeftAlone">The rows that were never to be sent.</param>
/// <param name="State">How the run ended.</param>
public sealed record ChangeReport<TChange>(IReadOnlyList<ChangeRow<TChange>> Rows, IReadOnlyList<TChange> LeftAlone, ReportState State)
    where TChange : PlannedChange;
