using System.Windows;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>Where the process starts.</summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Application app = new();
        return app.Run(new MainWindow());
    }
}
