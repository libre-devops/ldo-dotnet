using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>
/// For a scroller that only goes sideways, inside a page that scrolls down: the mouse wheel
/// scrolls the page as if the scroller were not there, and Shift with the wheel scrolls it
/// sideways. Without this, a ScrollViewer keeps every turn of the wheel, even one it cannot use.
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
        if (!e.Handled && sender is ScrollViewer viewer)
        {
            e.Handled = Turn(viewer, e.Delta, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        }
    }
}
