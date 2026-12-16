using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LibreDevOps.Ldo.Desktop.Incidents;

/// <summary>The incidents page: the queue, most severe first, and the incident chosen.</summary>
public sealed partial class IncidentsView : UserControl
{
    /// <summary>Makes the view.</summary>
    public IncidentsView() => InitializeComponent();

    // Ctrl+F from anywhere on the page goes to the filter; Esc in it clears it.
    private void OnFind(object sender, ExecutedRoutedEventArgs e)
    {
        FilterBox.Focus();
        FilterBox.SelectAll();
    }

    // The change overlay takes the keyboard when it opens, so Tab stays in it and Esc closes it.
    private void OnTriageShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => TriageLayer.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
        }
    }

    private void OnFilterKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && FilterBox.Text.Length > 0)
        {
            FilterBox.Clear();
            e.Handled = true;
        }
    }
}
