namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the rules every change follows, and what went wrong.</summary>
public static partial class CoreTexts
{
    /// <summary>A plan holds more changes than one go allows.</summary>
    public static readonly TextEntry ChangeTooMany = new("change.too.many", "{count} changes are planned, and the most in one go is {limit}.");

    /// <summary>What to do about too many changes.</summary>
    public static readonly TextEntry ChangeTooManyHint = new("change.too.many.hint", "Leave some out, and make the rest in another go.");

    /// <summary>A plan with nothing to change.</summary>
    public static readonly TextEntry ChangeNothing = new("change.nothing", "Nothing needs changing: everything is as asked already, or left out.");

    /// <summary>A plan with rows that could not be planned.</summary>
    public static readonly TextEntry ChangeHasProblems = new("change.has.problems", "Some rows could not be planned, so nothing can be sent yet.");

    /// <summary>What to do about rows that could not be planned.</summary>
    public static readonly TextEntry ChangeHasProblemsHint = new("change.has.problems.hint", "Leave them out, or plan again.");

    /// <summary>A plan made too long ago to trust.</summary>
    public static readonly TextEntry ChangeStale = new("change.stale", "The plan was made more than {minutes} minutes ago, and things may have changed since.");

    /// <summary>What to do about a stale plan.</summary>
    public static readonly TextEntry ChangeStaleHint = new("change.stale.hint", "Plan again: it reads everything afresh.");

    /// <summary>A plan that was confirmed before.</summary>
    public static readonly TextEntry ChangeConfirmed = new("change.confirmed", "This plan has been confirmed already, so it cannot be confirmed again.");

    /// <summary>A row that does not belong to the plan.</summary>
    public static readonly TextEntry ChangeNoSuchRow = new("change.no.such.row", "The plan has no row called {key}.");

    /// <summary>Something ran out of time.</summary>
    public static readonly TextEntry ProblemTimedOut = new("problem.timed.out", "It took too long, and was given up.");

    /// <summary>What to do about something that ran out of time.</summary>
    public static readonly TextEntry ProblemTimedOutHint = new("problem.timed.out.hint", "It may have been carried out all the same: look before you try it again.");

    /// <summary>Something went wrong that the app did not expect.</summary>
    public static readonly TextEntry ProblemUnexpected = new("problem.unexpected", "Something went wrong that the app did not expect ({error}).");

    /// <summary>What to do about the unexpected.</summary>
    public static readonly TextEntry ProblemUnexpectedHint = new("problem.unexpected.hint", "Nothing else was affected. If it happens again, report it with what you were doing.");
}
