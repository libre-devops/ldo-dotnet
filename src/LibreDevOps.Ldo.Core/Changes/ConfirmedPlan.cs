using System.Diagnostics;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>A plan a person confirmed. It is carried out once.</summary>
/// <typeparam name="TChange">The feature's own row.</typeparam>
public sealed class ConfirmedPlan<TChange>
    where TChange : PlannedChange
{
    private int begun;

    internal ConfirmedPlan(IReadOnlyList<TChange> toSend, IReadOnlyList<TChange> leftAlone, IReadOnlySet<string> leftOut, ActivityContext plannedIn, DateTimeOffset confirmedAt)
    {
        ToSend = toSend;
        LeftAlone = leftAlone;
        LeftOut = leftOut;
        PlannedIn = plannedIn;
        ConfirmedAt = confirmedAt;
    }

    /// <summary>The rows to send, in order: those that would change and were not left out.</summary>
    public IReadOnlyList<TChange> ToSend { get; }

    /// <summary>Every other row: as asked already, left alone, or left out by the person.</summary>
    public IReadOnlyList<TChange> LeftAlone { get; }

    /// <summary>The keys of the rows the person left out.</summary>
    public IReadOnlySet<string> LeftOut { get; }

    /// <summary>The trace span the plan was made in.</summary>
    public ActivityContext PlannedIn { get; }

    /// <summary>When it was confirmed.</summary>
    public DateTimeOffset ConfirmedAt { get; }

    /// <summary>Marks the plan as begun.</summary>
    /// <returns>False when it was begun before.</returns>
    internal bool TryBegin() => Interlocked.Exchange(ref begun, 1) == 0;
}
