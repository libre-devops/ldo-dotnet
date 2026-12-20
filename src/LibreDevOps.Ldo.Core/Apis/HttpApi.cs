using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Apis;

/// <summary>
/// An API the settings file names under <c>apis</c>, which a runbook's HTTP request step reads: its
/// address, and how it is signed in to. Its password or token is never in the file: it is kept in
/// the person's secret store under <see cref="SecretName" />, and nothing here holds it.
/// </summary>
/// <param name="Id">Its key under <c>apis</c>, such as cmdb: what a step names it by.</param>
/// <param name="Name">Its name as a person reads it, such as CMDB.</param>
/// <param name="BaseUrl">The https address every path a step sends is under, ending in a slash.</param>
/// <param name="Auth">How it is signed in to.</param>
/// <param name="User">The user its password is sent with, for <see cref="ApiAuth.Basic" />; null otherwise.</param>
public sealed record HttpApi(string Id, string Name, Uri BaseUrl, ApiAuth Auth, string? User)
{
    /// <summary>The name its password or token is kept under in the secret store.</summary>
    public string SecretName => $"ldo-dotnet/api/{Id}";

    /// <summary>Whether it is signed in to with something kept in the secret store: a password or a token.</summary>
    public bool TakesSecret => Auth != ApiAuth.None;

    /// <summary>How it is signed in to, in words: none, basic as its user, or a bearer token.</summary>
    public string AuthWords => Auth switch
    {
        ApiAuth.Basic => CoreTexts.ApisAuthBasic.Format(new TextValue("user", User ?? string.Empty)),
        ApiAuth.Bearer => CoreTexts.ApisAuthBearer.Format(),
        ApiAuth.None or _ => CoreTexts.ApisAuthNone.Format(),
    };
}
