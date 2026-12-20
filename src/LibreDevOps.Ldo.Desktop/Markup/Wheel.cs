using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// For a scroller inside a page that scrolls down: a turn of the wheel it cannot use scrolls the
/// page as if the scroller were not there. For one that only goes sideways that is every turn, and
/// Shift with the wheel scrolls it sideways; for one that goes down, as a pane of details does, it is
/// every turn while all it holds is in sight. Without this, a ScrollViewer keeps every turn of the
/// wheel, even one it cannot use. A list inside it that scrolls down, as a table's rows do, keeps a
/// turn over it.
/// </summary>
public static class Wheel
{
    /// <summary>Whether the wheel is passed on to the page.</summary>
    public static readonly DependencyProperty PassOnProperty = DependencyProperty.RegisterAttached(
        "PassOn", typeof(bool), typeof(Wheel), new PropertyMetadata(false, OnPassOnChanged));

    /// <summary>Whether the wheel is passed on to the page.</summary>
    /// <param name="viewer">The scroller.</param>
    /// <returns>True when it is.</returns>
    public static bool GetPassOn(DependencyObject viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        return (bool)viewer.GetValue(PassOnProperty);
    }

    /// <summary>Sets whether the wheel is passed on to the page.</summary>
    /// <param name="viewer">The scroller.</param>
    /// <param name="value">True to pass it on.</param>
    public static void SetPassOn(DependencyObject viewer, bool value)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        viewer.SetValue(PassOnProperty, value);
    }

    /// <summary>What a turn of the wheel does to a scroller that passes it on: true when handled.</summary>
    /// <param name="viewer">The scroller.</param>
    /// <param name="delta">The wheel's turn: positive away from the person.</param>
    /// <param name="sideways">Whether Shift is held.</param>
    /// <returns>True when the scroller used it or passed it on.</returns>
    public static bool Turn(ScrollViewer viewer, int delta, bool sideways)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        if (sideways && viewer.ScrollableWidth > 0)
        {
            viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset - delta);
            return true;
        }

        if (viewer.ScrollableHeight > 0 || VisualTreeHelper.GetParent(viewer) is not UIElement parent)
        {
            return false;
        }

        parent.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = viewer });
        return true;
    }

    private static void OnPassOnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is ScrollViewer viewer)
        {
            viewer.PreviewMouseWheel -= OnWheel;
            if (e.NewValue is true)
            {
                viewer.PreviewMouseWheel += OnWheel;
            }
        }
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        bool sideways = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (!e.Handled && sender is ScrollViewer viewer && ((sideways && viewer.ScrollableWidth > 0) || !InList(e.OriginalSource as DependencyObject, viewer)))
        {
            e.Handled = Turn(viewer, e.Delta, sideways);
        }
    }

    // Whether the wheel was turned over a list inside the scroller that scrolls down, as the rows of a
    // table that scrolls sideways are: the list keeps it, as it would with no scroller round it.
    private static bool InList(DependencyObject? source, ScrollViewer viewer)
    {
        for (DependencyObject? at = source; at is not null && at != viewer; at = at is Visual ? VisualTreeHelper.GetParent(at) : LogicalTreeHelper.GetParent(at))
        {
            if (at is ScrollViewer { ScrollableHeight: > 0 })
            {
                return true;
            }
        }

        return false;
    }
}
