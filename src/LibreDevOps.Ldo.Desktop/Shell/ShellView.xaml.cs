using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using LibreDevOps.Ldo.App.Shell;
using LibreDevOps.Ldo.Desktop.Parts;

namespace LibreDevOps.Ldo.Desktop.Shell;

/// <summary>The frame round every page: the header band, the list of pages, the page on show, the status bar and the command palette.</summary>
public sealed partial class ShellView : UserControl
{
    /// <summary>Makes the view.</summary>
    public ShellView() => InitializeComponent();

    private const string RailFormat = "ldo-dotnet/rail-runbook";

    private readonly DragStart railDrag = new();

    private CommandPaletteViewModel? Commands => (DataContext as ShellViewModel)?.Palette;

    private RailViewModel? Rail => (DataContext as ShellViewModel)?.Rail;

    private ProfilePickerViewModel? Profiles => (DataContext as ShellViewModel)?.Profiles;

    // Typing goes straight into the filter as the picker opens: once it is drawn, as for the palette.
    private void OnProfilesShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            FocusSoon(ProfilesQuery);
        }
    }

    // An existing folder's box shows when its name is to be changed.
    private void OnRenameShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
        {
            FocusSoon(box);
        }
    }

    // A new folder's line is made already being named, so its box is loaded showing and no
    // change of visibility tells of it: CI's click-through found the box never had the keyboard.
    private void OnRenameLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box)
        {
            FocusSoon(box);
        }
    }

    // Once everything else is done (a menu closed and the keyboard given back, the rail's new
    // lines laid out and loaded), so nothing takes the keyboard from the box before a key is typed.
    private static void FocusSoon(TextBox box) =>
        _ = box.Dispatcher.InvokeAsync(
            () =>
            {
                if (box.IsVisible && !box.IsKeyboardFocused)
                {
                    _ = box.Focus();
                    box.SelectAll();
                }
            },
            DispatcherPriority.ContextIdle);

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

    private void OnRailRowDown(object sender, MouseButtonEventArgs e) => railDrag.Press(this, e);

    // One of the person's own runbooks can be dragged onto a folder, or out of one onto My runbooks.
    private void OnRailRowMove(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RailPageEntry { CanFile: true } entry } row
            && railDrag.TryStart(row, this, e, RailFormat, entry.Page.Id, DragDropEffects.Move))
        {
            foreach (RailEntry line in Rail?.Entries ?? [])
            {
                line.IsDropTarget = false;
            }
        }
    }

    private void OnRailDragOver(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RailEntry target })
        {
            target.IsDropTarget = e.Data.GetData(RailFormat) is string page && Rail?.CanDrop(target, page) == true;
            e.Effects = target.IsDropTarget ? DragDropEffects.Move : DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void OnRailDragLeave(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RailEntry target })
        {
            target.IsDropTarget = false;
        }
    }

    // Carried out once the drag has ended: the drop remakes the rail's lines, the one dragged among them.
    private void OnRailDrop(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RailEntry target } && e.Data.GetData(RailFormat) is string page)
        {
            target.IsDropTarget = false;
            _ = Dispatcher.InvokeAsync(() => Rail?.Drop(target, page), DispatcherPriority.ContextIdle);
        }

        e.Handled = true;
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
    // As the palette is shown its box is not yet visible itself, and a box that is not visible
    // cannot take the keyboard: so it takes it once the palette is drawn.
    private void OnPaletteShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            FocusSoon(PaletteQuery);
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

    // Each note is read out once, as it comes. An element with no automation peer cannot be read
    // out, and is left alone rather than stopping the app.
    private void OnToastShown(object sender, RoutedEventArgs e)
    {
        if (sender is UIElement note && UIElementAutomationPeer.CreatePeerForElement(note) is { } peer)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    private void OnToastPointer(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ToastViewModel toast } note)
        {
            toast.IsPointedAt = note.IsMouseOver;
        }
    }

    // The change itself is not needed, so it is a discard: WPF's first pass over a view with one of
    // this assembly's own elements (the note's frame) does not wire this up, and the analyser, seeing
    // no use of it, would otherwise ask for the argument to go.
    private void OnToastFocus(object sender, DependencyPropertyChangedEventArgs _)
    {
        if (sender is FrameworkElement { DataContext: ToastViewModel toast } note)
        {
            toast.HasFocus = note.IsKeyboardFocusWithin;
        }
    }
}
