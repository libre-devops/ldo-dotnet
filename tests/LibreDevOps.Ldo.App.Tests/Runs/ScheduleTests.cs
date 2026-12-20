using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ScheduleTests
{
    // A Thursday.
    private static readonly DateOnly Thursday = new(2026, 12, 17);

    [TestMethod]
    [DataRow("08:00", 8, 0)]
    [DataRow(" 8:30 ", 8, 30)]
    [DataRow("23:59", 23, 59)]
    [DataRow("0:05", 0, 5)]
    public void A_time_of_day_is_read_as_typed(string text, int hour, int minute) =>
        Assert.AreEqual(new TimeOnly(hour, minute), Schedule.TimeOf(text));

    [TestMethod]
    [DataRow("24:00")]
    [DataRow("8")]
    [DataRow("8.30")]
    [DataRow("08:00:00")]
    [DataRow("8am")]
    [DataRow("")]
    [DataRow(null)]
    public void Anything_else_is_not_a_time(string? text) =>
        Assert.IsNull(Schedule.TimeOf(text));

    [TestMethod]
    public void Its_time_is_written_with_two_figures_and_a_new_one_is_at_eight()
    {
        Assert.AreEqual("06:05", new Schedule("daily", new TimeOnly(6, 5), ScheduleDays.Weekdays).AtText);
        Assert.AreEqual(new TimeOnly(8, 0), Schedule.DefaultAt);
    }

    [TestMethod]
    [DataRow(DayOfWeek.Monday, ScheduleDays.Monday)]
    [DataRow(DayOfWeek.Thursday, ScheduleDays.Thursday)]
    [DataRow(DayOfWeek.Saturday, ScheduleDays.Saturday)]
    [DataRow(DayOfWeek.Sunday, ScheduleDays.Sunday)]
    public void A_day_of_the_week_is_its_own_flag(DayOfWeek day, ScheduleDays flag) =>
        Assert.AreEqual(flag, Schedule.DayOf(day));

    [TestMethod]
    public void It_is_due_on_its_days_from_its_time_until_it_is_done()
    {
        Schedule schedule = new("daily", new TimeOnly(8, 0), ScheduleDays.Weekdays);

        Assert.IsFalse(schedule.IsDue(Thursday, new TimeOnly(7, 59)), "Not before its time.");
        Assert.IsTrue(schedule.IsDue(Thursday, new TimeOnly(8, 0)));
        Assert.IsTrue(schedule.IsDue(Thursday, new TimeOnly(23, 0)), "Any time after it that day.");
        Assert.IsFalse((schedule with { Done = Thursday }).IsDue(Thursday, new TimeOnly(9, 0)), "Once a day.");
        Assert.IsTrue((schedule with { Done = Thursday.AddDays(-1) }).IsDue(Thursday, new TimeOnly(9, 0)));
        Assert.IsFalse(schedule.IsDue(Thursday.AddDays(2), new TimeOnly(9, 0)), "Not on a Saturday.");
    }

    [TestMethod]
    public void One_set_after_its_time_starts_on_its_first_day()
    {
        Schedule schedule = new("daily", new TimeOnly(8, 0), ScheduleDays.EveryDay, Starts: Thursday.AddDays(1));

        Assert.IsFalse(schedule.IsDue(Thursday, new TimeOnly(9, 0)));
        Assert.IsTrue(schedule.IsDue(Thursday.AddDays(1), new TimeOnly(9, 0)));
        Assert.AreEqual(Thursday.AddDays(1), schedule.NextDay(Thursday));
    }

    [TestMethod]
    public void Its_next_day_is_the_first_of_its_days_not_done()
    {
        Schedule weekdays = new("daily", new TimeOnly(8, 0), ScheduleDays.Weekdays);
        Schedule thursdays = new("weekly", new TimeOnly(8, 0), ScheduleDays.Thursday, Done: Thursday);

        Assert.AreEqual(Thursday, weekdays.NextDay(Thursday));
        Assert.AreEqual(Thursday.AddDays(1), (weekdays with { Done = Thursday }).NextDay(Thursday));
        Assert.AreEqual(Thursday.AddDays(4), (weekdays with { Done = Thursday }).NextDay(Thursday.AddDays(2)), "Saturday's next is Monday.");
        Assert.AreEqual(Thursday.AddDays(7), thursdays.NextDay(Thursday), "Done today: a week on.");
        Assert.IsNull(new Schedule("never", new TimeOnly(8, 0), ScheduleDays.None).NextDay(Thursday));
    }
}
