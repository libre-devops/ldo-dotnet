using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>What makes one service's client: its name, its address, and its own hints for its own error codes.</summary>
/// <param name="Name">The service's name as a person reads it, such as Microsoft Graph.</param>
/// <param name="BaseAddress">The service's address. It must be https: a token is sent there and nowhere else.</param>
/// <param name="UserAgent">What the app calls itself, such as ldo-dotnet/0.1.0.</param>
/// <param name="HintsByCode">A hint for each of the service's error codes it knows, and for statuses written as HTTP 403.</param>
/// <param name="Limits">The time and size limits.</param>
public sealed record ApiClientOptions(string Name, Uri BaseAddress, string UserAgent, IReadOnlyDictionary<string, TextEntry> HintsByCode, HttpLimits Limits)
{
    /// <summary>How the service is paced: how many requests may be out to it at once, and the limits it publishes.</summary>
    public Pace Pace { get; init; } = Pace.Default;
}
