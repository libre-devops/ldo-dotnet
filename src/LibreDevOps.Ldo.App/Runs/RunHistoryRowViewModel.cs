using System.Globalization;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>How a kept run reads in a runbook page's list of last runs.</summary>
public sealed class RunHistoryRowViewModel
{
    /// <summary>What a screen reader says for it as a line of a list.</summary>
    /// <returns>Its words.</returns>
    public override string ToString() => AppTexts.SpokenRun.Format(new TextValue("when", WhenText), new TextValue("time", TimeText), new TextValue("outcome", OutcomeText));

    /// <summary>Makes the row for a kept run.</summary>
    /// <param name="run">The run.</param>
    /// <param name="stepNames">The name of each of the runbook's steps, by id: a step since taken out keeps its id.</param>
    /// <param name="clock">Tells the time and the person's time zone: a daily check is about their day, not UTC's.</param>
    public RunHistoryRowViewModel(RunRecord run, IReadOnlyDictionary<string, string> stepNames, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(stepNames);
        ArgumentNullException.ThrowIfNull(clock);
        Run = run;
        WhenText = When(run.Started, clock);
        TimeText = Time(run.Started, clock);
        IsToday = Day(run.Started, clock) == Day(clock.GetUtcNow(), clock);
        OutcomeText = run.ToRun == 0
            ? AppTexts.RunsHistoryNoneRan.Format()
            : run.AllDone
                ? AppTexts.RunsHistoryAllDone.FormatCount(run.ToRun)
                : AppTexts.RunsHistorySomeDone.FormatCount(run.ToRun, new TextValue("done", run.Done));
        OffText = string.Join(
            ", ",
            new[]
            {
                run.TurnedOff > 0 ? AppTexts.RunsHistoryOff.Format(new TextValue("off", run.TurnedOff)) : string.Empty,
                run.NotNeeded > run.SkippedChecks ? AppTexts.RunsHistoryNotNeeded.Format(new TextValue("count", run.NotNeeded - run.SkippedChecks)) : string.Empty,
                run.SkippedChecks > 0 ? AppTexts.RunsHistorySkippedChecks.FormatCount(run.SkippedChecks) : string.Empty,
            }.Where(part => part.Length > 0));
        TookText = AppTexts.RunsHistoryTook.Format(new TextValue("seconds", Math.Round(run.Took.TotalSeconds, 1)));
        AgainText = run.Again ? AppTexts.RunsHistoryAgain.Format() : string.Empty;
        IsStopped = run.Steps.Any(step => step.State is StepState.Stopped or StepState.Waiting);
        StoppedText = IsStopped ? AppTexts.RunsHistoryStopped.Format() : string.Empty;
        LookText = run.ToLookAt > 0 ? AppTexts.RunsHistoryLook.Format(new TextValue("looks", run.ToLookAt)) : string.Empty;
        ProblemText = run.Steps.FirstOrDefault(step => step.State == StepState.Failed) is StepRecord failed
            ? AppTexts.RunsHistoryFailed.Format(new TextValue("step", stepNames.GetValueOrDefault(failed.StepId, failed.StepId)), new TextValue("problem", failed.Problem ?? string.Empty))
            : string.Empty;
    }

    /// <summary>The run.</summary>
    public RunRecord Run { get; }

    /// <summary>When it started, in the person's own time: today, yesterday, or the day.</summary>
    public string WhenText { get; }

    /// <summary>The time of day it started, in the person's own time.</summary>
    public string TimeText { get; }

    /// <summary>Whether it started today, in the person's own time.</summary>
    public bool IsToday { get; }

    /// <summary>How many steps succeeded.</summary>
    public string OutcomeText { get; }

    /// <summary>Whether every step succeeded.</summary>
    public bool AllDone => Run.AllDone;

    /// <summary>Whether a step failed.</summary>
    public bool HasFailure => ProblemText.Length > 0;

    /// <summary>How many steps found something to look at, in words, or empty.</summary>
    public string LookText { get; }

    /// <summary>Whether steps found something to look at.</summary>
    public bool HasLook => LookText.Length > 0;

    /// <summary>How many steps were turned off, had their condition not met, or were manual checks skipped, in words, or empty.</summary>
    public string OffText { get; }

    /// <summary>Whether steps were turned off, had their condition not met, or were manual checks skipped.</summary>
    public bool HasOff => OffText.Length > 0;

    /// <summary>How long it took.</summary>
    public string TookText { get; }

    /// <summary>Says that it ran again only what was left over, or nothing.</summary>
    public string AgainText { get; }

    /// <summary>Whether it ran again only what was left over.</summary>
    public bool IsAgain => Run.Again;

    /// <summary>Whether the person stopped it part way.</summary>
    public bool IsStopped { get; }

    /// <summary>Says that the person stopped it, or nothing.</summary>
    public string StoppedText { get; }

    /// <summary>The first step that failed and why, or nothing.</summary>
    public string ProblemText { get; }

    /// <summary>When a run started, in the words a summary uses.</summary>
    /// <param name="started">When it started.</param>
    /// <param name="clock">Tells the time and the time zone.</param>
    /// <returns>Today, yesterday or the day, with the time.</returns>
    public static string When(DateTimeOffset started, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        DateTimeOffset local = TimeZoneInfo.ConvertTime(started, clock.LocalTimeZone);
        TextValue time = new("time", Time(started, clock));
        int daysAgo = Day(clock.GetUtcNow(), clock).DayNumber - Day(started, clock).DayNumber;
        return daysAgo switch
        {
            0 => AppTexts.RunsWhenToday.Format(time),
            1 => AppTexts.RunsWhenYesterday.Format(time),
            _ => AppTexts.RunsWhenDate.Format(new TextValue("date", local.ToString("ddd d MMM", CultureInfo.InvariantCulture)), time),
        };
    }

    private static string Time(DateTimeOffset when, TimeProvider clock) =>
        TimeZoneInfo.ConvertTime(when, clock.LocalTimeZone).ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The day a time falls on, in the person's own time.</summary>
    /// <param name="when">The time.</param>
    /// <param name="clock">Tells the time zone.</param>
    /// <returns>The day.</returns>
    public static DateOnly Day(DateTimeOffset when, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(when, clock.LocalTimeZone).DateTime);
    }
}
