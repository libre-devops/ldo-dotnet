using System.Globalization;

namespace LibreDevOps.Ldo.App.Runs;

/// <summary>
/// A runbook this computer runs, or offers, at a time of day on the days of the week chosen, at
/// most once a day, while the app is open. Its time and days are this computer's own, whatever
/// time zone the pages show times in.
/// </summary>
/// <param name="Runbook">The runbook's id, as the settings file and My runbooks key it, such as windows-11-daily-checks.</param>
/// <param name="At">The time of day from which it is due.</param>
/// <param name="Days">The days of the week it runs on: one at least.</param>
/// <param name="Done">The day it last ran or was offered; null before the first.</param>
/// <param name="Starts">The first day it may run, when it was set after its time: a choice never runs anything there and then. Null when it may run today.</param>
public sealed record Schedule(string Runbook, TimeOnly At, ScheduleDays Days, DateOnly? Done = null, DateOnly? Starts = null)
{
    private static readonly string[] Shapes = ["H:mm", "HH:mm"];

    /// <summary>The time offered for a new schedule.</summary>
    public static TimeOnly DefaultAt { get; } = new(8, 0);

    /// <summary>The time as a person writes it, such as 08:00.</summary>
    public string AtText => At.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>A time of day as typed, such as 8:00 or 08:30, or null when it is not one.</summary>
    /// <param name="text">What was typed.</param>
    /// <returns>The time, or null.</returns>
    public static TimeOnly? TimeOf(string? text) =>
        TimeOnly.TryParseExact(text?.Trim(), Shapes, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly at) ? at : null;

    /// <summary>The day of the week as a schedule's days hold it.</summary>
    /// <param name="day">The day.</param>
    /// <returns>Its flag.</returns>
    public static ScheduleDays DayOf(DayOfWeek day) => (ScheduleDays)(1 << (((int)day + 6) % 7));

    /// <summary>Whether it runs on a day's day of the week.</summary>
    /// <param name="day">The day.</param>
    /// <returns>Whether that day is one of its days.</returns>
    public bool RunsOn(DateOnly day) => (Days & DayOf(day.DayOfWeek)) != ScheduleDays.None;

    /// <summary>Whether it is due now: one of its days, its time come, not done today, and not set after its time today.</summary>
    /// <param name="today">The day it is.</param>
    /// <param name="now">The time of day it is.</param>
    /// <returns>Whether to run or offer it now.</returns>
    public bool IsDue(DateOnly today, TimeOnly now) => MayRun(today) && now >= At;

    /// <summary>The next day it will run or be offered, today included while it has not been; null when it has no day.</summary>
    /// <param name="today">The day it is.</param>
    /// <returns>The day, or null.</returns>
    public DateOnly? NextDay(DateOnly today)
    {
        // A week on, at most: the same day of the week, once today is done.
        for (int ahead = 0; ahead <= 7; ahead++)
        {
            DateOnly day = today.AddDays(ahead);
            if (MayRun(day))
            {
                return day;
            }
        }

        return null;
    }

    private bool MayRun(DateOnly day) => RunsOn(day) && Done != day && (Starts is not { } starts || day >= starts);
}
