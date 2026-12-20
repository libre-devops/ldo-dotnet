using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ScheduleWordsTests
{
    // A Thursday.
    private static readonly DateOnly Thursday = new(2026, 12, 17);

    private static readonly TimeOnly Eight = new(8, 0);

    [TestMethod]
    [DataRow(ScheduleDays.EveryDay, "Every day")]
    [DataRow(ScheduleDays.Weekdays, "Mon to Fri")]
    [DataRow(ScheduleDays.Monday, "Mon")]
    [DataRow(ScheduleDays.Monday | ScheduleDays.Tuesday, "Mon, Tue")]
    [DataRow(ScheduleDays.Monday | ScheduleDays.Wednesday | ScheduleDays.Friday, "Mon, Wed, Fri")]
    [DataRow(ScheduleDays.Monday | ScheduleDays.Tuesday | ScheduleDays.Wednesday | ScheduleDays.Friday, "Mon to Wed, Fri")]
    [DataRow(ScheduleDays.Thursday | ScheduleDays.Friday | ScheduleDays.Saturday | ScheduleDays.Sunday, "Thu to Sun")]
    [DataRow(ScheduleDays.Weekdays | ScheduleDays.Saturday, "Mon to Sat")]
    [DataRow(ScheduleDays.Saturday | ScheduleDays.Sunday, "Sat, Sun")]
    [DataRow(ScheduleDays.Sunday | ScheduleDays.Monday, "Mon, Sun")]
    [DataRow(ScheduleDays.None, "")]
    public void Days_are_said_as_a_row_shows_them(ScheduleDays days, string said) =>
        Assert.AreEqual(said, ScheduleWords.Days(days));

    [TestMethod]
    public void The_week_starts_on_Monday_and_each_day_has_a_short_name_and_a_full_one()
    {
        Assert.AreEqual("Mon Tue Wed Thu Fri Sat Sun", string.Join(' ', ScheduleWords.Week.Select(ScheduleWords.ShortName)));
        Assert.AreEqual("Monday Tuesday Wednesday Thursday Friday Saturday Sunday", string.Join(' ', ScheduleWords.Week.Select(ScheduleWords.FullName)));
    }

    [TestMethod]
    public void The_next_run_is_today_tomorrow_a_day_this_week_or_the_same_day_next_week()
    {
        Assert.AreEqual("today at 08:00", ScheduleWords.Next(new Schedule("daily", Eight, ScheduleDays.Weekdays), Thursday));
        Assert.AreEqual("tomorrow at 08:00", ScheduleWords.Next(new Schedule("daily", Eight, ScheduleDays.Weekdays, Thursday), Thursday));
        Assert.AreEqual("Monday at 08:00", ScheduleWords.Next(new Schedule("weekly", Eight, ScheduleDays.Monday), Thursday));
        Assert.AreEqual("next Thursday at 08:00", ScheduleWords.Next(new Schedule("weekly", Eight, ScheduleDays.Thursday, Thursday), Thursday));
        Assert.AreEqual("tomorrow at 16:30", ScheduleWords.Next(new Schedule("daily", new TimeOnly(16, 30), ScheduleDays.EveryDay, Starts: Thursday.AddDays(1)), Thursday));
    }

    [TestMethod]
    public void A_schedule_with_no_day_has_no_next_run()
    {
        Assert.AreEqual(string.Empty, ScheduleWords.Next(new Schedule("never", Eight, ScheduleDays.None), Thursday));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => ScheduleWords.Next(null!, Thursday));
    }
}
