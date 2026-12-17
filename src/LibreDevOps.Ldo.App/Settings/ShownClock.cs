namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The app's clock as its pages show the time: the clock it wraps for the time now and for
/// waits, and the time zone the person chose for times shown, this computer's or UTC. Pages take
/// their times' zone from <see cref="TimeProvider.LocalTimeZone" />, so giving them this clock is
/// what makes them follow the choice.
/// </summary>
public sealed class ShownClock : TimeProvider
{
    private readonly TimeProvider inner;
    private volatile bool utc;

    /// <summary>Wraps a clock.</summary>
    /// <param name="inner">The clock: the time now, waits, and this computer's time zone.</param>
    /// <param name="times">The time zone times are shown in.</param>
    public ShownClock(TimeProvider inner, TimesChoice times = TimesChoice.System)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        utc = times == TimesChoice.Utc;
    }

    /// <summary>The time zone times are shown in; a change shows in what is made from then on.</summary>
    public TimesChoice Times
    {
        get => utc ? TimesChoice.Utc : TimesChoice.System;
        set => utc = value == TimesChoice.Utc;
    }

    /// <summary>This computer's own time zone, whichever is chosen for times shown.</summary>
    public TimeZoneInfo ComputerZone => inner.LocalTimeZone;

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => utc ? TimeZoneInfo.Utc : inner.LocalTimeZone;

    /// <inheritdoc />
    public override long TimestampFrequency => inner.TimestampFrequency;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

    /// <inheritdoc />
    public override long GetTimestamp() => inner.GetTimestamp();

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        inner.CreateTimer(callback, state, dueTime, period);
}
