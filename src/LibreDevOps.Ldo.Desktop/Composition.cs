using System.Diagnostics.CodeAnalysis;
using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.App.Welcome;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.Core.Http;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;
using LibreDevOps.Ldo.MicrosoftCloud.Profiles;
using LibreDevOps.Ldo.MicrosoftCloud.SignIn;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Puts the app together: the one place that knows which engine stands behind the pages.</summary>
internal static class Composition
{
    /// <summary>Makes the app over the made-up tenant. The real engine runs, over the made-up tenant's network: nothing leaves the machine.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes, so a run can be watched.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp Demo(TimeProvider clock, TimeSpan latency) => new(clock, latency);

    /// <summary>
    /// Makes the app for what the settings say: their default profile, or the welcome page when
    /// there is none or the file cannot be used. It is not started: nothing is asked of a
    /// service, or of the Azure CLI, until <see cref="ComposedApp.Start" />.
    /// </summary>
    /// <param name="folders">Where the settings are.</param>
    /// <param name="clock">Tells the time.</param>
    /// <param name="openDemo">Opens a copy of the app over the made-up tenant.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp FromSettings(AppFolders folders, TimeProvider clock, Action openDemo)
    {
        ProfileSettings settings;
        Problem? problem = null;
        try
        {
            settings = AppSettings.Load(folders.SettingsFile).Microsoft;
        }
        catch (LdoException error)
        {
            settings = ProfileSettings.Empty;
            problem = Problem.From(error);
        }

        return settings.Default is { } profile
            ? new ComposedApp(profile, folders, clock)
            : new ComposedApp(new WelcomePageViewModel(folders.SettingsFile, problem, openDemo));
    }
}

/// <summary>The app as put together: its frame, and what it runs on, let go of when the app ends.</summary>
internal sealed class ComposedApp : IDisposable
{
    private readonly IDisposable? network;
    private readonly ProfileSessions? sessions;

    /// <summary>Makes the made-up tenant's network and a session on it, and the pages over that session.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes.</param>
    public ComposedApp(TimeProvider clock, TimeSpan latency)
    {
        DemoNetwork demo = new(clock, strict: false, latency);
        network = demo;
        sessions = new ProfileSessions(DemoTenant.Parts(clock, demo));
        Open(sessions.For(DemoTenant.Profile), clock, isDemo: true);
    }

    /// <summary>Makes the pages over a real profile: the network, and sign-in through Azure.Identity.</summary>
    /// <param name="profile">The profile.</param>
    /// <param name="folders">Where the sign-in records are kept.</param>
    /// <param name="clock">Tells the time.</param>
    public ComposedApp(TenantProfile profile, AppFolders folders, TimeProvider clock)
    {
        HttpTransport transport = new();
        network = transport;
        sessions = new ProfileSessions(new EngineParts
        {
            Clock = clock,
            Transport = transport,
            Credentials = new AzureIdentityCredentials(new SignInRecords(folders.SignIns), SignInOptions.Default, clock),
            UserAgent = $"ldo-dotnet/{Version}",
        });
        Open(sessions.For(profile), clock, isDemo: false);
    }

    /// <summary>Makes the app with only the welcome page: no profile, so nothing to sign in to.</summary>
    /// <param name="welcome">The welcome page.</param>
    public ComposedApp(WelcomePageViewModel welcome) => Shell = new ShellViewModel([welcome], null, isDemo: false, Version);

    /// <summary>The frame, with its pages.</summary>
    public ShellViewModel Shell { get; private set; }

    /// <summary>The PIM page, when a profile is open.</summary>
    public PimPageViewModel? Pim { get; private set; }

    private static string Version => typeof(Composition).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>Looks at the sign-in and reads the roles, as the app opens. Neither waits for the other.</summary>
    public void Start()
    {
        Shell.SignIn?.CheckCommand.Execute(null);
        Pim?.RefreshCommand.Execute(null);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        sessions?.Dispose();
        network?.Dispose();
    }

    // The demo has the daily checks runbook, whose record step is still made up; a real profile
    // has the pages that run wholly on the engine.
    [MemberNotNull(nameof(Shell), nameof(Pim))]
    private void Open(ProfileSession session, TimeProvider clock, bool isDemo)
    {
        Pim = new PimPageViewModel(session, clock);
        HuntPageViewModel hunt = new(session.Hunts, isDemo ? DemoTenant.SampleHunt : HuntPageViewModel.Starter);
        List<PageViewModel> pages = isDemo
            ? [new RunbookPageViewModel(DemoRunbooks.Windows11DailyChecks(session, clock), new RunbookRunner(clock), clock), hunt, Pim]
            : [hunt, Pim];
        Shell = new ShellViewModel(pages, new SignInViewModel(session.SignIn, session.Profile.Name), isDemo, Version);
    }
}
