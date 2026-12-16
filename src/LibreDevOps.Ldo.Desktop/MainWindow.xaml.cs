using System.Windows;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.Desktop;

/// <summary>The one window.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Makes the window round a frame.</summary>
    /// <param name="shell">The frame the window shows.</param>
    public MainWindow(ShellViewModel shell)
    {
        InitializeComponent();
        DataContext = shell;
    }
}
