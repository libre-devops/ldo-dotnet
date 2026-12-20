using System.ComponentModel;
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

    /// <summary>
    /// Whether the window may close now, as it closes or Windows ends the session. The frame decides:
    /// with work not saved it shows the page that holds it, asking Save, Don't save or Cancel, and
    /// closes the window itself once the person has answered.
    /// </summary>
    /// <returns>Whether nothing would be lost.</returns>
    public bool MayClose() => DataContext is not ShellViewModel shell || shell.MayClose(Close);

    /// <inheritdoc />
    protected override void OnClosing(CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        e.Cancel = e.Cancel || !MayClose();
        base.OnClosing(e);
    }
}
