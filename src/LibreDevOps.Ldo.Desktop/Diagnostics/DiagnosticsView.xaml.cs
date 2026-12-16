using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Diagnostics;

/// <summary>The diagnostics page: the requests sent, newest first, and the one chosen in full.</summary>
public sealed partial class DiagnosticsView : UserControl
{
    /// <summary>Makes the view.</summary>
    public DiagnosticsView() => InitializeComponent();
}
