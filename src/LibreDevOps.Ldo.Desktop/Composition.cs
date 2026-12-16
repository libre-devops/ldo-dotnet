using LibreDevOps.Ldo.App.Hunt;
using LibreDevOps.Ldo.App.Pim;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Core.Runbooks;
using LibreDevOps.Ldo.Demo;
using LibreDevOps.Ldo.Demo.Hunting;
using LibreDevOps.Ldo.Demo.Pim;
using LibreDevOps.Ldo.Demo.Runbooks;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Puts the app together: the one place that knows which engine stands behind the pages.</summary>
internal static class Composition
{
    /// <summary>Makes the app over the made-up tenant. Nothing in it reaches the network.</summary>
    /// <param name="clock">Tells the time.</param>
    /// <returns>The frame, with its pages.</returns>
    public static ShellViewModel Demo(TimeProvider clock)
    {
        RunbookPageViewModel runs = new(DemoRunbooks.Windows11DailyChecks(clock), new RunbookRunner(clock), clock);
        HuntPageViewModel hunt = new(new DemoHuntRunner(), DemoHuntRunner.SampleQuery);
        PimPageViewModel pim = new(DemoPim.Roles(clock.GetUtcNow()), clock);
        string version = typeof(Composition).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        return new ShellViewModel([runs, hunt, pim], DemoTenant.ProfileName, isDemo: true, version);
    }
}
