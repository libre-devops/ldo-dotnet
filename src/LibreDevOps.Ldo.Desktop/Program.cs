using System.Diagnostics;
using LibreDevOps.Ldo.App.Diagnostics;
using LibreDevOps.Ldo.App.Settings;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Desktop.Settings;
using LibreDevOps.Ldo.Desktop.Themes;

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
        AppFolders folders = AppFolders.ForThisUser(WindowsPackage.FamilyName());

        // A failure nothing else caught leaves a report. On the window's thread the app carries
        // on and says where the report is, unless it keeps failing; elsewhere it cannot.
        CrashReports crashes = new(folders.Crashes, TimeProvider.System, ComposedApp.Stamp.Full);
        Action<ToastEventArgs>? notify = null;
        app.DispatcherUnhandledException += (_, failure) =>
        {
            CrashRecord record = crashes.Record(failure.Exception, CrashPlace.Window);
            failure.Handled = record.CarryOn;
            if (record.CarryOn)
            {
                notify?.Invoke(new ToastEventArgs(record.Note, isFailure: true));
            }
        };
        AppDomain.CurrentDomain.UnhandledException += (_, failure) =>
        {
            if (failure.ExceptionObject is Exception error)
            {
                _ = crashes.Record(error, CrashPlace.Process);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, failure) =>
        {
            _ = crashes.Record(failure.Exception, CrashPlace.Task);
            failure.SetObserved();
        };

        using AppHost host = new(
            reload => demo
                ? Composition.Demo(TimeProvider.System, TimeSpan.FromMilliseconds(300))
                : Composition.FromSettings(folders, TimeProvider.System, OpenDemo, reload),
            demo ? null : () => AppHost.TextOf(folders.SettingsFile));
        // The shell of the moment: a switch of profile brings another.
        void Notify(ToastEventArgs note) => host.Shell.Toasts.Show(note);
        notify = Notify;
        host.Current.Start();

        // The look chosen, drawn before the window is made, and the title bar to match it.
        using WindowsLook windows = new(app.Dispatcher);
        using Appearance appearance = new(app.Resources, windows);
        appearance.Follow(host.Current.Settings.Appearance);
        MainWindow window = new(host.Shell);
        window.SourceInitialized += (_, _) => TitleBar.Paint(window, appearance.TitleBar);
        appearance.Painted += (_, _) => TitleBar.Paint(window, appearance.TitleBar);

        // A switch of profile, or the settings file read again, brings another frame.
        host.ShellChanged += (_, _) =>
        {
            window.DataContext = host.Shell;
            appearance.Follow(host.Current.Settings.Appearance);
        };

        // A change to the settings file is told in the status bar, and read when the person says.
        using SettingsWatcher? watcher = demo ? null : new SettingsWatcher(folders.SettingsFile, TimeProvider.System);
        watcher?.Changed += (_, _) => host.SettingsFileChanged();
        window.ContentRendered += (_, _) => host.Current.StartExport();

        // Windows signing out or shutting down does not close the window first: it asks the app,
        // which asks the person about work not saved as closing the window does.
        app.SessionEnding += (_, ending) => ending.Cancel = !window.MayClose();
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
