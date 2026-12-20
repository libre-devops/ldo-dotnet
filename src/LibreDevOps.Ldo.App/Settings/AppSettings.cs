using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.Atlassian.Profiles;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;

namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// The settings file, read whole: a table for each vendor, as the CLI's config has. A table the
/// app does not read yet but the CLI does is let be; any other is refused. The Microsoft
/// profiles are what the app opens on, so a problem there stops it; a problem in another
/// vendor's table stays with that vendor, so a typo in a Jira site never keeps a person out of
/// PIM.
/// </summary>
/// <param name="Microsoft">The Microsoft profiles.</param>
/// <param name="Atlassian">The Atlassian sites; none when their table could not be used.</param>
public sealed record AppSettings(ProfileSettings Microsoft, AtlassianSettings Atlassian)
{
    private static readonly string[] Sections = [ProfileSettings.Section, AtlassianSettings.Section, ApiSettings.Section, RunbookSettings.Section, HuntSettings.Section, TelemetrySettings.Section];

    // The CLI's other vendor: the app reads it once it has its pages.
    private static readonly string[] LaterSections = ["servicenow"];

    /// <summary>What was wrong with the Atlassian table, when it could not be used.</summary>
    public Problem? AtlassianProblem { get; init; }

    /// <summary>The APIs an HTTP request step can read, in the file's order; none when their table could not be used.</summary>
    public IReadOnlyList<HttpApi> Apis { get; init; } = [];

    /// <summary>What was wrong with the apis table, or null: Settings says it, its steps say their API isn't there, and the app still opens.</summary>
    public Problem? ApisProblem { get; init; }

    /// <summary>The runbooks in the file, in its order.</summary>
    public IReadOnlyList<RunbookSettings> Runbooks { get; init; } = [];

    /// <summary>The team's own hunts, in the order written.</summary>
    public IReadOnlyList<HuntEntry> Hunts { get; init; } = [];

    /// <summary>What was wrong with the hunts table, or null: the Hunting page says it, and the app still opens.</summary>
    public Problem? HuntsProblem { get; init; }

    /// <summary>The hunts to offer on the Hunting page: the team's own, then those in its runbooks.</summary>
    public HuntLibrary HuntLibrary => HuntLibrary.From(Hunts, Runbooks, HuntsProblem);

    /// <summary>What was wrong with the runbooks table, or null: a broken one is kept from the profiles, which still open.</summary>
    public Problem? RunbooksProblem { get; init; }

    /// <summary>Where, if anywhere, spans are sent.</summary>
    public TelemetrySettings Telemetry { get; init; } = TelemetrySettings.Off;

    /// <summary>Reads the settings file. A file that is not there holds no profiles.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">The file cannot be read, or its Microsoft profiles cannot be used.</exception>
    public static AppSettings Load(string path) => From(SettingsFile.Load(path));

    /// <summary>Reads settings from the file's top level.</summary>
    /// <param name="file">The top level.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ConfigException">The file has a table the app does not know, or its Microsoft profiles cannot be used.</exception>
    public static AppSettings From(SettingsTable file)
    {
        ArgumentNullException.ThrowIfNull(file);
        file.AllowOnly(Sections, LaterSections);
        ProfileSettings microsoft = ProfileSettings.From(file);

        // A telemetry address that cannot be used stops the app opening, as a broken profile does:
        // sending nothing without saying so would look like sending.
        TelemetrySettings telemetry = TelemetrySettings.From(file);
        AppSettings settings;
        try
        {
            settings = new AppSettings(microsoft, AtlassianSettings.From(file)) { Telemetry = telemetry };
        }
        catch (ConfigException problem)
        {
            settings = new AppSettings(microsoft, AtlassianSettings.Empty) { AtlassianProblem = Problem.From(problem), Telemetry = telemetry };
        }

        try
        {
            settings = settings with { Apis = ApiSettings.From(file) };
        }
        catch (ConfigException problem)
        {
            settings = settings with { ApisProblem = Problem.From(problem) };
        }

        try
        {
            settings = settings with { Runbooks = RunbookSettings.AllFrom(file) };
        }
        catch (ConfigException problem)
        {
            settings = settings with { RunbooksProblem = Problem.From(problem) };
        }

        try
        {
            return settings with { Hunts = HuntSettings.AllFrom(file) };
        }
        catch (ConfigException problem)
        {
            return settings with { HuntsProblem = Problem.From(problem) };
        }
    }
}
