namespace LibreDevOps.Ldo.Desktop;

/// <summary>Where the process starts.</summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        DesktopApp app = new();

        // Until profiles are written there is only the made-up tenant to open over.
        using ComposedApp composed = Composition.Demo(TimeProvider.System, TimeSpan.FromMilliseconds(300));
        return app.Run(new MainWindow(composed.Shell));
    }
}
