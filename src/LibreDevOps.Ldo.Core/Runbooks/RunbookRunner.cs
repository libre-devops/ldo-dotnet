using System.Diagnostics;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Runbooks;

/// <summary>Runs a runbook: each step once the steps it waits for have ended, steps that wait for none of each other side by side.</summary>
/// <remarks>
/// A step that fails stops only the steps that depend on it, which are skipped; a step that records
/// what it waits for runs once any of them succeeded, and is told what became of the rest. A step
/// whose run condition is not met is not needed, and the steps after it run as if it had done its
/// part; so do the steps after one that says itself it was not needed, as a manual check the person
/// skipped. A step that takes long, such as a manual check waiting for its answer, holds up only the
/// steps that wait for it. Everything else runs, and what is settled is kept, so a second run does
/// only what did not finish, and records again what a step that now succeeded found. Each run is a
/// trace of its own, and each step a span under it saying how it ended, named by their ids, on the
/// source <see cref="SourceName" />.
/// </remarks>
/// <param name="clock">Tells the time, for how long each step took.</param>
public sealed class RunbookRunner(TimeProvider clock)
{
    /// <summary>The name of the source a run's spans come from.</summary>
    public const string SourceName = "LibreDevOps.Ldo.Runbooks";

    private static readonly SpanSite Spans = new(new ActivitySource(SourceName), typeof(RunbookRunner));

    /// <summary>Runs every step that has not already succeeded.</summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="kept">The reports of an earlier run. Steps settled in it (<see cref="StepReport.IsSettled" />) are not run again.</param>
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
    /// <param name="kept">
    /// The reports of an earlier run. Steps settled in it (<see cref="StepReport.IsSettled" />) are
    /// not run again, but for a step that records what it waits for, which runs again when one of
    /// those succeeds in this run.
    /// </param>
    /// <param name="onChange">Told each time a step starts, finishes, is skipped or is turned off, on whichever thread that happens.</param>
    /// <param name="turnedOff">The ids of the steps the person turned off: they are not run, and the steps after them run as if they had done their part.</param>
    /// <param name="cancellationToken">Stops the run: what is running is told to stop, nothing more starts, and what finished is kept.</param>
    /// <returns>Where every step stands at the end, in the order the runbook lists them: a step a stop kept from starting is still waiting.</returns>
    public Task<IReadOnlyList<StepReport>> RunAsync(
        Runbook runbook,
        IReadOnlyList<StepReport> kept,
        Action<StepReport> onChange,
        IReadOnlySet<string> turnedOff,
        CancellationToken cancellationToken) =>
        RunAsync(runbook, kept, onChange, turnedOff, preview: false, cancellationToken);

    /// <summary>
    /// Previews a runbook, from nothing: every step that is not turned off runs as in a run, every
    /// read made, and each step that changes something says what it would send and sends nothing
    /// (<see cref="RunbookStep.PreviewAsync" />). The steps after it go on as they would after a
    /// run that sent it, and their run conditions are asked of what the preview gave. The run and
    /// each step are spans tagged as a preview.
    /// </summary>
    /// <param name="runbook">The runbook.</param>
    /// <param name="onChange">Told each time a step starts, finishes, is skipped or is turned off, on whichever thread that happens.</param>
    /// <param name="turnedOff">The ids of the steps the person turned off: they are not run, and the steps after them run as if they had done their part.</param>
    /// <param name="cancellationToken">Stops the preview: what is running is told to stop, and nothing more starts.</param>
    /// <returns>Where every step stands at the end, in the order the runbook lists them: a step a stop kept from starting is still waiting.</returns>
    public Task<IReadOnlyList<StepReport>> PreviewAsync(
        Runbook runbook,
        Action<StepReport> onChange,
        IReadOnlySet<string> turnedOff,
        CancellationToken cancellationToken) =>
        RunAsync(runbook, [], onChange, turnedOff, preview: true, cancellationToken);

    private async Task<IReadOnlyList<StepReport>> RunAsync(
        Runbook runbook,
        IReadOnlyList<StepReport> kept,
        Action<StepReport> onChange,
        IReadOnlySet<string> turnedOff,
        bool preview,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(runbook);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(onChange);
        ArgumentNullException.ThrowIfNull(turnedOff);
        runbook.Starting?.Invoke();
        Dictionary<string, StepReport> done = [];
        foreach (StepReport report in kept.Where(report => report.IsSettled))
        {
            done[report.StepId] = report;
        }

        // The steps that succeeded in this run, so a record kept from an earlier one takes in what they found.
        HashSet<string> succeeded = new(StringComparer.Ordinal);

        // Steps end on whichever thread they end on, so what is done is read and written under a lock.
        Lock gate = new();
        using (RootSpan root = Spans.StartRoot(runbook.Id))
        {
            if (preview)
            {
                SpanTags.Previewed(root.Span);
            }

            // Each step takes its turn once every step it waits for has ended, and no sooner, so a step
            // that takes long, such as a manual check waiting for its answer, holds up only the steps
            // that wait for it. A step waits only for steps listed before it, whose turns are there.
            Dictionary<string, Task> turns = new(StringComparer.Ordinal);
            foreach (RunbookStep step in runbook.Steps)
            {
                List<Task> before = [];
                foreach (string id in step.DependsOn)
                {
                    before.Add(turns[id]);
                }

                turns[step.Id] = TurnAsync(step, before);
            }

            await Task.WhenAll(turns.Values).ConfigureAwait(false);
        }

        return [.. runbook.Steps.Select(step => done.TryGetValue(step.Id, out StepReport? report) ? report : new StepReport(step.Id, StepState.Waiting, null, null, TimeSpan.Zero))];

        async Task TurnAsync(RunbookStep step, List<Task> before)
        {
            await Task.WhenAll(before).ConfigureAwait(false);

            // A stop starts nothing more: a step it kept from starting is still waiting.
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            StepReport? passed = null;
            StepReport[] waited;
            lock (gate)
            {
                // A step kept from an earlier run is not run again, but for a record of a step that
                // succeeded in this one, so what that step found reaches the record. A record that
                // would not run now keeps what it did then.
                bool again = done.ContainsKey(step.Id);
                if (again && !(step.Records && step.DependsOn.Any(succeeded.Contains)))
                {
                    return;
                }

                StepState? state = Passed(runbook, step, done, turnedOff);
                if (state is not null)
                {
                    if (again)
                    {
                        return;
                    }

                    passed = new StepReport(step.Id, state.Value, null, null, TimeSpan.Zero);
                    done[step.Id] = passed;
                }

                // What it is given is taken now, once every step it waits for has ended.
                waited = [.. step.DependsOn.Select(id => done[id])];
            }

            if (passed is not null)
            {
                onChange(passed);
                return;
            }

            StepReport report = await RunOneAsync(step, waited, onChange, preview, cancellationToken).ConfigureAwait(false);
            lock (gate)
            {
                done[report.StepId] = report;
                if (report.State == StepState.Succeeded)
                {
                    _ = succeeded.Add(report.StepId);
                }
            }
        }
    }

    // Why a step does not run, or null when it runs: it is turned off; a step it waits for did not do
    // its part (for a record, none of them succeeded); or its run condition is not met.
    private static StepState? Passed(Runbook runbook, RunbookStep step, Dictionary<string, StepReport> done, IReadOnlySet<string> turnedOff)
    {
        if (turnedOff.Contains(step.Id))
        {
            return StepState.TurnedOff;
        }

        bool ready = step.DependsOn.All(id => done[id].State is StepState.Succeeded or StepState.TurnedOff or StepState.NotNeeded)
            || (step.Records && step.DependsOn.Any(id => done[id].State == StepState.Succeeded));
        if (!ready)
        {
            return StepState.Skipped;
        }

        return runbook.OnlyIf(step.Id) is { } condition && !condition.MetBy(condition.Asks(step.DependsOn).Select(id => done[id]))
            ? StepState.NotNeeded
            : null;
    }

    // A step's span covers all of its work: for a manual check, the wait for its answer too.
    private async Task<StepReport> RunOneAsync(
        RunbookStep step,
        StepReport[] waited,
        Action<StepReport> onChange,
        bool preview,
        CancellationToken cancellationToken)
    {
        onChange(new StepReport(step.Id, StepState.Running, null, null, TimeSpan.Zero));
        long started = clock.GetTimestamp();
        using Activity? span = Spans.Start(step.Id);
        if (preview)
        {
            SpanTags.Previewed(span);
        }

        StepReport report;
        try
        {
            StepOutcome outcome = await WorkAsync(step, waited, preview, cancellationToken).ConfigureAwait(false);

            // A step that says it was not needed after all, as a manual check skipped, ends as one whose condition was not met.
            report = new StepReport(step.Id, outcome.NotNeeded ? StepState.NotNeeded : StepState.Succeeded, outcome, null, clock.GetElapsedTime(started));
            SpanTags.Ended(span, Measured(report));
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

        CoreMetrics.Step(Measured(report), report.Took, preview);

        onChange(report);
        return report;
    }

    // The step's own work: a record is told what became of what it waits for, and a preview's work is
    // the step's preview. Called inside the try, so a step that throws before it gives a task fails alone.
    private static Task<StepOutcome> WorkAsync(RunbookStep step, StepReport[] waited, bool preview, CancellationToken cancellationToken) => (step.Records, preview) switch
    {
        (true, true) => step.PreviewRecordAsync(waited, cancellationToken),
        (true, false) => step.RecordAsync(waited, cancellationToken),
        (false, true) => step.PreviewAsync(Inputs(waited), cancellationToken),
        (false, false) => step.RunAsync(Inputs(waited), cancellationToken),
    };

    // What each step it waits for gave: those that did not succeed gave nothing.
    private static Dictionary<string, StepOutcome> Inputs(StepReport[] waited)
    {
        Dictionary<string, StepOutcome> inputs = [];
        foreach (StepReport report in waited.Where(report => report.State == StepState.Succeeded && report.Outcome is not null))
        {
            inputs[report.StepId] = report.Outcome!;
        }

        return inputs;
    }

    // How a step ended, in a fixed word: a change a preview only planned is planned, not succeeded,
    // and a step that said it was not needed after all, as a manual check skipped, is skipped.
    private static string Measured(StepReport report) => report.State switch
    {
        StepState.Succeeded => report.Outcome?.Planned == true ? "planned" : "succeeded",
        StepState.Stopped => "cancelled",
        StepState.NotNeeded => "skipped",
        StepState.Failed or StepState.Waiting or StepState.Running or StepState.Skipped or StepState.TurnedOff or _ => "failed",
    };
}
