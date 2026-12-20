namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>How one step of a past run ended, as the run history keeps it.</summary>
/// <param name="StepId">The step's id.</param>
/// <param name="State">How it ended: succeeded, failed or skipped, or waiting when the run was stopped first.</param>
/// <param name="Summary">What it had to show, when it succeeded, or when it said itself that it was not needed (a manual check skipped).</param>
/// <param name="Problem">What stopped it, when it failed: the problem's text, never an exception's message.</param>
/// <param name="Took">How long it ran for.</param>
/// <param name="NeedsAttention">Whether it succeeded with something someone should look at.</param>
public sealed record StepRecord(string StepId, StepState State, string? Summary, string? Problem, TimeSpan Took, bool NeedsAttention = false)
{
    /// <summary>Keeps what a step's report says.</summary>
    /// <param name="report">The step's report at the end of a run.</param>
    /// <returns>The record.</returns>
    public static StepRecord Of(StepReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        string? problem = report.Error is null ? null : Errors.Problem.From(report.Error).Text;
        return new StepRecord(report.StepId, report.State, report.Outcome?.Summary.ToString(), problem, report.Took, report.Outcome?.NeedsAttention == true);
    }
}
