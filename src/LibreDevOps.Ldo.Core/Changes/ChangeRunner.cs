using System.Diagnostics;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Tracing;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>
/// The only loop over changes, and the only maker of permits. It sends a confirmed plan's changes one
/// at a time, in order; after one fails, the rest are not attempted; a person can stop it between
/// changes, never in the middle of one. A run is a span linked to the span the plan was read in:
/// a trace of its own when a click starts it, or under the runbook step that sends it. Each change
/// sent is a span under it saying how it ended, on the source <see cref="SourceName" />.
/// </summary>
public static class ChangeRunner
{
    /// <summary>The name of the source a run's spans come from.</summary>
    public const string SourceName = "LibreDevOps.Ldo.Changes";

    private static readonly SpanSite Spans = new(new ActivitySource(SourceName), typeof(ChangeRunner));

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

        using RootSpan run = Spans.StartRun("send changes", plan.PlannedIn);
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
                CoreMetrics.Change(Word(outcome.Result));
                failed = outcome.Result == ChangeResult.Failed;
            }

            progress.Report(new ChangeProgress(position, count, change.Key, ChangeStep.Finished, outcome));
            rows.Add(new ChangeRow<TChange>(change, outcome));
        }

        ReportState state = StateOf(rows, plan);
        SpanTags.Ended(run.Span, Word(state));
        return new ChangeReport<TChange>(rows, plan.LeftAlone, state);
    }

    private static async Task<ChangeOutcome> SendAsync<TChange>(IChangeSender<TChange> sender, TChange change, WritePermit permit)
        where TChange : PlannedChange
    {
        using Activity? span = Spans.Start("send change");
        try
        {
            ChangeOutcome outcome = await sender.SendOneAsync(change, permit).ConfigureAwait(false);
            SpanTags.Ended(span, Word(outcome.Result));
            return outcome;
        }
        catch (AcceptedUnreadException error)
        {
            // The service took the change: only its answer was lost, so the span is no failure.
            SpanTags.Ended(span, Word(ChangeResult.AcceptedAnswerUnread));
            return new ChangeOutcome(ChangeResult.AcceptedAnswerUnread, null, Problem.From(error));
        }
#pragma warning disable CA1031 // Whatever a sender throws is that row's failure: the run must end with a report, never half-way.
        catch (Exception error) when (error is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            SpanTags.Failed(span, error);
            return new ChangeOutcome(ChangeResult.Failed, null, Problem.From(error));
        }
    }

    // The fixed word a span says for each ending.
    private static string Word(ChangeResult result) => result switch
    {
        ChangeResult.Changed => "changed",
        ChangeResult.WaitingForApproval => "waiting_for_approval",
        ChangeResult.AcceptedAnswerUnread => "accepted_answer_unread",
        ChangeResult.NotAttempted => "not_attempted",
        ChangeResult.Stopped => "stopped",
        ChangeResult.Failed or _ => "failed",
    };

    private static string Word(ReportState state) => state switch
    {
        ReportState.Done => "done",
        ReportState.NeedsAttention => "needs_attention",
        ReportState.Failed or _ => "failed",
    };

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
