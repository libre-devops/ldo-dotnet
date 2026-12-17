using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Core.Http;

/// <summary>A service to try the way out to: an address it answers without a sign-in, and the answers that mean it was reached.</summary>
/// <param name="Service">The service, as a person reads it.</param>
/// <param name="Address">What to ask it for.</param>
/// <param name="Expected">The statuses it answers with when reached.</param>
/// <param name="Note">Said beside a status that is expected but reads like a failure (a 401 without a token), or null.</param>
public sealed record ProbeTarget(Phrase Service, Uri Address, IReadOnlyList<int> Expected, Phrase? Note = null)
{
    /// <summary>The statuses that say a request was answered: 200 to 299.</summary>
    public static readonly IReadOnlyList<int> Success = [.. Enumerable.Range(200, 100)];
}
