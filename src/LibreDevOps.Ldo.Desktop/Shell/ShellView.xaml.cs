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
            // Once everything else is done (the menu that asked for the folder closed and focus given
            // back, the rail's new lines laid out and loaded), or the box would lose the keyboard at
            // once, keeping "New folder" before a key is typed.
            _ = box.Dispatcher.InvokeAsync(
                () =>
                {
                    _ = box.Focus();
                    box.SelectAll();
                },
                DispatcherPriority.ContextIdle);
        }
    }

    // A rail menu's choice is carried out once its menu has closed and given the keyboard back. A
    // choice can remake the rail's lines, the one the menu belongs to among them: carried out with
    // the menu still open, the menu would give the keyboard back to a line no longer there, and a
    // new folder's name box, shown meanwhile, would never have it.
    private void OnRailMenuClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: RailMenuAction action })
        {
            _ = Dispatcher.InvokeAsync(() => action.Command.Execute(null), DispatcherPriority.ContextIdle);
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
