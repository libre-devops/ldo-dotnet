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

        // First, so everything made below, and every read started, comes back on this thread.
        UiContext.Install(app.Dispatcher);

        // Demo mode is chosen as the app starts: it never reads the settings or the network, so
        // there is nothing to read again.
        bool demo = args.Contains(DemoSwitch, StringComparer.OrdinalIgnoreCase);
        AppFolders folders = AppFolders.ForThisUser();
        using AppHost host = new(reload => demo
            ? Composition.Demo(TimeProvider.System, TimeSpan.FromMilliseconds(300))
            : Composition.FromSettings(folders, TimeProvider.System, OpenDemo, reload));
        host.Current.Start();
        MainWindow window = new(host.Shell);

        // A switch of profile, or the settings file read again, brings another frame.
        host.ShellChanged += (_, _) => window.DataContext = host.Shell;

        // A change to the settings file is told in the status bar, and read when the person says.
        using SettingsWatcher? watcher = demo ? null : new SettingsWatcher(folders.SettingsFile, TimeProvider.System);
        watcher?.Changed += (_, _) => host.SettingsFileChanged();
        window.ContentRendered += (_, _) => host.Current.StartExport();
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
