using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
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

    // A folder's name is ready to be typed over as its box appears.
    private void OnRenameShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
        {
            // Once the menu that asked for the folder has closed and given focus back to where it
            // was, or the box would lose it at once, and keep "New folder" before a key is typed.
            _ = box.Dispatcher.InvokeAsync(
                () =>
                {
                    _ = box.Focus();
                    box.SelectAll();
                },
                DispatcherPriority.Input);
        }
    }

    // Leaving the box keeps the name typed, as Enter would; Escape has already put it back.
    private void OnRenameLeft(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox { DataContext: RailGroupEntry folder })
        {
            folder.CommitRenameCommand.Execute(null);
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

    // Each note is read out once, as it comes.
    private void OnToastShown(object sender, RoutedEventArgs e)
    {
        if (sender is UIElement note)
        {
            UIElementAutomationPeer.CreatePeerForElement(note).RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    private void OnToastPointer(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ToastViewModel toast } note)
        {
            toast.IsPointedAt = note.IsMouseOver;
        }
    }

    private void OnToastFocus(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ToastViewModel toast } note)
        {
            toast.HasFocus = note.IsKeyboardFocusWithin;
        }
    }
}
