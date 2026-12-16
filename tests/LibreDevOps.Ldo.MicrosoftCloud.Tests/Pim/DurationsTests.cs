using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.Pim;

[TestClass]
public sealed class DurationsTests
{
    [TestMethod]
    [DataRow("8h", 480.0)]
    [DataRow(" 30m ", 30.0)]
    [DataRow("1h30m", 90.0)]
    [DataRow("1h 30m", 90.0)]
    [DataRow("PT8H", 480.0)]
    [DataRow("pt90m", 90.0)]
    [DataRow("PT1H30M", 90.0)]
    [DataRow("P1D", 1440.0)]
    [DataRow("90s", 1.5)]
    [DataRow("7D", 10080.0)]
    [DataRow("8h\n", 480.0)]
    public void A_duration_a_person_types_is_read(string text, double minutes) =>
        Assert.AreEqual(TimeSpan.FromMinutes(minutes), Durations.Parse(text));

    [TestMethod]
    [DataRow("8", "'8' has no unit.")]
    [DataRow(" 30 ", "' 30 ' has no unit.")]
    [DataRow("soon", "Cannot read the duration 'soon'.")]
    [DataRow("P", "Cannot read the duration 'P'.")]
    [DataRow("PT", "Cannot read the duration 'PT'.")]
    [DataRow("8 hours", "Cannot read the duration '8 hours'.")]
    [DataRow("", "Cannot read the duration ''.")]
    [DataRow("P1Y", "Cannot read the duration 'P1Y'.")]
    [DataRow("99999999999999999999h", "Cannot read the duration '99999999999999999999h'.")]
    [DataRow("9999999999999d", "Cannot read the duration '9999999999999d'.")]
    [DataRow("8h\n1h", "Cannot read the duration '8h\n1h'.")]
    [DataRow("0h", "The duration '0h' must be more than zero.")]
    public void Text_that_is_not_a_duration_is_refused_with_how_to_write_one(string text, string message)
    {
        InputException error = Assert.ThrowsExactly<InputException>(() => Durations.Parse(text));

        Assert.AreEqual(message, error.Message);
        Assert.AreEqual("Use, for example, 8h, 30m or 1h30m.", error.Hint?.ToString());
    }

    [TestMethod]
    [DataRow("PT0S", 0.0)]
    [DataRow("PT8H", 480.0)]
    [DataRow(" P1DT2H ", 1560.0)]
    public void Settings_durations_are_read_as_iso_and_zero_counts(string text, double minutes)
    {
        Assert.IsTrue(Durations.TryParseIso(text, out TimeSpan span));
        Assert.AreEqual(TimeSpan.FromMinutes(minutes), span);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("8h")]
    [DataRow("PT")]
    [DataRow("P99999999999999999999D")]
    public void Settings_text_that_is_not_iso_is_not_a_duration(string? text) =>
        Assert.IsFalse(Durations.TryParseIso(text, out _));

    [TestMethod]
    [DataRow(480.0, "PT8H")]
    [DataRow(30.0, "PT30M")]
    [DataRow(90.0, "PT1H30M")]
    [DataRow(1440.0, "PT24H")]
    [DataRow(1800.0, "PT30H")]
    [DataRow(0.0, "PT0M")]
    public void A_duration_is_sent_in_hours_and_minutes(double minutes, string iso) =>
        Assert.AreEqual(iso, Durations.ToIso(TimeSpan.FromMinutes(minutes)));

    [TestMethod]
    [DataRow("PT8H", "8h")]
    [DataRow("PT1H30M", "1h 30m")]
    [DataRow("P1DT2H", "1d 2h")]
    [DataRow("PT90S", "1m 30s")]
    [DataRow("PT0S", "0m")]
    [DataRow("", "-")]
    [DataRow(null, "-")]
    [DataRow("whenever", "whenever")]
    public void A_duration_is_shown_the_short_way(string? iso, string shown) =>
        Assert.AreEqual(shown, Durations.Show(iso));

    [TestMethod]
    [DataRow(480.0, "8h")]
    [DataRow(1440.0, "1d")]
    [DataRow(90.0, "90m")]
    [DataRow(1.5, "90s")]
    public void The_longest_allowed_is_written_in_its_largest_whole_unit(double minutes, string text) =>
        Assert.AreEqual(text, Durations.Largest(TimeSpan.FromMinutes(minutes)));
}
