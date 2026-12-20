using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibreDevOps.Ldo.App.Hunt;

namespace LibreDevOps.Ldo.Desktop.Hunt;

/// <summary>The hunting page: the KQL editor, what the checks found, the table the query gave, and the picker that opens a hunt.</summary>
public sealed partial class HuntView : UserControl
{
    /// <summary>Makes the view.</summary>
    public HuntView() => InitializeComponent();

    private HuntPageViewModel? Hunt => DataContext as HuntPageViewModel;

    // Typing goes straight into the picker's filter as it opens.
    private void OnPickerShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => PickerFilter.Focus(), System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    // Typing goes straight into the issue's key as a record opens.
    private void OnRecordShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = Dispatcher.BeginInvoke(() => RecordIssue.Focus(), System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    // A click outside the picker closes it.
    private void OnPickerBackdrop(object sender, MouseButtonEventArgs e) => Hunt?.ClosePickerCommand.Execute(null);

    private void OnPickerClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: HuntChoice choice })
        {
            Hunt?.Picker?.OpenCommand.Execute(choice);
        }
    }
}
