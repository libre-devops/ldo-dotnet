using LibreDevOps.Ldo.Core.Errors;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>
/// The only loop over changes, and the only maker of permits. It sends a confirmed plan's changes one
/// at a time, in order; after one fails, the rest are not attempted; a person can stop it between
/// changes, never in the middle of one.
/// </summary>
public static class ChangeRunner
{
    /// <summary>Carries out a confirmed plan.</summary>
    /// <typeparam name="TChange">The feature's own row.</typeparam>
    /// <param name="plan">The plan. It is carried out once.</param>
    /// <param name="sender">Sends one change.</param>
    /// <param name="progress">Told as each change starts and finishes.</param>
    /// <param name="stopAfterCurrent">Stops the run between changes: the one being sent is finished.</param>
    /// <returns>What became of each change, and how the run ended.</returns>
    /// <exception cref="InvalidOperationException">The plan was carried out before.</exception>
    public static async Task<ChangeReport<TChange>> RunAsync<TChange>(ConfirmedPlan<TChange> plan, IChangeSender<TChange> sender, IProgress<ChangeProgress> progress, CancellationToken stopAfterCurrent)
        where TChange : PlannedChange
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(progress);
        if (!plan.TryBegin())
        {
            throw new InvalidOperationException("A confirmed plan is carried out once.");
        }

        List<ChangeRow<TChange>> rows = [];
        bool failed = false;
        int count = plan.ToSend.Count;
        for (int index = 0; index < count; index++)
        {
            TChange change = plan.ToSend[index];
            int position = index + 1;
            ChangeOutcome outcome;
            if (failed || stopAfterCurrent.IsCancellationRequested)
            {
                outcome = new ChangeOutcome(failed ? ChangeResult.NotAttempted : ChangeResult.Stopped, null, null);
            }
            else
            {
                progress.Report(new ChangeProgress(position, count, change.Key, ChangeStep.Sending, null));
                outcome = await SendAsync(sender, change, new WritePermit(change.Key, position)).ConfigureAwait(false);
                failed = outcome.Result == ChangeResult.Failed;
            }

            progress.Report(new ChangeProgress(position, count, change.Key, ChangeStep.Finished, outcome));
            rows.Add(new ChangeRow<TChange>(change, outcome));
        }

        return new ChangeReport<TChange>(rows, plan.LeftAlone, StateOf(rows, plan));
    }

    private static async Task<ChangeOutcome> SendAsync<TChange>(IChangeSender<TChange> sender, TChange change, WritePermit permit)
        where TChange : PlannedChange
    {
        try
        {
            return await sender.SendOneAsync(change, permit).ConfigureAwait(false);
        }
        catch (AcceptedUnreadException error)
        {
            return new ChangeOutcome(ChangeResult.AcceptedAnswerUnread, null, Problem.From(error));
        }
#pragma warning disable CA1031 // Whatever a sender throws is that row's failure: the run must end with a report, never half-way.
        catch (Exception error) when (error is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            return new ChangeOutcome(ChangeResult.Failed, null, Problem.From(error));
        }
    }

    private static ReportState StateOf<TChange>(List<ChangeRow<TChange>> rows, ConfirmedPlan<TChange> plan)
        where TChange : PlannedChange
    {
        if (rows.Any(row => row.Outcome.Result == ChangeResult.Failed))
        {
            return ReportState.Failed;
        }

        bool waits = rows.Any(row => row.Outcome.Result != ChangeResult.Changed);
        bool problems = plan.LeftAlone.Any(row => row.State is PlannedState.LeftAlone or PlannedState.CannotPlan && !plan.LeftOut.Contains(row.Key));
        return waits || problems ? ReportState.NeedsAttention : ReportState.Done;
    }
}
