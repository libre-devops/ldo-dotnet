namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Gives the token for one API. It is asked before every send, so a long run renews by itself.</summary>
public interface ITokenSource
{
    /// <summary>Gives a token that is good for a while yet.</summary>
    /// <param name="cancellationToken">Stops the wait for a sign-in.</param>
    /// <returns>The token.</returns>
    Task<BearerToken> GetAsync(CancellationToken cancellationToken);

    /// <summary>Forgets a token the service would not take, so that the next ask fetches a new one.</summary>
    /// <param name="used">The token that was refused. Another token kept since is left alone.</param>
    void Drop(BearerToken used);
}
