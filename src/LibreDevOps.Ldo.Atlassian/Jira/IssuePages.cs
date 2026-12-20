using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Runbooks;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>
/// An issue's own page on its Jira site, built from two values checked before they go in: the site
/// from the profile, an https address with no path, and the key, checked by <see cref="IssueKeys"/>.
/// Nothing a service gave goes into the address unchecked.
/// </summary>
public static class IssuePages
{
    /// <summary>An issue's page: the site's /browse/ and the key.</summary>
    /// <param name="site">The Jira site, as the profile gives it.</param>
    /// <param name="key">The issue's key, such as OPS-123.</param>
    /// <returns>The page, or null when the key is not an issue's, or the site is not an https address with no user name or password in it.</returns>
    public static Uri? Of(Uri site, string key)
    {
        ArgumentNullException.ThrowIfNull(site);
        return StepLinks.IsSafe(site) && KeyOf(key) is { } issue ? new Uri(site, "/browse/" + issue) : null;
    }

    /// <summary>
    /// The fact a step that raised or found an issue shows for the issue's page: the address, drawn
    /// as a button that opens it and named for the key. None when there is no page to offer.
    /// </summary>
    /// <param name="site">The Jira site, as the profile gives it.</param>
    /// <param name="key">The issue's key, such as OPS-123.</param>
    /// <returns>The fact, or none.</returns>
    public static IReadOnlyList<StepFact> LinkFact(Uri site, string key) =>
        KeyOf(key) is { } issue && Of(site, issue) is { } page
            ? [new StepFact(AtlassianTexts.StepLink.With(), page.AbsoluteUri) { Link = page, LinkName = issue }]
            : [];

    // The key in capitals when it is one, or null.
    private static string? KeyOf(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        try
        {
            return IssueKeys.Require(key);
        }
        catch (InputException)
        {
            return null;
        }
    }
}
