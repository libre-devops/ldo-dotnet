using System.Text.RegularExpressions;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;

namespace LibreDevOps.Ldo.App.Hunt;

/// <summary>
/// The settings file's hunts table: the team's own hunts, each under an id, with a name, what it
/// is for, and its query, written as one string or as a list of lines.
/// </summary>
public static partial class HuntSettings
{
    /// <summary>The settings file's table for hunts.</summary>
    public const string Section = "hunts";

    private static readonly string[] Keys = ["name", "purpose", "query", "window"];

    /// <summary>Reads every hunt in the file, in the order written.</summary>
    /// <param name="root">The file's top level.</param>
    /// <returns>The hunts; none when there is no hunts table.</returns>
    /// <exception cref="ConfigException">A hunt has an id the app does not take, a key it does not know, or no name or query.</exception>
    public static IReadOnlyList<HuntEntry> AllFrom(SettingsTable root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return root.Table(Section) is { } hunts ? [.. hunts.Tables().Select(One)] : [];
    }

    private static HuntEntry One(SettingsTable table)
    {
        if (!IdShape().IsMatch(table.Key))
        {
            throw new ConfigException(AppTexts.SettingsHuntBadId.With(new TextValue("name", table.Key)), AppTexts.SettingsRunbookBadIdHint.With());
        }

        table.AllowOnly(Keys);
        string name = table.Required("name");
        string query = table.Lines("query") ?? table.Required("query");
        HuntWindow window = HuntWindows.FromName(table.OneOf("window", HuntWindows.Names));
        return string.IsNullOrWhiteSpace(query) ? throw table.Wrong("query", "a KQL query") : new HuntEntry(table.Key, name, table.Text("purpose"), query, Window: window);
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}\\z")]
    private static partial Regex IdShape();
}
