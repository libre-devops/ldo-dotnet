using LibreDevOps.Ldo.App.Runs;

namespace LibreDevOps.Ldo.App.Tests.Runs;

[TestClass]
public sealed class ShiftStartTests
{
    [TestMethod]
    [DataRow("08:00", 8, 0)]
    [DataRow(" 8:30 ", 8, 30)]
    [DataRow("23:59", 23, 59)]
    [DataRow("0:05", 0, 5)]
    public void A_time_of_day_is_read_as_typed(string text, int hour, int minute) =>
        Assert.AreEqual(new TimeOnly(hour, minute), ShiftStart.TimeOf(text));

    [TestMethod]
    [DataRow("24:00")]
    [DataRow("8")]
    [DataRow("8.30")]
    [DataRow("08:00:00")]
    [DataRow("8am")]
    [DataRow("")]
    [DataRow(null)]
    public void Anything_else_is_not_a_time(string? text) =>
        Assert.IsNull(ShiftStart.TimeOf(text));

    [TestMethod]
    public void Off_has_no_runbook_and_eight_in_the_morning()
    {
        Assert.AreEqual((false, "08:00", null), (ShiftStart.Off.IsOn, ShiftStart.Off.AtText, ShiftStart.Off.Done));
        Assert.IsTrue(new ShiftStart("runs/daily", new TimeOnly(6, 5)).IsOn);
        Assert.AreEqual("06:05", new ShiftStart("runs/daily", new TimeOnly(6, 5)).AtText);
    }
}
