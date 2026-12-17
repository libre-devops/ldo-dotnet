using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class TimeCellsTests
{
    private static readonly TimeZoneInfo TwoAhead = TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead");

    [TestMethod]
    [DataRow("2026-12-16T08:52:13Z", "2026-12-16 10:52:13", DisplayName = "as a step writes it")]
    [DataRow("2026-12-16T08:52:13.1234567Z", "2026-12-16 10:52:13", DisplayName = "as Defender writes it")]
    [DataRow("2026-12-16T08:52:13.5Z", "2026-12-16 10:52:13", DisplayName = "a part of a second")]
    [DataRow("2026-12-16T23:30:00Z", "2026-12-17 01:30:00", DisplayName = "into the next day")]
    public void A_time_in_utc_is_shown_in_the_zone_chosen_to_the_second(string cell, string shown) =>
        Assert.AreEqual(shown, TimeCells.Shown(cell, TwoAhead));

    [TestMethod]
    public void In_utc_a_time_is_shown_the_same_way() =>
        Assert.AreEqual("2026-12-16 08:52:13", TimeCells.Shown("2026-12-16T08:52:13Z", TimeZoneInfo.Utc));

    [TestMethod]
    [DataRow("web01.contoso.example", DisplayName = "words")]
    [DataRow("", DisplayName = "nothing")]
    [DataRow("2026-12-16", DisplayName = "a day alone")]
    [DataRow("2026-12-16T08:52:13+01:00", DisplayName = "a time with its own offset")]
    [DataRow("2026-12-16T25:52:13Z", DisplayName = "no such hour")]
    [DataRow("2026-12-16 08:52:13Z", DisplayName = "no T")]
    [DataRow("abcdefghijTklmnopqrsZ", DisplayName = "the shape of one but not one")]
    [DataRow("2026-12-16T08:52:13.12345678Z", DisplayName = "too long")]
    public void Anything_else_is_shown_as_it_is(string cell) =>
        Assert.AreEqual(cell, TimeCells.Shown(cell, TwoAhead));

    [TestMethod]
    public void It_takes_no_nulls()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => TimeCells.Shown(null!, TwoAhead));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => TimeCells.Shown("x", null!));
    }
}
