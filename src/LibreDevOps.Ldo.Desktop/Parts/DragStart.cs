using System.Windows;
using System.Windows.Input;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// Starts a drag once the mouse, pressed on an element, has moved far enough, and never a second
/// while one is under way: Windows' drag loop still hands the window mouse moves, and a drag begun
/// inside another would drop twice. A move with the button held after a press somewhere else, such
/// as on a scroll bar, starts nothing.
/// </summary>
internal sealed class DragStart
{
    private Point pressed;
    private bool armed;
    private bool dragging;

    /// <summary>Whether a drag began since the last press, so the click that may follow it is let go.</summary>
    public bool Dragged { get; private set; }

    /// <summary>Notes where the mouse was pressed on an element that can be dragged.</summary>
    /// <param name="relativeTo">What positions are measured from.</param>
    /// <param name="e">The press.</param>
    public void Press(IInputElement relativeTo, MouseButtonEventArgs e)
    {
        pressed = e.GetPosition(relativeTo);
        armed = true;
        Dragged = false;
    }

    /// <summary>Starts the drag if the mouse has moved far enough since the press, and waits for it to end.</summary>
    /// <param name="source">What is dragged.</param>
    /// <param name="relativeTo">What positions are measured from, as for the press.</param>
    /// <param name="e">The move.</param>
    /// <param name="format">The data format the drop target looks for.</param>
    /// <param name="carried">What is carried.</param>
    /// <param name="effect">What the drag may do.</param>
    /// <returns>Whether a drag was started, and has now ended.</returns>
    public bool TryStart(DependencyObject source, IInputElement relativeTo, MouseEventArgs e, string format, object carried, DragDropEffects effect)
    {
        if (!armed || dragging || e.LeftButton != MouseButtonState.Pressed)
        {
            return false;
        }

        Vector moved = e.GetPosition(relativeTo) - pressed;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return false;
        }

        armed = false;
        dragging = true;
        Dragged = true;
        try
        {
            _ = DragDrop.DoDragDrop(source, new DataObject(format, carried), effect);
        }
        finally
        {
            dragging = false;
        }

        return true;
    }
}
