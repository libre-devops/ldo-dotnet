namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: the rules every change follows, and what went wrong.</summary>
public static partial class CoreTexts
{
    /// <summary>A plan holds more changes than one go allows.</summary>
    public static readonly TextEntry ChangeTooMany = new("change.too.many", "Too many changes: {count} planned, the maximum is {limit}.");

    /// <summary>What to do about too many changes.</summary>
    public static readonly TextEntry ChangeTooManyHint = new("change.too.many.hint", "Remove some and apply them in a separate batch.");

    /// <summary>A plan with nothing to change.</summary>
    public static readonly TextEntry ChangeNothing = new("change.nothing", "No changes to apply. Everything is already in the requested state or excluded.");

    /// <summary>A plan with rows that could not be planned.</summary>
    public static readonly TextEntry ChangeHasProblems = new("change.has.problems", "Couldn't apply the plan: some rows have errors.");

    /// <summary>What to do about rows that could not be planned.</summary>
    public static readonly TextEntry ChangeHasProblemsHint = new("change.has.problems.hint", "Remove those rows, or review the plan again.");

    /// <summary>A plan made too long ago to trust.</summary>
    public static readonly TextEntry ChangeStale = new("change.stale", "The plan is more than {minutes} minutes old and may be out of date.");

    /// <summary>What to do about a stale plan.</summary>
    public static readonly TextEntry ChangeStaleHint = new("change.stale.hint", "Review the plan again to reload the current state.");

    /// <summary>A plan that was confirmed before.</summary>
    public static readonly TextEntry ChangeConfirmed = new("change.confirmed", "This plan has already been confirmed.");

    /// <summary>A row that does not belong to the plan.</summary>
    public static readonly TextEntry ChangeNoSuchRow = new("change.no.such.row", "Row {key} isn't in the plan.");

    /// <summary>A runbook step that changes something and can't show in a preview what it would send.</summary>
    public static readonly TextEntry StepNotPreviewed = new("step.not.previewed", "Not sent. This step can't show a preview of its changes.");

    /// <summary>Something ran out of time.</summary>
    public static readonly TextEntry ProblemTimedOut = new("problem.timed.out", "The operation timed out.");

    /// <summary>What to do about something that ran out of time.</summary>
    public static readonly TextEntry ProblemTimedOutHint = new("problem.timed.out.hint", "It may have been applied anyway. Check the current state before you retry.");

    /// <summary>Something went wrong that the app did not expect.</summary>
    public static readonly TextEntry ProblemUnexpected = new("problem.unexpected", "Unexpected error ({error}).");

    /// <summary>What to do about the unexpected.</summary>
    public static readonly TextEntry ProblemUnexpectedHint = new("problem.unexpected.hint", "Nothing else was affected. If this happens again, report it with the steps that led to it.");
}
