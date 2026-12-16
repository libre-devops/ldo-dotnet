using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibreDevOps.Ldo.App.Shell;

namespace LibreDevOps.Ldo.Desktop.Shell;

/// <summary>The frame round every page: the header band, the list of pages, the page on show, the status bar and the command palette.</summary>
public sealed partial class ShellView : UserControl
{
    /// <summary>Makes the view.</summary>
    public ShellView() => InitializeComponent();

    private CommandPaletteViewModel? Commands => (DataContext as ShellViewModel)?.Palette;

    private ProfilePickerViewModel? Profiles => (DataContext as ShellViewModel)?.Profiles;

    // Typing goes straight into the filter as the picker opens.
    private void OnProfilesShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = ProfilesQuery.Focus();
        }
    }

    // A click outside the picker closes it.
    private void OnProfilesBackdrop(object sender, MouseButtonEventArgs e) => Profiles?.CloseCommand.Execute(null);

    // A click on a profile switches to it, as Enter would.
    private void OnProfileClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: ProfileChoice choice })
        {
            Profiles?.ChooseCommand.Execute(choice);
        }
    }

    // Typing goes straight into the palette as it opens.
    private void OnPaletteShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            _ = PaletteQuery.Focus();
        }
    }

    // A click outside the palette closes it.
    private void OnPaletteBackdrop(object sender, MouseButtonEventArgs e) => Commands?.CloseCommand.Execute(null);

    // A click on an item runs it, as Enter would.
    private void OnPaletteClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: PaletteItem item })
        {
            Commands?.RunCommand.Execute(item);
        }
    }
}
