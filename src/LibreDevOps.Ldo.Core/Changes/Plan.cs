using System.Collections.Frozen;
using System.Diagnostics;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Changes;

/// <summary>
/// What a change would do, row by row, made after everything it needs was read. It says what would
/// happen and can do nothing itself: only a confirmed plan is carried out, once.
/// </summary>
/// <typeparam name="TChange">The feature's own row.</typeparam>
public sealed class Plan<TChange>
    where TChange : PlannedChange
{
    private readonly ConfirmGate gate;

    /// <summary>Makes a plan.</summary>
    /// <param name="rows">The rows, one a key, in the order they would be sent.</param>
    /// <param name="plannedAt">When what it rests on was read.</param>
    /// <param name="plannedIn">The trace span it was planned in, so the changes can be linked to it.</param>
    /// <exception cref="ArgumentException">Two rows share a key.</exception>
    public Plan(IReadOnlyList<TChange> rows, DateTimeOffset plannedAt, ActivityContext plannedIn)
        : this(rows, plannedAt, plannedIn, FrozenSet<string>.Empty, new ConfirmGate())
    {
        HashSet<string> keys = new(StringComparer.Ordinal);
        foreach (TChange row in rows.Where(row => !keys.Add(row.Key)))
        {
            throw new ArgumentException($"Two rows share the key {row.Key}.", nameof(rows));
        }
    }

    private Plan(IReadOnlyList<TChange> rows, DateTimeOffset plannedAt, ActivityContext plannedIn, IReadOnlySet<string> leftOut, ConfirmGate gate)
    {
        Rows = rows;
        PlannedAt = plannedAt;
        PlannedIn = plannedIn;
        LeftOut = leftOut;
        this.gate = gate;
    }

    /// <summary>The rows, in the order they would be sent.</summary>
    public IReadOnlyList<TChange> Rows { get; }

    /// <summary>When what it rests on was read.</summary>
    public DateTimeOffset PlannedAt { get; }

    /// <summary>The trace span it was planned in.</summary>
    public ActivityContext PlannedIn { get; }

    /// <summary>The keys of the rows a person has left out.</summary>
    public IReadOnlySet<string> LeftOut { get; }

    /// <summary>How many rows would change: those that would, less those left out.</summary>
    public int ToChange => Rows.Count(row => row.State == PlannedState.WillChange && !LeftOut.Contains(row.Key));

    /// <summary>Gives a copy with a row left out. Nothing is read again, and it is as old as this plan.</summary>
    /// <param name="key">The row's key.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InputException">The plan has no such row.</exception>
    public Plan<TChange> LeaveOut(string key) => With(new HashSet<string>(LeftOut, StringComparer.Ordinal) { Known(key) });

    /// <summary>Gives a copy with a row that was left out put back.</summary>
    /// <param name="key">The row's key.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InputException">The plan has no such row.</exception>
    public Plan<TChange> PutBack(string key)
    {
        HashSet<string> leftOut = new(LeftOut, StringComparer.Ordinal);
        leftOut.Remove(Known(key));
        return With(leftOut);
    }

    /// <summary>Says whether the plan can be confirmed now.</summary>
    /// <param name="clock">Tells the time, to see whether the plan has gone stale.</param>
    /// <returns>Ready, or the first reason it is not.</returns>
    public PlanCheck Check(TimeProvider clock)
    {
        if (gate.Confirmed)
        {
            return PlanCheck.AlreadyConfirmed;
        }

        if (clock.GetUtcNow() - PlannedAt > ChangeRules.PlanGoesStaleAfter)
        {
            return PlanCheck.Stale;
        }

        if (Rows.Any(row => row.State == PlannedState.CannotPlan && !LeftOut.Contains(row.Key)))
        {
            return PlanCheck.HasProblems;
        }

        return ToChange switch
        {
            0 => PlanCheck.NothingToChange,
            > ChangeRules.MaxChanges => PlanCheck.TooMany,
            _ => PlanCheck.Ready,
        };
    }

    /// <summary>Confirms the plan, so that it can be carried out. A plan, and every copy of it, is confirmed once.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <returns>The confirmed plan.</returns>
    /// <exception cref="InputException">It is not ready: the error says why.</exception>
    public ConfirmedPlan<TChange> Confirm(TimeProvider clock)
    {
        PlanCheck check = Check(clock);
        if (check != PlanCheck.Ready || !gate.TryConfirm())
        {
            throw Refusal(check == PlanCheck.Ready ? PlanCheck.AlreadyConfirmed : check);
        }

        List<TChange> toSend = [];
        List<TChange> leftAlone = [];
        foreach (TChange row in Rows)
        {
            (row.State == PlannedState.WillChange && !LeftOut.Contains(row.Key) ? toSend : leftAlone).Add(row);
        }

        return new ConfirmedPlan<TChange>(toSend, leftAlone, LeftOut, PlannedIn, clock.GetUtcNow());
    }

    private InputException Refusal(PlanCheck check) => check switch
    {
        PlanCheck.Stale => new InputException(CoreTexts.ChangeStale.With(new TextValue("minutes", ChangeRules.PlanGoesStaleAfter.TotalMinutes)), CoreTexts.ChangeStaleHint.With()),
        PlanCheck.HasProblems => new InputException(CoreTexts.ChangeHasProblems.With(), CoreTexts.ChangeHasProblemsHint.With()),
        PlanCheck.NothingToChange => new InputException(CoreTexts.ChangeNothing.With()),
        PlanCheck.TooMany => new InputException(
            CoreTexts.ChangeTooMany.With(new TextValue("count", ToChange), new TextValue("limit", ChangeRules.MaxChanges)),
            CoreTexts.ChangeTooManyHint.With()),
        PlanCheck.Ready or PlanCheck.AlreadyConfirmed => new InputException(CoreTexts.ChangeConfirmed.With()),
        _ => new InputException(CoreTexts.ChangeConfirmed.With()),
    };

    private string Known(string key) => Rows.Any(row => row.Key == key)
        ? key
        : throw new InputException(CoreTexts.ChangeNoSuchRow.With(new TextValue("key", key)));

    private Plan<TChange> With(HashSet<string> leftOut) => new(Rows, PlannedAt, PlannedIn, leftOut.ToFrozenSet(StringComparer.Ordinal), gate);

    // Shared by a plan and its copies, so that leaving a row out cannot make a second confirmation.
    private sealed class ConfirmGate
    {
        private int confirmed;

        public bool Confirmed => Volatile.Read(ref confirmed) == 1;

        public bool TryConfirm() => Interlocked.Exchange(ref confirmed, 1) == 0;
    }
}
