namespace LibreDevOps.Ldo.Desktop;

/// <summary>Where the process starts.</summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        DesktopApp app = new();

        // Until sign-in is written there is only the made-up tenant to open over.
        return app.Run(new MainWindow(Composition.Demo(TimeProvider.System)));
    }
}
