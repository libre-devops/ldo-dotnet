using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Approvals;

/// <summary>The approvals page: the PIM requests waiting on the person, what the one chosen asked for, and a decision on it.</summary>
public sealed partial class ApprovalsView : UserControl
{
    /// <summary>Makes the view.</summary>
    public ApprovalsView() => InitializeComponent();

    // A decision opened takes the focus, so the reason can be typed straight away and Esc closes it.
    private void OnDecisionShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => DecisionLayer.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
        }
    }
}
