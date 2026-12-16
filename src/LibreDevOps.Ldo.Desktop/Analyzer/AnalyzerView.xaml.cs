using System.Windows;
using System.Windows.Controls;
using LibreDevOps.Ldo.App.Analyzer;

namespace LibreDevOps.Ldo.Desktop.Analyzer;

/// <summary>The Analyzer page: what MDE Client Analyzer results found, opened or dropped here.</summary>
public sealed partial class AnalyzerView : UserControl
{
    /// <summary>Makes the view.</summary>
    public AnalyzerView() => InitializeComponent();

    // Files dragged over the page are taken as results to open; anything else is not taken.
    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (DataContext is AnalyzerPageViewModel page && e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            page.DropCommand.Execute(paths);
            e.Handled = true;
        }
    }
}
