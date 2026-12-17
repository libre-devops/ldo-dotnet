using System.Text.RegularExpressions;
using LibreDevOps.Ldo.Atlassian.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Atlassian.Jira;

/// <summary>The JQL a search sends: what a person types, checked, or one made for a project.</summary>
public static partial class JiraQueries
{
    /// <summary>The issues not done, newest change first: Jira refuses a search with no restriction, so none is sent without one.</summary>
    public const string Default = "statusCategory != Done ORDER BY updated DESC";

    /// <summary>Gives the query to send: what was typed, trimmed, or <see cref="Default"/> when nothing was.</summary>
    /// <param name="jql">The query typed.</param>
    /// <returns>The query.</returns>
    /// <exception cref="InputException">It holds a control character, which no query needs.</exception>
    public static string Require(string? jql)
    {
        string query = jql?.Trim() ?? string.Empty;
        if (query.Length == 0)
        {
            return Default;
        }

        return query.Any(char.IsControl)
            ? throw new InputException(AtlassianTexts.QueryControl.With(), AtlassianTexts.QueryHint.With())
            : query;
    }

    /// <summary>Gives the query for a project's issues not done, as <c>ldo jira issues --project</c> makes it.</summary>
    /// <param name="project">The project's key.</param>
    /// <returns>The query.</returns>
    /// <exception cref="InputException">It is not a project's key.</exception>
    public static string ForProject(string project) => $"project = {RequireProject(project)} AND {Default}";

    /// <summary>Gives a project's key, in capitals, once it is one.</summary>
    /// <param name="project">The key typed.</param>
    /// <returns>The key.</returns>
    /// <exception cref="InputException">It is not a project's key.</exception>
    public static string RequireProject(string project)
    {
        ArgumentNullException.ThrowIfNull(project);
        string key = project.Trim().ToUpperInvariant();
        return ProjectKey().IsMatch(key)
            ? key
            : throw new InputException(AtlassianTexts.ProjectKeyBad.With(new TextValue("key", project)), AtlassianTexts.ProjectKeyBadHint.With());
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,49}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex ProjectKey();
}
