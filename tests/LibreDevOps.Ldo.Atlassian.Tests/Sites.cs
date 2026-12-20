using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Testing.Http;
using Microsoft.Extensions.Time.Testing;

namespace LibreDevOps.Ldo.Atlassian.Tests;

/// <summary>A made-up site, and a session on it over the scripted network.</summary>
internal static class Sites
{
    public const string Token = "not-a-real-token";

    public static readonly AtlassianProfile Work = new("work", new Uri("https://contoso.atlassian.net"), "a.fraser@contoso.example");

    public static AtlassianSession Session(FakeTransport network, ISecretStore secrets, TimeProvider? clock = null) => new(Work, new AtlassianParts
    {
        Clock = clock ?? new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero)),
        Transport = network,
        Secrets = secrets,
        UserAgent = "ldo-dotnet/0.1.0",
    });

    public static MemorySecretStore WithToken()
    {
        MemorySecretStore secrets = new();
        secrets.Write(Work.SecretName, Work.Email, Token);
        return secrets;
    }
}
