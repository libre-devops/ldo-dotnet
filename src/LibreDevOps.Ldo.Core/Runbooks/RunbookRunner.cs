using System.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Runs a runbook: stage by stage, the steps of a stage side by side.</summary>
/// <remarks>
/// A step that fails stops only the steps that depend on it, which are skipped. A step whose Only
/// if is not met is not needed, and the steps after it run as if it had done its part. Everything else
/// runs, and what succeeded is kept, so a second run does only what did not finish. Each run is
/// a trace of its own, and each step a span under it saying how it ended, named by their ids, on
/// the source <see cref="SourceName" />.
/// </remarks>
/// <param name="clock">Tells the time, for how long each step took.</param>
public sealed class RunbookRunner(TimeProvider clock)
{
    /// <summary>The name of the source a run's spans come from.</summary>
    public const string SourceName = "LibreDevOps.Ldo.Runbooks";

    private static readonly SpanSite Spans = new(new ActivitySource(SourceName), typeof(RunbookRunner));

    /// <summary>Runs every step that has not already succeeded.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="kept">The reports of an earlier run. Steps that succeeded in it are not run again.</param>
    /// <param name="onChange">Told each time a step starts, finishes or is skipped, on whichever thread that happens.</param>
    /// <param name="cancellationToken">Stops the run: what is running is told to stop, nothing more starts, and what finished is kept.</param>
    /// <returns>Where every step stands at the end, in the order the runbook lists them: a step a stop kept from starting is still waiting.</returns>
    public Task<IReadOnlyList<StepReport>> RunAsync(
        Runbook runbook,
        IReadOnlyList<StepReport> kept,
        Action<StepReport> onChange,
        CancellationToken cancellationToken) =>
        RunAsync(runbook, kept, onChange, new HashSet<string>(StringComparer.Ordinal), cancellationToken);

    /// <summary>Runs every step that has not already succeeded and is not turned off, once the runbook has done what it does as each run starts.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="kept">The reports of an earlier run. Steps that succeeded in it are not run again.</param>
    /// <param name="onChange">Told each time a step starts, finishes, is skipped or is turned off, on whichever thread that happens.</param>
    /// <param name="turnedOff">The ids of the steps the person turned off: they are not run, and the steps after them run as if they had done their part.</param>
    /// <param name="cancellationToken">Stops the run: what is running is told to stop, nothing more starts, and what finished is kept.</param>
    /// <returns>Where every step stands at the end, in the order the runbook lists them: a step a stop kept from starting is still waiting.</returns>
    public async Task<IReadOnlyList<StepReport>> RunAsync(
        Runbook runbook,
        IReadOnlyList<StepReport> kept,
        Action<StepReport> onChange,
        IReadOnlySet<string> turnedOff,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(onChange);
        ArgumentNullException.ThrowIfNull(turnedOff);
        runbook.Starting?.Invoke();
        Dictionary<string, StepReport> done = [];
        foreach (StepReport report in kept.Where(report => report.State == StepState.Succeeded))
        {
            done[report.StepId] = report;
        }

        using (Spans.StartRoot(runbook.Id))
        {
            foreach (IReadOnlyList<RunbookStep> stage in runbook.Stages)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                List<Task<StepReport>> started = [];
                foreach (RunbookStep step in stage.Where(step => !done.ContainsKey(step.Id)))
                {
                    if (turnedOff.Contains(step.Id))
                    {
                        StepReport off = new(step.Id, StepState.TurnedOff, null, null, TimeSpan.Zero);
                        done[step.Id] = off;
                        onChange(off);
                    }
                    else if (!step.DependsOn.All(id => done[id].State is StepState.Succeeded or StepState.TurnedOff or StepState.NotNeeded))
                    {
                        StepReport skipped = new(step.Id, StepState.Skipped, null, null, TimeSpan.Zero);
                        done[step.Id] = skipped;
                        onChange(skipped);
                    }
                    else if (runbook.OnlyIf(step.Id) is { } condition && !condition.MetBy(done[condition.StepId].Outcome))
                    {
                        StepReport passed = new(step.Id, StepState.NotNeeded, null, null, TimeSpan.Zero);
                        done[step.Id] = passed;
                        onChange(passed);
                    }
                    else
                    {
                        started.Add(RunOneAsync(step, Inputs(step, done), onChange, cancellationToken));
                    }
                }

                foreach (StepReport report in await Task.WhenAll(started).ConfigureAwait(false))
                {
                    done[report.StepId] = report;
                }
            }
        }

        return [.. runbook.Steps.Select(step => done.TryGetValue(step.Id, out StepReport? report) ? report : new StepReport(step.Id, StepState.Waiting, null, null, TimeSpan.Zero))];
    }

    private static Dictionary<string, StepOutcome> Inputs(RunbookStep step, Dictionary<string, StepReport> done)
    {
        Dictionary<string, StepOutcome> inputs = [];
        foreach (string id in step.DependsOn.Where(id => done[id].Outcome is not null))
        {
            inputs[id] = done[id].Outcome!;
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
        using Activity? span = Spans.Start(step.Id);
        StepReport report;
        try
        {
            StepOutcome outcome = await step.RunAsync(inputs, cancellationToken).ConfigureAwait(false);
            SpanTags.Ended(span, "succeeded");
            report = new StepReport(step.Id, StepState.Succeeded, outcome, null, clock.GetElapsedTime(started));
        }
        // Only a stop the person asked for stops a step: a request that timed out inside it is the
        // step failing, like any other error, and the rest of the run carries on.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            SpanTags.Cancelled(span);
            report = new StepReport(step.Id, StepState.Stopped, null, null, clock.GetElapsedTime(started));
        }
#pragma warning disable CA1031 // Keeping one step's failure, whatever it is, from the other steps is what the runner is for; only running out of memory is not a step's.
        catch (Exception error) when (error is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            SpanTags.Failed(span, error);
            report = new StepReport(step.Id, StepState.Failed, null, error, clock.GetElapsedTime(started));
        }

        CoreMetrics.Step(Measured(report.State), report.Took);

        onChange(report);
        return report;
    }

    private static string Measured(StepState state)
    {
        if (state == StepState.Succeeded)
        {
            return "succeeded";
        }

        return state == StepState.Stopped ? "cancelled" : "failed";
    }
}
