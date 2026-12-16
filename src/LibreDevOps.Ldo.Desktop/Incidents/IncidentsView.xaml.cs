using System.Windows.Controls;
using System.Windows.Input;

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

    private void OnFilterKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && FilterBox.Text.Length > 0)
        {
            FilterBox.Clear();
            e.Handled = true;
        }
    }
}
