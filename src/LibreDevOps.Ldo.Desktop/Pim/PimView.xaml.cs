using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Pim;

/// <summary>The PIM page: the tabs, the filter and chips, and the table of roles by area.</summary>
public sealed partial class PimView : UserControl
{
    /// <summary>Makes the view.</summary>
    public PimView() => InitializeComponent();

    // A request opened puts the focus in it, so the keys go to it rather than the page behind.
    private void OnRequestShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => RequestLayer.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
        }
    }

    // Ctrl+F puts the focus in the filter from anywhere on the page.
    private void OnPageKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            _ = FilterBox.Focus();
            FilterBox.SelectAll();
            e.Handled = true;
        }
    }

    // Esc clears the filter.
    private void OnFilterKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && FilterBox.Text.Length > 0)
        {
            FilterBox.Clear();
            e.Handled = true;
        }
    }
}
