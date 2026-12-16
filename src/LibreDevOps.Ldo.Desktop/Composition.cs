using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Network;
using LibreDevOps.Ldo.Demo.Runbooks;
using LibreDevOps.Ldo.MicrosoftCloud;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Puts the app together: the one place that knows which engine stands behind the pages.</summary>
internal static class Composition
{
    /// <summary>Makes the app over the made-up tenant. The real engine runs, over the made-up tenant's network: nothing leaves the machine.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <returns>The frame with its pages, and what it runs on.</returns>
    public static ComposedApp Demo(TimeProvider clock)
    {
        // Each part is let go of here unless the app was made and took it.
        DemoNetwork? network = null;
        ProfileSessions? sessions = null;
        try
        {
            network = new DemoNetwork(clock, strict: false);
            sessions = new ProfileSessions(DemoTenant.Parts(clock, network));
            ProfileSession session = sessions.For(DemoTenant.Profile);
            PimPageViewModel pim = new(session, clock);
            RunbookPageViewModel runs = new(DemoRunbooks.Windows11DailyChecks(clock), new RunbookRunner(clock), clock);
            HuntPageViewModel hunt = new(session.Hunts, DemoHuntRunner.SampleQuery);
            string version = typeof(Composition).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            ShellViewModel shell = new([runs, hunt, pim], DemoTenant.ProfileName, isDemo: true, version);
            ComposedApp app = new(shell, pim, [sessions, network]);
            (network, sessions) = (null, null);
            pim.RefreshCommand.Execute(null);
            return app;
        }
        finally
        {
            sessions?.Dispose();
            network?.Dispose();
        }
    }
}

/// <summary>The app as put together: its frame, and what it runs on, let go of when the app ends.</summary>
/// <param name="shell">The frame.</param>
/// <param name="pim">The PIM page.</param>
/// <param name="parts">What the app runs on, in the order they are let go of.</param>
internal sealed class ComposedApp(ShellViewModel shell, PimPageViewModel pim, IReadOnlyList<IDisposable> parts) : IDisposable
{
    /// <summary>The frame, with its pages.</summary>
    public ShellViewModel Shell { get; } = shell;

    /// <summary>The PIM page.</summary>
    public PimPageViewModel Pim { get; } = pim;

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (IDisposable part in parts)
        {
            part.Dispose();
        }
    }
}
