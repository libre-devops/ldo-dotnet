using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The settings file, read whole: a table for each vendor, as the CLI's config has. A table the
/// app does not read yet but the CLI does is let be; any other is refused.
/// </summary>
/// <param name="Microsoft">The Microsoft profiles.</param>
public sealed record AppSettings(ProfileSettings Microsoft)
{
    private static readonly string[] Sections = [ProfileSettings.Section];

    // The CLI's other vendors: the app reads them once it has their pages.
    private static readonly string[] LaterSections = ["atlassian", "servicenow"];

    /// <summary>Reads the settings file. A file that is not there holds no profiles.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">The file cannot be read, or what it says cannot be used.</exception>
    public static AppSettings Load(string path) => From(SettingsFile.Load(path));

    /// <summary>Reads settings from the file's top level.</summary>
    /// <param name="file">The top level.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">What it says cannot be used.</exception>
    public static AppSettings From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        file.AllowOnly(Sections, LaterSections);
        return new AppSettings(ProfileSettings.From(file));
    }
}
