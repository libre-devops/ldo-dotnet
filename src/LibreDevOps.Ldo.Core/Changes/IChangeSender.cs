namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>Sends one change: the feature's part of carrying out a plan.</summary>
/// <typeparam name="TChange">The feature's own row.</typeparam>
public interface IChangeSender<in TChange>
    where TChange : PlannedChange
{
    /// <summary>Sends the change.</summary>
    /// <param name="change">The row.</param>
    /// <param name="permit">Leave to send it, once.</param>
    /// <returns>What became of it. Anything thrown is that row's failure.</returns>
    /// <remarks>It takes no cancellation, on purpose: a change that has started is finished, or its outcome is unknown.</remarks>
    Task<ChangeOutcome> SendOneAsync(TChange change, WritePermit permit);
}
