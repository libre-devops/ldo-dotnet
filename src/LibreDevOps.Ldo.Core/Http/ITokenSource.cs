namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Gives the token for one API. It is asked before every send, so a long run renews by itself.</summary>
public interface ITokenSource
{
    /// <summary>Gives a token that is good for a while yet.</summary>
    /// <param name="cancellationToken">Stops the wait for a sign-in.</param>
    /// <returns>The token.</returns>
    Task<AccessToken> GetAsync(CancellationToken cancellationToken);

    /// <summary>Forgets a token the service would not take, so that the next ask fetches a new one.</summary>
    /// <param name="used">The token that was refused. Another token kept since is left alone.</param>
    void Drop(AccessToken used);

    /// <summary>
    /// Whether a token the service refused can be replaced by a new one, so a request refused with a
    /// 401 is sent once more. A source that would give the same password or token again says no, and
    /// its first refusal is the answer: a sign-in checked against a directory counts every refusal
    /// towards locking the account.
    /// </summary>
    bool CanRenew => true;
}
