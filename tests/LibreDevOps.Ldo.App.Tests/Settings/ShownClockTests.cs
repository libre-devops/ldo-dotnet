using LibreDevOps.Ldo.App.Settings;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class ShownClockTests
{
    private static readonly TimeZoneInfo TwoAhead = TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead");

    private readonly FakeTimeProvider inner = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));

    public ShownClockTests() => inner.SetLocalTimeZone(TwoAhead);

    [TestMethod]
    public void Times_are_shown_in_this_computers_zone_until_utc_is_chosen_and_back()
    {
        ShownClock clock = new(inner);
        Assert.AreEqual((TimesChoice.System, TwoAhead, TwoAhead), (clock.Times, clock.LocalTimeZone, clock.ComputerZone));

        clock.Times = TimesChoice.Utc;
        Assert.AreEqual((TimesChoice.Utc, TimeZoneInfo.Utc, TwoAhead), (clock.Times, clock.LocalTimeZone, clock.ComputerZone));
        Assert.AreEqual(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero), clock.GetLocalNow());

        clock.Times = TimesChoice.System;
        Assert.AreEqual(new DateTimeOffset(2026, 12, 17, 11, 0, 0, TimeSpan.FromHours(2)), clock.GetLocalNow());
    }

    [TestMethod]
    public void The_time_now_waits_and_timestamps_are_the_clocks_it_wraps()
    {
        ShownClock clock = new(inner, TimesChoice.Utc);
        int fired = 0;
        using ITimer timer = clock.CreateTimer(_ => fired++, null, TimeSpan.FromMinutes(1), Timeout.InfiniteTimeSpan);
        long before = clock.GetTimestamp();

        inner.Advance(TimeSpan.FromMinutes(1));

        Assert.AreEqual((1, inner.GetUtcNow(), inner.TimestampFrequency), (fired, clock.GetUtcNow(), clock.TimestampFrequency));
        Assert.AreEqual(TimeSpan.FromMinutes(1), clock.GetElapsedTime(before));
    }

    [TestMethod]
    public void It_takes_no_null_clock() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new ShownClock(null!));
}
