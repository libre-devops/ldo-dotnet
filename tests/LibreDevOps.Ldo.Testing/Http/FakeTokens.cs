using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Testing.Http;

/// <summary>Gives tokens called token-1, token-2 and so on, a new one only after the last was dropped.</summary>
/// <param name="clock">Tells the time, for each token's expiry.</param>
public sealed class FakeTokens(TimeProvider clock) : ITokenSource
{
    private AccessToken? current;

    /// <summary>How many tokens have been made.</summary>
    public int Made { get; private set; }

    /// <summary>How many tokens were dropped as refused.</summary>
    public int Dropped { get; private set; }

    /// <summary>When set, every ask fails with this.</summary>
    public Exception? FailWith { get; set; }

    /// <inheritdoc />
    public Task<AccessToken> GetAsync(CancellationToken cancellationToken)
    {
        if (FailWith is not null)
        {
            return Task.FromException<AccessToken>(FailWith);
        }

        if (current is null)
        {
            Made++;
            current = new AccessToken($"token-{Made}", clock.GetUtcNow().AddHours(1));
        }

        return Task.FromResult(current);
    }

    /// <inheritdoc />
    public void Drop(AccessToken used)
    {
        Dropped++;
        if (ReferenceEquals(used, current))
        {
            current = null;
        }
    }
}
