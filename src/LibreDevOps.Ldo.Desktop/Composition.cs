using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Puts the app together: the one place that knows which engine stands behind the pages.</summary>
internal static class Composition
{
    /// <summary>Makes the app over the made-up tenant and starts it looking. The real engine runs, over the made-up tenant's network: nothing leaves the machine.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes, so a run can be watched.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp Demo(TimeProvider clock, TimeSpan latency)
    {
        ComposedApp app = new(clock, latency);
        app.Start();
        return app;
    }
}

/// <summary>The app as put together over the made-up tenant: its frame, and what it runs on, let go of when the app ends.</summary>
internal sealed class ComposedApp : IDisposable
{
    private readonly DemoNetwork network;
    private readonly ProfileSessions sessions;

    /// <summary>Makes the made-up tenant's network and a session on it, and the pages over that session.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <param name="latency">How long each of the made-up tenant's answers takes.</param>
    public ComposedApp(TimeProvider clock, TimeSpan latency)
    {
        network = new DemoNetwork(clock, strict: false, latency);
        sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
        ProfileSession session = sessions.For(DemoTenant.Profile);
        Pim = new PimPageViewModel(session, clock);
        RunbookPageViewModel runs = new(DemoRunbooks.Windows11DailyChecks(session, clock), new RunbookRunner(clock), clock);
        HuntPageViewModel hunt = new(session.Hunts, DemoTenant.SampleHunt);
        string version = typeof(Composition).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        Shell = new ShellViewModel([runs, hunt, Pim], new SignInViewModel(session.SignIn, DemoTenant.ProfileName), isDemo: true, version);
    }

    /// <summary>The frame, with its pages.</summary>
    public ShellViewModel Shell { get; }

    /// <summary>The PIM page.</summary>
    public PimPageViewModel Pim { get; }

    /// <summary>Looks at the sign-in and reads the roles, as the app opens. Neither waits for the other.</summary>
    public void Start()
    {
        Shell.SignIn.CheckCommand.Execute(null);
        Pim.RefreshCommand.Execute(null);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        sessions.Dispose();
        network.Dispose();
    }
}
