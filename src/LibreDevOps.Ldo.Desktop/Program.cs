using System.Diagnostics;
using LibreDevOps.Ldo.App.Settings;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Where the process starts.</summary>
internal static class Program
{
    /// <summary>The switch that opens the app over the made-up tenant.</summary>
    public const string DemoSwitch = "--demo";

    [STAThread]
    private static int Main(string[] args)
    {
        DesktopApp app = new();

        // Demo mode is chosen as the app starts: it never reads the settings or the network.
        using ComposedApp composed = args.Contains(DemoSwitch, StringComparer.OrdinalIgnoreCase)
            ? Composition.Demo(TimeProvider.System, TimeSpan.FromMilliseconds(300))
            : Composition.FromSettings(AppFolders.ForThisUser(), TimeProvider.System, OpenDemo);
        composed.Start();
        MainWindow window = new(composed.Shell);

        // A switch of profile brings that profile's frame.
        composed.ShellChanged += (_, _) => window.DataContext = composed.Shell;
        window.ContentRendered += (_, _) => composed.StartExport();
        return app.Run(window);
    }

    // A second copy of the app, so the demo never mixes with a real tenant.
    private static void OpenDemo()
    {
        if (Environment.ProcessPath is { } self)
        {
            using Process? demo = Process.Start(new ProcessStartInfo(self, DemoSwitch) { UseShellExecute = false });
        }
    }
}
