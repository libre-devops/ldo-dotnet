using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>Checks an issue key before it goes into a request's path.</summary>
public static partial class IssueKeys
{
    /// <summary>The key, in capitals, when it has a key's shape: a project's key, a hyphen and a number.</summary>
    /// <param name="key">What was given, such as ops-123.</param>
    /// <returns>The key, such as OPS-123.</returns>
    /// <exception cref="InputException">It is not a key.</exception>
    public static string Require(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        string upper = key.Trim().ToUpperInvariant();
        return Shape().IsMatch(upper)
            ? upper
            : throw new InputException(AtlassianTexts.IssueKeyBad.With(new TextValue("key", key)), AtlassianTexts.IssueKeyBadHint.With());
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,49}-[1-9][0-9]{0,9}\\z")]
    private static partial Regex Shape();
}
