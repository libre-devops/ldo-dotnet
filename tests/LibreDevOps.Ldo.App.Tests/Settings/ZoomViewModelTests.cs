using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ZoomViewModelTests
{
    [TestMethod]
    public void Each_step_is_a_tenth_kept_as_it_changes_and_stops_at_each_end()
    {
        List<double> kept = [];
        ZoomViewModel zoom = new(1.0, kept.Add);
        Assert.AreEqual(("100%", false), (zoom.LevelText, zoom.ResetCommand.CanExecute(null)));

        for (int i = 0; i < 15; i++)
        {
            zoom.ZoomInCommand.Execute(null);
        }

        Assert.AreEqual((2.0, "200%", false), (zoom.Level, zoom.LevelText, zoom.ZoomInCommand.CanExecute(null)));
        Assert.HasCount(10, kept);
        Assert.AreEqual(1.1, kept[0]);

        zoom.ResetCommand.Execute(null);
        zoom.ZoomOutCommand.Execute(null);
        zoom.ZoomOutCommand.Execute(null);
        zoom.ZoomOutCommand.Execute(null);
        Assert.AreEqual((0.8, "80%", false), (zoom.Level, zoom.LevelText, zoom.ZoomOutCommand.CanExecute(null)));
        Assert.AreEqual(0.8, kept[^1]);
    }

    [TestMethod]
    [DataRow(1.234, 1.2)]
    [DataRow(0.1, 0.8)]
    [DataRow(9.0, 2.0)]
    [DataRow(double.NaN, 1.0)]
    [DataRow(double.PositiveInfinity, 1.0)]
    public void A_zoom_kept_is_held_to_whole_tenths_between_the_ends(double kept, double level) =>
        Assert.AreEqual(level, new ZoomViewModel(kept).Level);
}
