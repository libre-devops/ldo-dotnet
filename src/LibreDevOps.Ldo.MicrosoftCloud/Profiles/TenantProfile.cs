using LibreDevOps.Ldo.MicrosoftCloud.Clouds;

namespace LibreDevOps.Ldo.MicrosoftCloud.Profiles;

/// <summary>A tenant to work in, and how to sign in to it.</summary>
/// <param name="Name">The profile's name.</param>
/// <param name="TenantId">The tenant's id.</param>
/// <param name="Auth">How it signs in.</param>
/// <param name="Cloud">The cloud the tenant is in.</param>
public sealed record TenantProfile(string Name, string TenantId, SignInMethod Auth, Cloud Cloud)
{
    /// <summary>The Log Analytics (or Sentinel) workspace hunts run in when asked to, when one is set.</summary>
    public LogAnalytics.WorkspaceRef? Workspace { get; init; }

    /// <summary>The Key Vaults the team looks after, by name or address, which the Expiry page reads; none by default.</summary>
    public IReadOnlyList<string> Vaults { get; init; } = [];

    /// <summary>The subscription Resource Manager calls are made in, when one is set.</summary>
    public string? SubscriptionId { get; init; }

    /// <summary>The app an interactive profile signs in through.</summary>
    public string? ClientId { get; init; }

    /// <summary>What the profile is for.</summary>
    public string? Description { get; init; }

    /// <summary>Whether an interactive sign-in is kept between runs of the app.</summary>
    public bool KeepSignIn { get; init; } = true;
}
