using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Shell;

/// <summary>
/// A note's frame, which UI Automation can see. WPF gives a plain border no automation peer, so a
/// screen reader was never told of a note, and asking for the border's peer to tell it gave nothing,
/// which stopped the app as the first note showed.
/// </summary>
public sealed class NoteBorder : Border
{
    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
