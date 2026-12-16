using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.MicrosoftCloud.Tests.SignIn;

[TestClass]
public sealed class TokenCacheTests : IDisposable
{
    private const string Graph = "https://graph.example/.default";
    private const string Arm = "https://arm.example/.default";
    private static readonly TextEntry Lapsed = new("test.sign.in.lapsed", "The sign-in has lapsed.");
    private readonly FakeTimeProvider clock = new();
    private readonly Credential credential;
    private readonly TokenCache cache;

    public TokenCacheTests()
    {
        credential = new Credential(clock);
        cache = new TokenCache(new Lazy<IProfileCredential>(() => credential), clock, SignInOptions.Default);
    }

    public void Dispose() => cache.Dispose();

    [TestMethod]
    public async Task A_token_is_kept_until_five_minutes_before_it_expires()
    {
        BearerToken first = await cache.GetAsync(Graph, CancellationToken.None);
        // Kept while more than five minutes are left: at 54:59 there are 5:01.
        clock.Advance(TimeSpan.FromMinutes(55) - TimeSpan.FromSeconds(1));
        BearerToken same = await cache.GetAsync(Graph, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(1));
        BearerToken renewed = await cache.GetAsync(Graph, CancellationToken.None);

        Assert.AreSame(first, same);
        Assert.AreNotSame(first, renewed);
        Assert.AreEqual(2, credential.Calls);
    }

    [TestMethod]
    public async Task Each_scope_has_its_own_token()
    {
        BearerToken graph = await cache.GetAsync(Graph, CancellationToken.None);
        BearerToken arm = await cache.GetAsync(Arm, CancellationToken.None);

        Assert.AreNotSame(graph, arm);
        Assert.AreEqual($"{Graph} {Arm}", string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public async Task Callers_that_arrive_during_a_fetch_share_it()
    {
        credential.Hold();
        Task<BearerToken> one = cache.GetAsync(Graph, CancellationToken.None);
        Task<BearerToken> two = cache.GetAsync(Graph, CancellationToken.None);

        credential.Release();

        Assert.AreSame(await one, await two);
        Assert.AreEqual(1, credential.Calls);
    }

    [TestMethod]
    public async Task Two_fetches_never_run_at_once_even_for_two_scopes()
    {
        credential.Hold();
        Task<BearerToken> graph = cache.GetAsync(Graph, CancellationToken.None);
        Task<BearerToken> arm = cache.GetAsync(Arm, CancellationToken.None);

        Assert.AreEqual(1, credential.Calls);
        credential.Release();
        await graph;
        await arm;

        Assert.AreEqual(2, credential.Calls);
        Assert.AreEqual(1, credential.MostAtOnce);
    }

    [TestMethod]
    public async Task A_failure_reaches_every_caller_of_that_fetch_and_the_next_ask_tries_again()
    {
        credential.Hold();
        credential.FailWith = new AuthException(Lapsed.With());
        Task<BearerToken> one = cache.GetAsync(Graph, CancellationToken.None);
        Task<BearerToken> two = cache.GetAsync(Graph, CancellationToken.None);
        credential.Release();

        await Assert.ThrowsExactlyAsync<AuthException>(() => one);
        await Assert.ThrowsExactlyAsync<AuthException>(() => two);
        credential.FailWith = null;
        await cache.GetAsync(Graph, CancellationToken.None);

        Assert.AreEqual(2, credential.Calls);
    }

    [TestMethod]
    public async Task A_need_for_a_person_is_remembered_for_its_scope_until_cleared()
    {
        credential.FailWith = new SignInNeededException(Lapsed.With()) { TenantId = "t", Scope = Graph };

        await Assert.ThrowsExactlyAsync<SignInNeededException>(() => cache.GetAsync(Graph, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<SignInNeededException>(() => cache.GetAsync(Graph, CancellationToken.None));
        Assert.AreEqual(Graph, string.Join(' ', cache.NeedsPerson));
        credential.FailWith = null;
        await cache.GetAsync(Arm, CancellationToken.None);
        cache.Clear();
        await cache.GetAsync(Graph, CancellationToken.None);

        // Once for Graph, once for Resource Manager, once more for Graph after the clear.
        Assert.AreEqual(3, credential.Calls);
        Assert.IsEmpty(cache.NeedsPerson);
    }

    [TestMethod]
    public async Task One_caller_giving_up_does_not_stop_the_fetch_for_the_others()
    {
        credential.Hold();
        using CancellationTokenSource stop = new();
        Task<BearerToken> leaving = cache.GetAsync(Graph, stop.Token);
        Task<BearerToken> staying = cache.GetAsync(Graph, CancellationToken.None);

        await stop.CancelAsync();
        credential.Release();

        await Assert.ThrowsAsync<OperationCanceledException>(() => leaving);
        Assert.IsNotNull(await staying);
    }

    [TestMethod]
    public async Task A_refused_token_is_dropped_but_a_newer_one_is_kept()
    {
        BearerToken first = await cache.GetAsync(Graph, CancellationToken.None);
        cache.Drop(Graph, first);
        BearerToken second = await cache.GetAsync(Graph, CancellationToken.None);
        cache.Drop(Graph, first);

        Assert.AreSame(second, await cache.GetAsync(Graph, CancellationToken.None));
        Assert.AreEqual(2, credential.Calls);
    }

    [TestMethod]
    public async Task A_clients_token_source_asks_and_drops_for_its_own_scope()
    {
        ITokenSource source = cache.For(Arm);

        BearerToken token = await source.GetAsync(CancellationToken.None);
        source.Drop(token);
        await source.GetAsync(CancellationToken.None);

        Assert.AreEqual($"{Arm} {Arm}", string.Join(' ', credential.Scopes));
    }

    [TestMethod]
    public void The_credential_is_not_made_until_a_token_is_fetched()
    {
        bool made = false;
        using TokenCache lazy = new(new Lazy<IProfileCredential>(() => { made = true; return credential; }), clock, SignInOptions.Default);

        lazy.For(Graph);

        Assert.IsFalse(made);
    }

    private sealed class Credential(TimeProvider clock) : IProfileCredential
    {
        private readonly Lock gate = new();
        private TaskCompletionSource? held;
        private int running;

        public int Calls { get; private set; }

        public int MostAtOnce { get; private set; }

        public List<string> Scopes { get; } = [];

        public Exception? FailWith { get; set; }

        public void Hold() => held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => held?.SetResult();

        public Task SignInAsync(string scope, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SignOutAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public async Task<BearerToken> GetTokenAsync(string scope, CancellationToken cancellationToken)
        {
            lock (gate)
            {
                Calls++;
                Scopes.Add(scope);
                running++;
                MostAtOnce = Math.Max(MostAtOnce, running);
            }

            try
            {
                if (held is not null)
                {
                    await held.Task.ConfigureAwait(false);
                }

                return FailWith is null ? new BearerToken($"token-{Calls}", clock.GetUtcNow().AddHours(1)) : throw FailWith;
            }
            finally
            {
                lock (gate)
                {
                    running--;
                }
            }
        }
    }
}
