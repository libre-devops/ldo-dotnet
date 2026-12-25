using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using LibreDevOps.Ldo.App.Alerts;
using LibreDevOps.Ldo.App.Analyzer;
using LibreDevOps.Ldo.App.Approvals;
using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Cases;
using LibreDevOps.Ldo.App.ConditionalAccess;
using LibreDevOps.Ldo.App.Detections;
using LibreDevOps.Ldo.App.Devices;
using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.App.Expiry;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Incidents;
using LibreDevOps.Ldo.App.Indicators;
using LibreDevOps.Ldo.App.Jira;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Pivot;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Timeline;
using LibreDevOps.Ldo.App.Users;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Atlassian;
using LibreDevOps.Ldo.Core.Apis;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Core.Secrets;
using LibreDevOps.Ldo.Core.Settings;
using LibreDevOps.Ldo.Core.Tracing;
using LibreDevOps.Ldo.Core.Words;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Analyzer;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.Desktop.Files;
using LibreDevOps.Ldo.Desktop.Secrets;
using LibreDevOps.Ldo.Desktop.SignIn;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Hunting;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;
using LibreDevOps.Ldo.Telemetry.Otlp;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Puts the app together: the one place that knows which engine stands behind the pages.</summary>
internal static class Composition
{
    /// <summary>Makes the app over the made-up tenant. The real engine runs, over the made-up tenant's network: nothing leaves the machine.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes, so a run can be watched.</param>
    /// <param name="stamp">Which build to say this is; the app's own when null. Pictures for the docs give one without a commit, so they are the same from one commit to the next.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp Demo(TimeProvider clock, TimeSpan latency, BuildStamp? stamp = null) => new(clock, latency, stamp ?? ComposedApp.Stamp);

    /// <summary>
    /// Makes the app for what the settings say: their default profile, or the welcome page when
    /// there is none or the file cannot be used. It is not started: nothing is asked of a
    /// service, or of the Azure CLI, until <see cref="ComposedApp.Start" />.
    /// </summary>
    /// <param name="folders">Where the settings are.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="openDemo">Opens a copy of the app over the made-up tenant.</param>
    /// <param name="reload">Reads the file again and opens the app on it, for the frame's reload command; null for none.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp FromSettings(AppFolders folders, TimeProvider clock, Action openDemo, Func<string?>? reload = null)
    {
        AppSettings settings;
        try
        {
            settings = AppSettings.Load(folders.SettingsFile);
        }
        catch (LdoException error)
        {
            return new ComposedApp(new WelcomePageViewModel(folders.SettingsFile, Problem.From(error), openDemo), folders, reload);
        }

        if (settings.Microsoft.Default is { } profile)
        {
            return new ComposedApp(profile, settings, folders, clock, reload, openDemo);
        }

        // The form writes a first file only where there is none, and opens the app on it.
        StarterFormViewModel? starter = reload is { } readAgain && !System.IO.File.Exists(folders.SettingsFile) ? new StarterFormViewModel(folders.SettingsFile, readAgain) : null;
        return new ComposedApp(new WelcomePageViewModel(folders.SettingsFile, null, openDemo, starter), folders, reload);
    }
}

/// <summary>The app as put together: its frame, and what it runs on, let go of when the app ends.</summary>
internal sealed class ComposedApp : IDisposable, IRunbookShelf
{
    private readonly IDisposable? network;
    private readonly ProbeTransport? probes;
    private readonly ProfileSessions? sessions;

    // Runs the Azure CLI's sign-in when the person asks: an az still waiting ends with the app.
    private readonly AzCliSignIn? cliSignIn;

    // Made before anything can send a request, so the diagnostics page sees every one.
    private readonly DiagnosticsRecorder? recorder;
    private readonly RunHistory? history;
    private readonly Uri? collector;
    private IDisposable? export;

    // What a profile's own pages are made from, and each profile's frame once it has been opened:
    // a switch back shows what was last read at once, and nothing is made, or listened to, twice.
    private readonly IReadOnlyList<TenantProfile> profiles = [];
    private readonly Func<ProfileSession, List<PageViewModel>>? teamRunbooksFor;
    private readonly HuntLibrary huntLibrary = HuntLibrary.Empty;
    private readonly TimeProvider? clock;

    // Runs or offers the scheduled runbooks, once the app has started; none on the welcome page.
    private readonly ScheduleWatch? schedules;
    private readonly bool isDemo;
    private readonly Dictionary<string, (ShellViewModel Shell, PimPageViewModel Pim)> opened = new(StringComparer.Ordinal);
    private readonly Func<string?>? reload;

    // The Jira site's session, for the setup check's Jira step; none without an Atlassian profile.
    private readonly AtlassianSession? atlassian;

    // The APIs the settings file names, which HTTP request steps read; none on the welcome page.
    private readonly HttpApis? apis;

    // The person's own runbooks, made on the My runbooks page, and the team's they can start from.
    private readonly IOwnRunbooks? own;
    private readonly IReadOnlyList<RunbookSettings> team = [];

    // What the person's own runbooks copied from a team runbook say once the team's has changed since.
    private readonly CopiedRunbooks? copies;

    // Where steps turned off are kept; the demo keeps none.
    private readonly AppFolders? folders;

    // Which build the status bar says this is: the demo's pictures give their own.
    private readonly BuildStamp stamp = Stamp;

    // How the person has laid out the rail's runbooks, shared by every profile's frame.
    private readonly RailLayoutKeeper rail;

    /// <summary>Makes the made-up tenant's network and a session on it, and the pages over that session.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes.</param>
    /// <param name="stamp">Which build to say this is.</param>
    public ComposedApp(TimeProvider clock, TimeSpan latency, BuildStamp stamp)
    {
        this.stamp = stamp;
        DiagnosticsRecorder seen = recorder = new DiagnosticsRecorder(AppTelemetry.Sources);
        DemoNetwork demo = new(clock, strict: false, latency);
        network = demo;
        sessions = new ProfileSessions(DemoTenant.Parts(clock, demo));
        AtlassianSession jira = atlassian = new(DemoTenant.JiraProfile, DemoTenant.JiraParts(clock, demo));
        apis = DemoTenant.Apis(clock, demo);
        // The pages' clock shows times in the zone chosen in Settings; the engine's is the clock itself.
        ShownClock shown = new(clock);
        Jira = new JiraPageViewModel(jira, null, shown);
        // The demo's runs are kept in memory only: it never writes to the person's disk.
        history = new RunHistory(null);
        (this.clock, isDemo, profiles) = (shown, true, DemoTenant.Profiles);
        // The demo's own runbooks are kept in memory too. The made-up person has one saved, the
        // Windows 11 daily checks, as anyone's own flow would be; the made-up team has none.
        OwnRunbooksInMemory saved = new();
        _ = saved.Keep(RunbookSettings.AllFrom(SettingsFile.Parse(DemoRunbooks.SavedRunbooks(), saved.Where)));
        own = saved;
        copies = new CopiedRunbooks(saved, team);
        teamRunbooksFor = _ => [];

        // The made-up person's rail: the daily checks pinned, the weekly runbook in a folder.
        rail = new RailLayoutKeeper(RailLayout.Empty
            .Pin(RunbookPageViewModel.IdFor(DemoRunbooks.DailyChecksId))
            .MoveTo(RunbookPageViewModel.IdFor(DemoRunbooks.HandoverId), DemoRunbooks.WeeklyFolder));
        huntLibrary = new HuntLibrary([.. DemoRunbooks.Hunts.Select(hunt => new HuntEntry(hunt.Id, hunt.Name, hunt.Purpose, hunt.Query, hunt.Runbook, hunt.Window))]);
        Diagnostics = new DiagnosticsPageViewModel(seen, Copy, shown);

        // The demo's zoom, its time zone and its schedules last as long as it does. A schedule runs
        // by this computer's time, whatever zone times are shown in.
        schedules = new ScheduleWatch(clock, [], _ => { }, RunbookPage, Say);
        Settings = new SettingsPageViewModel(new ZoomViewModel(), stamp.Full, null, Copy, new AppearanceViewModel(text: new TextViewModel(InstalledFonts)), new KqlParserViewModel(new KqlChecks(), KustoLicence), new SchedulesViewModel(schedules, RunbookPages), new TimesViewModel(shown))
        {
            Apis = new ApisViewModel(apis),
        };
        Open(DemoTenant.Profile);
    }

    /// <summary>
    /// Makes the pages over a real profile: the network, sign-in through Azure.Identity, and Jira
    /// and the settings file's APIs with their tokens and passwords in the person's Credential Manager.
    /// </summary>
    /// <param name="profile">The Microsoft profile.</param>
    /// <param name="settings">The settings, for the Atlassian profile and the runbooks.</param>
    /// <param name="folders">Where the sign-in records and the runs are kept.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="reload">Reads the settings file again, for the frame's reload command; null for none.</param>
    /// <param name="openDemo">Opens a copy of the app over the made-up tenant, from the Settings page; null for no button.</param>
    public ComposedApp(TenantProfile profile, AppSettings settings, AppFolders folders, TimeProvider clock, Func<string?>? reload = null, Action? openDemo = null)
    {
        this.reload = reload;
        DiagnosticsRecorder seen = recorder = new DiagnosticsRecorder(AppTelemetry.Sources);
        HttpTransport transport = new();
        network = transport;
        ProbeTransport probe = new();
        probes = probe;
        string userAgent = $"ldo-dotnet/{Version}";
        AzCliSignIn cli = new(clock);
        cliSignIn = cli;
        sessions = new ProfileSessions(new EngineParts
        {
            Clock = clock,
            Transport = transport,
            Probe = probe,
            Credentials = new AzureIdentityCredentials(new SignInRecords(folders.SignIns), SignInOptions.Default, clock, cli),
            UserAgent = userAgent,
        });
        ISecretStore secrets = WindowsCredentialStore.Checked();
        atlassian = settings.Atlassian.Default is { } site
            ? new AtlassianSession(site, new AtlassianParts { Clock = clock, Transport = transport, Secrets = secrets, UserAgent = userAgent })
            : null;
        // Making them reads nothing from Credential Manager: a step that runs, or Settings once the app has started, does.
        HttpApis readApis = apis = new HttpApis(settings.Apis, transport, secrets, clock, userAgent);
        // The pages' clock shows times in the zone chosen in Settings; the engine's is the clock itself.
        LookKeeper looks = new(folders.LookFile);
        ShownClock shown = new(clock, looks.Current.Times);
        Jira = new JiraPageViewModel(atlassian, settings.AtlassianProblem, shown);
        collector = settings.Telemetry.Otlp;
        RunHistory runs = history = new RunHistory(folders.Runs);
        (this.clock, isDemo, profiles) = (shown, false, settings.Microsoft.Profiles);
        own = new OwnRunbookFile(folders.OwnRunbooksFile);
        team = settings.RunbooksProblem is null ? settings.Runbooks : [];

        // A team runbook isn't said to be removed when the settings file's runbooks couldn't be read.
        copies = new CopiedRunbooks(own, settings.RunbooksProblem is null ? settings.Runbooks : null);
        this.folders = folders;
        rail = new RailLayoutKeeper(RailFile.Read(folders.RailFile), layout => RailFile.Keep(folders.RailFile, layout));
        teamRunbooksFor = session => Runbooks(settings, new RunbookBuilder(session, atlassian, shown, readApis), session.Profile, folders, shown, runs);
        huntLibrary = settings.HuntLibrary;
        Diagnostics = new DiagnosticsPageViewModel(seen, Copy, shown);
        schedules = new ScheduleWatch(clock, ScheduleFile.Read(folders.SchedulesFile, folders.ShiftStartFile), kept => _ = ScheduleFile.Keep(folders.SchedulesFile, kept), RunbookPage, Say);
        AddProfileViewModel? adding = reload is { } readAgain ? new AddProfileViewModel(folders.SettingsFile, settings.Microsoft.Profiles, profile, readAgain) : null;
        Settings = SettingsPage(folders, looks, new SchedulesViewModel(schedules, RunbookPages), shown, new ApisViewModel(readApis, settings.ApisProblem), openDemo, adding);
        Open(profile);
    }

    /// <summary>Makes the app with only the welcome page: no profile, so nothing to sign in to.</summary>
    /// <param name="welcome">The welcome page.</param>
    /// <param name="folders">Where the zoom is kept.</param>
    /// <param name="reload">Reads the settings file again, once the person has written it; null for none.</param>
    public ComposedApp(WelcomePageViewModel welcome, AppFolders folders, Func<string?>? reload = null)
    {
        this.reload = reload;
        Settings = SettingsPage(folders);
        rail = new RailLayoutKeeper(RailFile.Read(folders.RailFile), layout => RailFile.Keep(folders.RailFile, layout));
        Shell = new ShellViewModel([welcome, Settings], null, isDemo: false, stamp.Shown, reload: reload, zoom: Settings.Zoom, rail: rail);
    }

    /// <summary>The Settings page, shared by every profile's frame.</summary>
    public SettingsPageViewModel Settings { get; }

    /// <summary>The frame, with its pages.</summary>
    public ShellViewModel Shell { get; private set; }

    /// <summary>The PIM page, when a profile is open.</summary>
    public PimPageViewModel? Pim { get; private set; }

    /// <summary>The Jira page, when a profile is open.</summary>
    public JiraPageViewModel? Jira { get; }

    public DiagnosticsPageViewModel? Diagnostics { get; }

    /// <summary>Raised when a switch of profile puts another frame in <see cref="Shell" />.</summary>
    public event EventHandler? ShellChanged;

    public bool Exporting => export is not null;

    /// <summary>Which build this is: its version, and the commit it was made from.</summary>
    internal static BuildStamp Stamp { get; } = BuildStamp.Read(typeof(Composition).Assembly);

    // The version alone, for the user agent and telemetry.
    private static string Version => Stamp.Version;

    /// <summary>Looks at both sign-ins, whether the APIs' passwords and tokens are set, and reads the roles, as the app opens. None waits for another.</summary>
    public void Start()
    {
        Started = true;
        Jira?.CheckCommand.Execute(null);
        Settings.Apis?.Refresh();
        StartProfile();
        schedules?.Start();
    }

    /// <summary>
    /// Switches to another profile of the settings file: its frame, made the first time, with its
    /// sign-in looked at and its roles read again once the app has started. Refused while a runbook
    /// runs or a PIM request is open, so nothing goes on unseen behind another profile.
    /// </summary>
    /// <param name="profileName">The profile's name.</param>
    /// <returns>Null once switched, or why the switch was refused.</returns>
    public string? SwitchTo(string profileName)
    {
        if (Busy() is { } reason)
        {
            return reason;
        }

        TenantProfile profile = profiles.FirstOrDefault(each => each.Name == profileName)
            ?? throw new ArgumentException($"There is no profile called {profileName}.", nameof(profileName));
        if (profile.Name != Shell.SignIn?.ProfileName)
        {
            Open(profile);
            ShellChanged?.Invoke(this, EventArgs.Empty);
            if (Started)
            {
                StartProfile();
            }
        }

        return null;
    }

    /// <summary>The name of the profile the app is open on, or null on the welcome page.</summary>
    public string? ProfileName => Shell.SignIn?.ProfileName;

    /// <summary>Whether <see cref="Start" /> has run.</summary>
    public bool Started { get; private set; }

    /// <summary>Whether the settings file has a profile of this name.</summary>
    /// <param name="profileName">The name.</param>
    /// <returns>Whether it has.</returns>
    public bool HasProfile(string profileName) => profiles.Any(each => each.Name == profileName);

    /// <summary>
    /// Stops sending spans and recording requests, for an app being replaced by one read again
    /// from the settings file. Its network and sessions are left alone: a read still under way
    /// finishes on them, unseen, and they go when the app closes.
    /// </summary>
    public void Retire()
    {
        StopWatching();
        schedules?.Dispose();
        export?.Dispose();
        export = null;
        recorder?.Dispose();
    }

    /// <summary>Why the app should not be switched or read again just now, or null: a runbook or a step of one being built running, or a PIM request, a decision, a change to incidents or a Jira record open.</summary>
    /// <returns>The reason, or null.</returns>
    public string? Busy()
    {
        if (Shell.Pages.OfType<RunbookPageViewModel>().FirstOrDefault(page => page.IsRunning) is { } running)
        {
            return AppTexts.ProfilesBusyRun.Format(new TextValue("name", running.Name));
        }

        if (Shell.Pages.OfType<ApprovalsPageViewModel>().Any(page => page.HasDecision))
        {
            return AppTexts.ProfilesBusyDecision.Format();
        }

        if (Shell.Pages.OfType<IncidentsPageViewModel>().Any(page => page.HasTriage))
        {
            return AppTexts.ProfilesBusyTriage.Format();
        }

        if (Shell.Pages.OfType<HuntPageViewModel>().Any(page => page.HasRecord))
        {
            return AppTexts.ProfilesBusyRecord.Format();
        }

        if (Shell.Pages.OfType<DeviceChecksPageViewModel>().Any(page => page.IsWatching))
        {
            return AppTexts.ProfilesBusyWatch.Format();
        }

        if (Shell.Pages.OfType<BuilderPageViewModel>().Any(page => page.IsTrying))
        {
            return AppTexts.ProfilesBusyTrial.Format();
        }

        if (Shell.Pages.OfType<BuilderPageViewModel>().FirstOrDefault(page => page.IsDirty) is { } builder)
        {
            return AppTexts.ProfilesBusyBuilder.Format(new TextValue("name", builder.DraftTitle));
        }

        return Pim?.Request is not null ? AppTexts.ProfilesBusyPim.Format() : null;
    }

    /// <inheritdoc />
    bool IRunbookShelf.IsRunning(string id) => opened.Values.Any(frame =>
        frame.Shell.Pages.OfType<RunbookPageViewModel>().Any(page => page.Id == RunbookPageViewModel.IdFor(id) && page.IsRunning));

    /// <inheritdoc />
    void IRunbookShelf.Put(RunbookSettings runbook)
    {
        // Every profile's frame opened so far gets it, over its own session.
        foreach ((string name, (ShellViewModel Shell, PimPageViewModel Pim) frame) in opened)
        {
            ProfileSession session = sessions!.For(profiles.First(each => each.Name == name));
            List<PageViewModel> pages = [.. frame.Shell.Pages];
            RunbookPageViewModel added = RunbookPage(runbook, session);
            HuntPageViewModel hunt = pages.OfType<HuntPageViewModel>().Single();
            added.Connect(Copy, (step, query) => ShowStepHunt(frame.Shell, hunt, step, query), new FileSaver(), (id, step) => ShowPage(frame.Shell, id, step), new LinkOpener());
            frame.Shell.Put(added, pages.FindIndex(page => page.Id == RunbookPageViewModel.IdFor(RunbookSettings.SetupCheckId)));
        }
    }

    /// <inheritdoc />
    void IRunbookShelf.Take(string id)
    {
        foreach ((ShellViewModel shell, PimPageViewModel _) in opened.Values)
        {
            shell.Take(RunbookPageViewModel.IdFor(id));
        }
    }

    // The page a check's results lead to, such as Alerts for an alerts check, in the frame of the
    // runbook that ran it, set as the step was.
    private static void ShowPage(ShellViewModel? shell, string id, RunbookStep step)
    {
        if (shell?.Pages.FirstOrDefault(page => page.Id == id) is { } page)
        {
            shell.CurrentPage = page;
            (page as IFollowsStep)?.Follow(step);
        }
    }

    // A runbook's hunt step on its frame's Hunting page, as the step runs it (with the lists it was
    // given, when it was given any), to look at its rows and take the hunt further.
    private static void ShowStepHunt(ShellViewModel? shell, HuntPageViewModel hunt, HuntStep step, string query)
    {
        shell?.CurrentPage = hunt;
        hunt.Open(query, step.Window, step.Workspace);
    }

    // The person's own runbooks, after the team's; one with a team runbook's id is left out.
    private List<PageViewModel> OwnPages(ProfileSession session) =>
        [.. (own?.Read().Runbooks ?? []).Where(runbook => team.All(theirs => theirs.Id != runbook.Id)).Select(runbook => RunbookPage(runbook, session))];

    // Its Sign in step leaves alone the services of the steps turned off on this device, read as
    // each run starts, and the page says before a run what the profile's sign-in can't reach.
    private RunbookPageViewModel RunbookPage(RunbookSettings runbook, ProfileSession session)
    {
        Runbook built = new RunbookBuilder(session, atlassian, clock!, apis).Build(runbook, folders is { } off ? () => TurnedOffFile.Read(off.TurnedOffFile, runbook.Id) : null);
        IReadOnlyDictionary<string, StepReach> reach = StepReach.Of(runbook, session.Profile);
        return folders is { } kept
            ? new RunbookPageViewModel(built, new RunbookRunner(clock!), clock!, history!, TurnedOffFile.Read(kept.TurnedOffFile, runbook.Id), off => TurnedOffFile.Keep(kept.TurnedOffFile, runbook.Id, off), RailPlace.OwnRunbook) { Reach = reach, CopyNote = copies?.For(runbook) }
            : new RunbookPageViewModel(built, new RunbookRunner(clock!), clock!, history!, place: RailPlace.OwnRunbook) { Reach = reach, CopyNote = copies?.For(runbook) };
    }

    private void StartProfile()
    {
        Shell.SignIn?.CheckCommand.Execute(null);
        Pim?.RefreshCommand.Execute(null);
        Shell.Pages.OfType<ApprovalsPageViewModel>().FirstOrDefault()?.RefreshCommand.Execute(null);
        Shell.Pages.OfType<IncidentsPageViewModel>().FirstOrDefault()?.RefreshCommand.Execute(null);
        foreach (RunbookPageViewModel runbook in Shell.Pages.OfType<RunbookPageViewModel>())
        {
            runbook.LoadHistoryCommand.Execute(null);
        }
    }

    /// <inheritdoc />
    // Called once the window is drawn: the exporter's assemblies load only then, and only when the
    // settings file names a collector. The demo never sends anything.
    public void StartExport()
    {
        if (collector is not null && export is null)
        {
            export = Export(collector);
        }
    }

    public void Dispose()
    {
        StopWatching();
        schedules?.Dispose();
        // What is waiting goes first, before the parts its spans came from.
        export?.Dispose();
        cliSignIn?.Dispose();
        sessions?.Dispose();
        network?.Dispose();
        probes?.Dispose();
        history?.Dispose();
        recorder?.Dispose();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    // A page being replaced says nothing more: its notes would be about a profile no longer open.
    private void StopWatching()
    {
        foreach (PimPageViewModel page in Shell?.Pages.OfType<PimPageViewModel>() ?? [])
        {
            page.Dispose();
        }
    }

    // A note in the corner of the frame on show.
    private void Say(ToastEventArgs note) => Shell?.Toasts.Show(note);

    // A runbook page by its id, in the frame on show.
    private RunbookPageViewModel? RunbookPage(string id) => RunbookPages().FirstOrDefault(page => page.Id == id);

    // The runbooks a schedule can run: the team's and the person's own, not the setup check.
    // There is no frame yet while the app is put together, when Settings is made.
    private IReadOnlyList<RunbookPageViewModel> RunbookPages() =>
        [.. Shell?.Pages.OfType<RunbookPageViewModel>().Where(page => page.Id != RunbookPageViewModel.IdFor(RunbookSettings.SetupCheckId)) ?? []];

    private static IDisposable Export(Uri collector) => OtlpExport.Start(collector, "ldo-dotnet", Version, AppTelemetry.Sources, CoreTelemetry.Meters);

    // A page for each runbook in the settings file, and none when it has none: runbooks are made
    // on the My runbooks page, so a page that only says how to write one by hand is in the way.
    // Runbooks that cannot be used get a page saying what was wrong: a broken runbook never keeps
    // the profile's own pages from opening, and never goes unsaid.
    private static List<PageViewModel> Runbooks(AppSettings settings, RunbookBuilder builder, TenantProfile profile, AppFolders folders, TimeProvider clock, RunHistory history)
    {
        string settingsFile = folders.SettingsFile;
        if (settings.RunbooksProblem is { } problem)
        {
            return [new RunbookHelpPageViewModel(settingsFile, problem)];
        }

        try
        {
            return [.. settings.Runbooks.Select(runbook => new RunbookPageViewModel(builder.Build(runbook, () => TurnedOffFile.Read(folders.TurnedOffFile, runbook.Id)), new RunbookRunner(clock), clock, history, TurnedOffFile.Read(folders.TurnedOffFile, runbook.Id), off => TurnedOffFile.Keep(folders.TurnedOffFile, runbook.Id, off)) { Reach = StepReach.Of(runbook, profile) })];
        }
        catch (ConfigException broken)
        {
            return [new RunbookHelpPageViewModel(settingsFile, Problem.From(broken))];
        }
    }

    // The clipboard can be held by another program for a moment: that is said, not thrown.
    // The Analyzer page, with the made-up tenant's results open in the demo.
    private AnalyzerPageViewModel Analyzer()
    {
        AnalyzerPageViewModel analyzer = new(new FilePicker(), Copy);
        if (isDemo)
        {
            analyzer.Add(DemoAnalyzer.Reports());
        }

        return analyzer;
    }

    private static bool Copy(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    // The fonts on this computer, by family name, as the font lists show them.
    private static IReadOnlyCollection<string> InstalledFonts() =>
        [.. System.Windows.Media.Fonts.SystemFontFamilies.Select(family => family.Source).Distinct(StringComparer.OrdinalIgnoreCase)];

    // The look read from the person's own file, and kept there whenever a part of it changes; the
    // time zone too, where there are pages to show times on.
    private static SettingsPageViewModel SettingsPage(AppFolders folders, LookKeeper? looks = null, SchedulesViewModel? schedules = null, ShownClock? shown = null, ApisViewModel? apis = null, Action? openDemo = null, AddProfileViewModel? profiles = null)
    {
        LookKeeper keeper = looks ?? new(folders.LookFile);
        Look look = keeper.Current;
        ZoomViewModel zoom = new(look.Zoom, level => _ = keeper.Change(kept => kept with { Zoom = level }));
        TextViewModel text = new(InstalledFonts, look.TextFont, look.CodeFont, look.TextSize, (textFont, codeFont, size) => _ = keeper.Change(kept => kept with { TextFont = textFont, CodeFont = codeFont, TextSize = size }));
        AppearanceViewModel appearance = new(look.Theme, look.Code, (theme, code) => _ = keeper.Change(kept => kept with { Theme = theme, Code = code }), text);
        KqlChecks kql = new(KqlParserFile.Read(folders.KqlParserFile), on => _ = KqlParserFile.Keep(folders.KqlParserFile, on));
        TimesViewModel? times = shown is null ? null : new TimesViewModel(shown, choice => _ = keeper.Change(kept => kept with { Times = choice }));
        return new(zoom, Stamp.Full, folders.SettingsFile, Copy, appearance, new KqlParserViewModel(kql, KustoLicence), schedules, times) { Apis = apis, OpenDemo = openDemo, Profiles = profiles };
    }

    // The licence of Microsoft's KQL parser, shipped beside the app: the person reads it before turning the parser on.
    private static string? KustoLicence()
    {
        try
        {
            return System.IO.File.ReadAllText(System.IO.Path.Join(AppContext.BaseDirectory, "licenses", "Kusto.Language", "LICENSE.txt"));
        }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // The runbooks' pages come first: the day starts there. Diagnostics and Settings come last.
    // Jira, Diagnostics and Settings are the app's, not a profile's, so every profile's frame
    // shows the same ones.
    [MemberNotNull(nameof(Shell), nameof(Pim))]
    private void Open(TenantProfile profile)
    {
        if (!opened.TryGetValue(profile.Name, out (ShellViewModel Shell, PimPageViewModel Pim) frame))
        {
            ProfileSession session = sessions!.For(profile);
            PimPageViewModel pim = new(session, clock!, Copy);
            // The Hunting page's Use in a runbook button: the builder, shown, with the query added,
            // named and described as the library's hunt it is, when it is one.
            ShellViewModel? shell = null;
            BuilderPageViewModel? builder = null;
            void UseInRunbook(string query, HuntWindow window, string? workspace, HuntEntry? entry)
            {
                if (builder is not null)
                {
                    shell?.CurrentPage = builder;
                    builder.AddHunt(query, window, workspace, entry?.Name, entry?.Purpose);
                }
            }

            HuntPageViewModel hunt = new(session.Hunts, isDemo ? DemoTenant.SampleHunt : HuntPageViewModel.Starter, clock, Copy, new FileSaver(), huntLibrary, atlassian, session.HuntsIn, session.Profile.Workspace, Settings.Kql.Checks, UseInRunbook);
            TimelinePageViewModel timeline = new(session, clock!, Copy);

            // The Devices page's Timeline button: the Timeline page, shown, reading that device.
            Task ShowTimelineAsync(string device)
            {
                shell?.CurrentPage = timeline;
                return timeline.OpenAsync(device);
            }

            // The Pivot page's Open in Hunting button: the Hunting page, shown, with the query to run.
            void ShowHunt(string query)
            {
                shell?.CurrentPage = hunt;
                hunt.Query = query;
            }

            PivotPageViewModel pivot = new(session, clock!, Copy, ShowHunt);
            CasesPageViewModel cases = new(session, clock!, Copy, new LinkOpener());
            DetectionsPageViewModel detections = new(session, clock!, Copy, new FileSaver(), new FilePicker(), ShowHunt);

            List<PageViewModel> pages = [new IncidentsPageViewModel(session, clock!, Copy), cases, new AlertsPageViewModel(session, clock!, Copy), new IndicatorsPageViewModel(session, clock!, Copy), new DevicesPageViewModel(session, clock!, Copy, ShowTimelineAsync), new DeviceChecksPageViewModel(session, clock!, Copy), Analyzer(), timeline, pivot, new UsersPageViewModel(session, clock!), new ConditionalAccessPageViewModel(session, clock!, Copy), new ExpiryPageViewModel(session, clock!, Copy), hunt, detections, pim, new ApprovalsPageViewModel(session, clock!)];
            if (Jira is not null)
            {
                pages.Add(Jira);
            }

            // The runbooks are flows a team or a person made of the pages above, so they come after
            // them: the team's, then My runbooks with the person's own beneath it, then the app's
            // own Setup check, last of the profile's pages.
            pages.AddRange(teamRunbooksFor!(session));
            builder = new BuilderPageViewModel(own!, team, this, Copy, new FileSaver(), new FilePicker(), Settings.Kql.Checks, BuilderLists.For(session, atlassian, profiles, clock, apis), huntLibrary, copies, new StepTrials(session, atlassian, clock!, apis));
            pages.Add(builder);
            pages.AddRange(OwnPages(session));
            pages.Add(new RunbookPageViewModel(SetupCheck.For(session, atlassian, apis), new RunbookRunner(clock!), clock!, history!, place: RailPlace.App));
            pages.Add(Diagnostics!);
            pages.Add(Settings);
            foreach (RunbookPageViewModel runbookPage in pages.OfType<RunbookPageViewModel>())
            {
                runbookPage.Connect(Copy, (step, query) => ShowStepHunt(shell, hunt, step, query), new FileSaver(), (id, step) => ShowPage(shell, id, step), new LinkOpener());
            }

            ProfilePickerViewModel picker = new([.. profiles.Select(each => ProfileChoice.Of(each, each.Name == profile.Name))], SwitchTo);
            shell = new(pages, new SignInViewModel(session.SignIn, profile.Name), isDemo, stamp.Shown, picker, reload, clock, Settings.Zoom, rail);
            frame = (shell, pim);
            opened[profile.Name] = frame;
        }

        (Shell, Pim) = frame;
    }
}
