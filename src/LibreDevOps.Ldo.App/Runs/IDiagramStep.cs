using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// A step as a runbook's diagram draws it: a box in the column of the stage it runs in, and a line
/// to it from each step it waits for. A runbook's page and the builder both draw their steps so.
/// </summary>
public interface IDiagramStep
{
    /// <summary>The step's id.</summary>
    string Id { get; }

    /// <summary>The ids of the steps it waits for: a line is drawn from each.</summary>
    IReadOnlyList<string> DependsOn { get; }

    /// <summary>Which column of the diagram it is in, counted from zero.</summary>
    int Stage { get; }

    /// <summary>Which place in its column it has, counted from zero.</summary>
    int Lane { get; }

    /// <summary>How many steps share its column.</summary>
    int LanesInStage { get; }

    /// <summary>Where it has got to in a run, which colours the lines that leave it.</summary>
    StepState State { get; }
}
