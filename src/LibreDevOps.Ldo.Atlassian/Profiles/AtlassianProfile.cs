namespace LibreDevOps.Ldo.Atlassian.Profiles;

/// <summary>One Atlassian Cloud site, and the account the app reads and writes it as.</summary>
/// <param name="Name">The profile's name.</param>
/// <param name="Site">The site's address, such as https://contoso.atlassian.net.</param>
/// <param name="Email">The account's email, which its API token goes with.</param>
public sealed record AtlassianProfile(string Name, Uri Site, string Email)
{
    /// <summary>What the profile is for.</summary>
    public string? Description { get; init; }

    /// <summary>The name its API token is kept under in the person's secret store.</summary>
    public string SecretName => $"ldo-dotnet/atlassian/{Name}";
}
