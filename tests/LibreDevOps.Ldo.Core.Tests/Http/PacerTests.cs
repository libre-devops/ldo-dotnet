using LibreDevOps.Ldo.Core.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class PacerTests
{
    private const string Hunt = "/v1.0/security/runHuntingQuery";
    private readonly FakeTimeProvider clock = new();

    [TestMethod]
    public async Task A_request_over_a_limit_waits_until_the_oldest_it_counted_has_left_the_window()
    {
        Pacer pacer = Paced(new PaceRule("hunting", 2, TimeSpan.FromMinutes(1), ["/security/runHuntingQuery"]));
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();
        clock.Advance(TimeSpan.FromSeconds(10));
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();

        Task<Pacer.Turn> third = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(49));
        Assert.IsFalse(third.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(1));

        using Pacer.Turn turn = await third;
        Assert.AreEqual(TimeSpan.FromSeconds(50), turn.Waited);
    }

    [TestMethod]
    public async Task A_limit_holds_back_only_the_paths_it_covers()
    {
        Pacer pacer = Paced(new PaceRule("hunting", 1, TimeSpan.FromMinutes(1), ["/security/runHuntingQuery"]));
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();

        Task<Pacer.Turn> hunt = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        Task<Pacer.Turn> incidents = pacer.TakeTurnAsync("/v1.0/security/incidents", "/V1.0/SECURITY/INCIDENTS", CancellationToken.None);

        Assert.IsTrue(incidents.IsCompletedSuccessfully);
        Assert.IsFalse(hunt.IsCompleted);
        (await incidents).Dispose();
    }

    [TestMethod]
    public async Task A_limit_on_each_operation_counts_each_template_on_its_own()
    {
        Pacer pacer = Paced(new PaceRule("each", 1, TimeSpan.FromMinutes(1), eachOperation: true));
        (await pacer.TakeTurnAsync("/api/machines", "/api/machines", CancellationToken.None)).Dispose();

        Task<Pacer.Turn> alerts = pacer.TakeTurnAsync("/api/alerts", "/api/alerts", CancellationToken.None);
        Task<Pacer.Turn> machinesAgain = pacer.TakeTurnAsync("/api/machines", "/api/machines", CancellationToken.None);

        Assert.AreEqual((true, false), (alerts.IsCompletedSuccessfully, machinesAgain.IsCompleted));
        clock.Advance(TimeSpan.FromMinutes(1));
        (await machinesAgain).Dispose();
    }

    [TestMethod]
    public async Task Every_limit_covering_a_request_must_have_room()
    {
        Pacer pacer = Paced(
            new PaceRule("a minute", 10, TimeSpan.FromMinutes(1)),
            new PaceRule("an hour", 2, TimeSpan.FromHours(1)));
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();

        Task<Pacer.Turn> third = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.IsFalse(third.IsCompleted);
        clock.Advance(TimeSpan.FromMinutes(1));
        (await third).Dispose();
    }

    [TestMethod]
    public async Task No_more_are_out_at_once_than_the_pace_allows_and_one_given_back_lets_the_next_go()
    {
        Pacer pacer = new(new Pace(2, []), clock);
        Pacer.Turn first = await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        using Pacer.Turn second = await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);

        Task<Pacer.Turn> third = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        Assert.IsFalse(third.IsCompleted);

        first.Dispose();
        first.Dispose();
        using Pacer.Turn turn = await third.WaitAsync(TimeSpan.FromSeconds(10));
        Task<Pacer.Turn> fourth = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        Assert.IsFalse(fourth.IsCompleted, "A turn given back twice frees one place, not two.");
        second.Dispose();
        (await fourth.WaitAsync(TimeSpan.FromSeconds(10))).Dispose();
    }

    [TestMethod]
    public async Task A_hold_keeps_every_request_back_and_a_shorter_one_never_cuts_it()
    {
        Pacer pacer = Paced();
        pacer.Hold(TimeSpan.FromSeconds(10));
        clock.Advance(TimeSpan.FromSeconds(2));
        pacer.Hold(TimeSpan.FromSeconds(1));

        Task<Pacer.Turn> waiting = pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(7.9));
        Assert.IsFalse(waiting.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(0.1));

        using Pacer.Turn turn = await waiting;
        Assert.AreEqual(TimeSpan.FromSeconds(8), turn.Waited);
    }

    [TestMethod]
    public async Task A_wait_stopped_takes_no_place_and_is_not_counted()
    {
        Pacer pacer = Paced(new PaceRule("one", 1, TimeSpan.FromMinutes(1)));
        (await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None)).Dispose();
        using CancellationTokenSource stop = new();

        Task<Pacer.Turn> stopped = pacer.TakeTurnAsync(Hunt, Hunt, stop.Token);
        await stop.CancelAsync();
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => stopped);

        clock.Advance(TimeSpan.FromMinutes(1));
        using Pacer.Turn next = await pacer.TakeTurnAsync(Hunt, Hunt, CancellationToken.None);
        Assert.AreEqual(TimeSpan.Zero, next.Waited);
    }

    private Pacer Paced(params PaceRule[] rules) => new(new Pace(10, rules), clock);
}
