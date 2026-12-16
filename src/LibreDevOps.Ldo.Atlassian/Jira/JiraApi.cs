using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>What makes a client for Jira Cloud.</summary>
public static class JiraApi
{
    /// <summary>The service's name, as a person reads it.</summary>
    public const string Name = "Jira";

    /// <summary>Where a person makes an API token.</summary>
    public const string TokenPage = "https://id.atlassian.com/manage-profile/security/api-tokens";

    /// <summary>Atlassian's errors carry no code, so their hints go by status.</summary>
    public static readonly IReadOnlyDictionary<string, TextEntry> Hints = new Dictionary<string, TextEntry>(StringComparer.Ordinal)
    {
        ["HTTP 401"] = AtlassianTexts.HintNotAccepted,
        ["HTTP 403"] = AtlassianTexts.HintNotAllowed,
    };

    /// <summary>Makes the options for a Jira client.</summary>
    /// <param name="site">The site's address.</param>
    /// <param name="userAgent">What the app calls itself.</param>
    /// <param name="limits">The limits of each request.</param>
    /// <returns>The options.</returns>
    public static ApiClientOptions Options(Uri site, string userAgent, HttpLimits limits) => new(Name, site, userAgent, Hints, limits);
}
