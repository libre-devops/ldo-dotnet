using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ScheduleDayViewModelTests
{
    [TestMethod]
    public void A_chip_shows_its_day_short_and_a_screen_reader_says_it_whole()
    {
        ScheduleDayViewModel day = new(ScheduleDays.Wednesday, isOn: true);

        Assert.AreEqual((ScheduleDays.Wednesday, "Wed", "Wednesday", true), (day.Day, day.Text, day.Spoken, day.IsOn));
        Assert.AreEqual("Wednesday", day.ToString());
        Assert.IsFalse(new ScheduleDayViewModel(ScheduleDays.Sunday, isOn: false).IsOn);
    }
}
