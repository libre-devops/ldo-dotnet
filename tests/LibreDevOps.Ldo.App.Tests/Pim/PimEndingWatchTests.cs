using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.MicrosoftCloud.Pim;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.App.Tests.Pim;

[TestClass]
public sealed class PimEndingWatchTests : IDisposable
{
    private static readonly DateTimeOffset Nine = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Nine);
    private readonly List<string> said = [];
    private readonly PimEndingWatch watch;
    private int changes;

    public PimEndingWatchTests()
    {
        watch = new PimEndingWatch(clock, said.Add);
        watch.Changed += (_, _) => changes++;
    }

    public void Dispose() => watch.Dispose();

    [TestMethod]
    public void A_role_is_said_to_end_ten_minutes_before_and_again_when_it_has_once_each()
    {
        watch.Watch([Ending("Security Reader", minutes: 30)]);
        Assert.IsEmpty(said);
        Assert.IsEmpty(watch.EndingSoon);

        clock.Advance(TimeSpan.FromMinutes(20));
        Assert.AreEqual("Security Reader (Entra) expires at 09:30, in 10 min. Activate it again on the PIM page if you still need it.", said.Single());
        Assert.AreEqual(("Security Reader", 1), (watch.EndingSoon.Single().Role, changes));

        // Reading the roles again says nothing new.
        watch.Watch([Ending("Security Reader", minutes: 30)]);
        clock.Advance(TimeSpan.FromMinutes(10));

        Assert.AreEqual("Security Reader (Entra) expired at 09:30.", said[^1]);
        Assert.HasCount(2, said);
        Assert.AreEqual((0, 2), (watch.EndingSoon.Count, changes));
        clock.Advance(TimeSpan.FromHours(1));
        Assert.HasCount(2, said);
    }

    [TestMethod]
    public void A_role_read_inside_the_notice_is_said_at_once_and_one_ended_already_is_not_said_at_all()
    {
        clock.AdjustTime(Nine.AddMinutes(55));
        watch.Watch([Ending("Security Reader", minutes: 60), Ending("Global Reader", minutes: 50)]);

        Assert.AreEqual("Security Reader (Entra) expires at 10:00, in 5 min. Activate it again on the PIM page if you still need it.", said.Single());
        Assert.AreEqual("Security Reader", watch.EndingSoon.Single().Role);
    }

    [TestMethod]
    public void A_role_extended_or_activated_again_is_said_again_for_its_new_end_and_one_gone_stops_its_notes()
    {
        watch.Watch([Ending("Security Reader", minutes: 8), Ending("Global Reader", minutes: 5)]);
        Assert.HasCount(2, said);
        Assert.AreEqual("Global Reader Security Reader", string.Join(' ', watch.EndingSoon.Select(role => role.Role)));

        // Global Reader was deactivated, and Security Reader activated again for an hour.
        watch.Watch([Ending("Security Reader", minutes: 75)]);
        Assert.IsEmpty(watch.EndingSoon);
        clock.Advance(TimeSpan.FromMinutes(65));

        Assert.AreEqual("Security Reader (Entra) expires at 10:15, in 10 min. Activate it again on the PIM page if you still need it.", said[^1]);
        Assert.HasCount(3, said);
    }

    [TestMethod]
    public void Once_stopped_nothing_more_is_said_and_times_are_the_persons_own()
    {
        FakeTimeProvider london = new(Nine);
        london.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("plus-two", TimeSpan.FromHours(2), "plus-two", "plus-two"));
        List<string> notes = [];
        using PimEndingWatch local = new(london, notes.Add);
        local.Watch([Ending("Security Reader", minutes: 5)]);
        Assert.StartsWith("Security Reader (Entra) expires at 11:05", notes.Single());

        local.Dispose();
        london.Advance(TimeSpan.FromMinutes(10));
        local.Watch([Ending("Global Reader", minutes: 20)]);
        Assert.HasCount(1, notes);
    }

    private static PimEnding Ending(string role, int minutes) =>
        new(RoleKey.Of(PimArea.Entra, role, "/"), role, "Entra", Nine.AddMinutes(minutes));
}
