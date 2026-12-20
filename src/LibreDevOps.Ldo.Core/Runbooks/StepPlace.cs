namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Where a step sits in the order its runbook runs in, as <see cref="StepStages" /> works it out.</summary>
/// <param name="Id">The step's id.</param>
/// <param name="Stage">The stage it runs in, counted from zero: the column of the runbook's diagram.</param>
/// <param name="Lane">Its place among the steps of its stage, counted from zero, in the order they are listed.</param>
/// <param name="LanesInStage">How many steps share its stage.</param>
/// <param name="Waits">The steps listed before it that it waits for, each once: a line is drawn from each.</param>
/// <param name="Unknown">What it waits for that is not a step listed before it. A runbook with any cannot run.</param>
/// <param name="IsRepeat">Whether a step listed before it has its id. A runbook with one cannot run.</param>
public sealed record StepPlace(string Id, int Stage, int Lane, int LanesInStage, IReadOnlyList<string> Waits, IReadOnlyList<string> Unknown, bool IsRepeat);
