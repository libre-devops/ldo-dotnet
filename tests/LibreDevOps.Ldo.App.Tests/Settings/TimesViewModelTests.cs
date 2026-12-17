using LibreDevOps.Ldo.App.Settings;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Settings;

[TestClass]
public sealed class TimesViewModelTests
{
    private static readonly TimeZoneInfo TwoAhead = TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "(UTC+02:00) Two ahead", "two-ahead");

    private readonly FakeTimeProvider inner = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly List<TimesChoice> kept = [];

    public TimesViewModelTests() => inner.SetLocalTimeZone(TwoAhead);

    [TestMethod]
    public void It_offers_windows_zone_or_utc_says_which_zone_windows_has_and_starts_on_the_clocks()
    {
        TimesViewModel times = new(new ShownClock(inner, TimesChoice.Utc), kept.Add);

        Assert.AreEqual("Local time UTC", string.Join(' ', times.Options.Select(option => option.Name)));
        Assert.AreEqual((TimesChoice.Utc, false, true), (times.Chosen, times.Options[0].IsChosen, times.Options[1].IsChosen));
        StringAssert.StartsWith(times.About, "Local time uses this device's time zone ((UTC+02:00) Two ahead).", StringComparison.Ordinal);
        Assert.IsEmpty(kept);
    }

    [TestMethod]
    public void A_choice_is_applied_to_the_clock_at_once_and_kept_and_the_same_choice_again_keeps_nothing()
    {
        ShownClock clock = new(inner);
        TimesViewModel times = new(clock, kept.Add);
        List<string?> changed = [];
        times.Options[1].PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        times.Options[1].IsChosen = true;
        Assert.AreEqual(TimeZoneInfo.Utc, clock.LocalTimeZone);
        times.Options[1].IsChosen = true;
        times.Options[0].IsChosen = true;

        Assert.AreEqual((TwoAhead, "Utc System"), (clock.LocalTimeZone, string.Join(' ', kept)));
        Assert.Contains(nameof(LookOption<>.IsChosen), changed);
    }

    [TestMethod]
    public void With_nowhere_to_keep_it_a_choice_still_applies()
    {
        ShownClock clock = new(inner);

        new TimesViewModel(clock).Chosen = TimesChoice.Utc;

        Assert.AreEqual(TimesChoice.Utc, clock.Times);
    }

    [TestMethod]
    public void It_takes_no_null_clock() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new TimesViewModel(null!));
}
