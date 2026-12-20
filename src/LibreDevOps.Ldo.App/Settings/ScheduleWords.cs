using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>How a schedule is said on the Settings page: its days, each day's names, and when it next runs.</summary>
public static class ScheduleWords
{
    // The week Monday first, each day with its short name (its chip's) and its full one.
    private static readonly (ScheduleDays Day, TextEntry Short, TextEntry Full)[] Names =
    [
        (ScheduleDays.Monday, AppTexts.SchedulesMon, AppTexts.SchedulesMonday),
        (ScheduleDays.Tuesday, AppTexts.SchedulesTue, AppTexts.SchedulesTuesday),
        (ScheduleDays.Wednesday, AppTexts.SchedulesWed, AppTexts.SchedulesWednesday),
        (ScheduleDays.Thursday, AppTexts.SchedulesThu, AppTexts.SchedulesThursday),
        (ScheduleDays.Friday, AppTexts.SchedulesFri, AppTexts.SchedulesFriday),
        (ScheduleDays.Saturday, AppTexts.SchedulesSat, AppTexts.SchedulesSaturday),
        (ScheduleDays.Sunday, AppTexts.SchedulesSun, AppTexts.SchedulesSunday),
    ];

    /// <summary>The days of the week, Monday first, as the day chips are laid out.</summary>
    public static IReadOnlyList<ScheduleDays> Week { get; } = [.. Names.Select(name => name.Day)];

    /// <summary>A day's short name, as its chip says it, such as Mon.</summary>
    /// <param name="day">One day.</param>
    /// <returns>Its short name.</returns>
    public static string ShortName(ScheduleDays day) => Names.Single(name => name.Day == day).Short.Format();

    /// <summary>A day's full name, as a screen reader says its chip and the next run names it, such as Monday.</summary>
    /// <param name="day">One day.</param>
    /// <returns>Its full name.</returns>
    public static string FullName(ScheduleDays day) => Names.Single(name => name.Day == day).Full.Format();

    /// <summary>A schedule's days as its row shows them: Every day, three days or more in a row as Mon to Fri, and the rest by name, such as Mon to Wed, Fri.</summary>
    /// <param name="days">The days.</param>
    /// <returns>The words.</returns>
    public static string Days(ScheduleDays days)
    {
        if ((days & ScheduleDays.EveryDay) == ScheduleDays.EveryDay)
        {
            return AppTexts.SchedulesEveryDay.Format();
        }

        // Each run of days in a row, Monday first: no run goes round from Sunday to Monday.
        List<string> said = [];
        int first = 0;
        while (first < Week.Count)
        {
            int last = first;
            while (last < Week.Count && (days & Week[last]) != ScheduleDays.None)
            {
                last++;
            }

            // The days from first up to, not including, last are a run: none when first is not chosen.
            if (last - first >= 3)
            {
                said.Add(AppTexts.SchedulesDayRange.Format(new TextValue("first", ShortName(Week[first])), new TextValue("last", ShortName(Week[last - 1]))));
            }
            else
            {
                said.AddRange(Week.Skip(first).Take(last - first).Select(ShortName));
            }

            first = last + 1;
        }

        return string.Join(", ", said);
    }

    /// <summary>When a schedule next runs or is offered: today at 08:00, tomorrow at 08:00, Friday at 16:30, or next Monday at 09:00 a week on.</summary>
    /// <param name="schedule">The schedule.</param>
    /// <param name="today">The day it is, in this computer's time.</param>
    /// <returns>The words; empty when it has no day.</returns>
    public static string Next(Schedule schedule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        if (schedule.NextDay(today) is not { } day)
        {
            return string.Empty;
        }

        TextValue at = new("at", schedule.AtText);
        TextValue named = new("day", FullName(Schedule.DayOf(day.DayOfWeek)));
        return (day.DayNumber - today.DayNumber) switch
        {
            0 => AppTexts.SchedulesNextToday.Format(at),
            1 => AppTexts.SchedulesNextTomorrow.Format(at),
            7 => AppTexts.SchedulesNextWeek.Format(named, at),
            _ => AppTexts.SchedulesNextDay.Format(named, at),
        };
    }
}
