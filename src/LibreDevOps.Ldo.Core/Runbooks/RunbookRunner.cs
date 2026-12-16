using System.Diagnostics;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Runs a runbook: stage by stage, the steps of a stage side by side.</summary>
/// <remarks>
/// A step that fails stops only the steps that depend on it, which are skipped. Everything else
/// runs, and what succeeded is kept, so a second run does only what did not finish. Each run and
/// each step is a span, named by its id, on the source <c>LibreDevOps.Ldo.Runbooks</c>.
/// </remarks>
/// <param name="clock">Tells the time, for how long each step took.</param>
public sealed class RunbookRunner(TimeProvider clock)
{
    private static readonly ActivitySource Source = new("LibreDevOps.Ldo.Runbooks");

    /// <summary>Runs every step that has not already succeeded.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="kept">The reports of an earlier run. Steps that succeeded in it are not run again.</param>
    /// <param name="onChange">Told each time a step starts, finishes or is skipped, on whichever thread that happens.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>Where every step stands at the end, in the order the runbook lists them.</returns>
    public async Task<IReadOnlyList<StepReport>> RunAsync(
        Runbook runbook,
        IReadOnlyList<StepReport> kept,
        Action<StepReport> onChange,
        CancellationToken cancellationToken)
    {
        Dictionary<string, StepReport> done = [];
        foreach (StepReport report in kept.Where(report => report.State == StepState.Succeeded))
        {
            done[report.StepId] = report;
        }

        using (Source.StartActivity(runbook.Id))
        {
            foreach (IReadOnlyList<RunbookStep> stage in runbook.Stages)
            {
                List<Task<StepReport>> started = [];
                foreach (RunbookStep step in stage.Where(step => !done.ContainsKey(step.Id)))
                {
                    if (step.DependsOn.All(id => done[id].State == StepState.Succeeded))
                    {
                        started.Add(RunOneAsync(step, Inputs(step, done), onChange, cancellationToken));
                    }
                    else
                    {
                        StepReport skipped = new(step.Id, StepState.Skipped, null, null, TimeSpan.Zero);
                        done[step.Id] = skipped;
                        onChange(skipped);
                    }
                }

                foreach (StepReport report in await Task.WhenAll(started).ConfigureAwait(false))
                {
                    done[report.StepId] = report;
                }
            }
        }

        return [.. runbook.Steps.Select(step => done[step.Id])];
    }

    private static Dictionary<string, StepOutcome> Inputs(RunbookStep step, Dictionary<string, StepReport> done)
    {
        Dictionary<string, StepOutcome> inputs = [];
        foreach (string id in step.DependsOn)
        {
            if (done[id].Outcome is StepOutcome outcome)
            {
                inputs[id] = outcome;
            }
        }

        return inputs;
    }

    private async Task<StepReport> RunOneAsync(
        RunbookStep step,
        Dictionary<string, StepOutcome> inputs,
        Action<StepReport> onChange,
        CancellationToken cancellationToken)
    {
        onChange(new StepReport(step.Id, StepState.Running, null, null, TimeSpan.Zero));
        long started = clock.GetTimestamp();
        using Activity? activity = Source.StartActivity(step.Id);
        StepReport report;
        try
        {
            StepOutcome outcome = await step.RunAsync(inputs, cancellationToken).ConfigureAwait(false);
            report = new StepReport(step.Id, StepState.Succeeded, outcome, null, clock.GetElapsedTime(started));
        }
#pragma warning disable CA1031 // Keeping one step's failure, whatever it is, from the other steps is what the runner is for. Stopping the run is not a failure.
        catch (Exception error) when (error is not OperationCanceledException)
#pragma warning restore CA1031
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            report = new StepReport(step.Id, StepState.Failed, null, error, clock.GetElapsedTime(started));
        }

        onChange(report);
        return report;
    }
}
