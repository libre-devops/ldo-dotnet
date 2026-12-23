namespace LibreDevOps.Ldo.App.Settings;

/// <summary>
/// Where the app keeps what is its own: the settings, which roam with the person, and the
/// sign-in records, which stay on the machine. One environment variable moves both, for tests
/// and for a copy of the app carried on a stick.
/// </summary>
/// <param name="Settings">The folder of the settings file.</param>
/// <param name="Local">The folder of what stays on this machine.</param>
public sealed record AppFolders(string Settings, string Local)
{
    /// <summary>The environment variable that moves both folders under one.</summary>
    public const string HomeVariable = "LDO_DOTNET_HOME";

    private const string AppName = "ldo-dotnet";

    /// <summary>The settings file.</summary>
    public string SettingsFile => Path.Join(Settings, "settings.json");

    /// <summary>The folder of the sign-in records: which account each browser profile signed in as, and no token.</summary>
    public string SignIns => Path.Join(Local, "sign-ins");

    /// <summary>Where each runbook's last runs are kept.</summary>
    public string Runs => Path.Join(Local, "runs");

    /// <summary>Where reports of failures nothing else caught are kept.</summary>
    public string Crashes => Path.Join(Local, "crashes");

    /// <summary>How the app looks for this person, such as its zoom: kept apart from the settings a team shares.</summary>
    public string LookFile => Path.Join(Local, "look.json");

    /// <summary>The file keeping the steps the person turned off in each runbook.</summary>
    public string TurnedOffFile => Path.Join(Local, "steps-off.json");

    /// <summary>The runbooks this computer runs or offers on a schedule, and when. It stays on this computer, as the app open here is what they wait for.</summary>
    public string SchedulesFile => Path.Join(Local, "schedules.json");

    /// <summary>The one runbook an earlier version ran or offered at the start of a shift: read as the first schedule until <see cref="SchedulesFile" /> is written, and never written.</summary>
    public string ShiftStartFile => Path.Join(Local, "shift-start.json");

    /// <summary>The person's own runbooks, made in the app: theirs, so kept with their settings, which roam with them.</summary>
    public string OwnRunbooksFile => Path.Join(Settings, "my-runbooks.json");

    /// <summary>Whether the person turned on Microsoft's KQL parser: their choice, so it goes where the settings go.</summary>
    public string KqlParserFile => Path.Join(Settings, "kql-parser.json");

    /// <summary>The rail's layout: the runbooks pinned, the folders and the groups closed. It goes where the settings go, so it follows the person.</summary>
    public string RailFile => Path.Join(Settings, "rail.json");

    /// <summary>The folders for the person running the app.</summary>
    /// <param name="package">The family name of the Windows package the app runs from, such as the Microsoft Store's; null when it runs from a folder, as the zip does.</param>
    /// <returns>The folders.</returns>
    public static AppFolders ForThisUser(string? package = null) => From(
        Environment.GetEnvironmentVariable,
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        package);

    /// <summary>The folders, given where the system keeps roaming and local data.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="roaming">The system's folder for data that roams.</param>
    /// <param name="local">The system's folder for data that stays on the machine.</param>
    /// <param name="package">The family name of the Windows package the app runs from, or null.</param>
    /// <returns>The folders.</returns>
    public static AppFolders From(Func<string, string?> environment, string roaming, string local, string? package = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        string? home = environment(HomeVariable);
        if (!string.IsNullOrWhiteSpace(home))
        {
            return new AppFolders(Path.Join(home, "settings"), Path.Join(home, "local"));
        }

        if (string.IsNullOrEmpty(package))
        {
            return new AppFolders(Path.Join(roaming, AppName), Path.Join(local, AppName));
        }

        // Windows sends a packaged app's new files under AppData to the package's own copy of the
        // folder, while a file already there is changed in place, so one folder could end up split
        // across two places, and the path the app showed would not be where a new file is. The app
        // goes to the package's own copy itself: every file is in one place, and that place is shown.
        string own = Path.Join(local, "Packages", package, "LocalCache");
        return new AppFolders(Path.Join(own, "Roaming", AppName), Path.Join(own, "Local", AppName));
    }
}
