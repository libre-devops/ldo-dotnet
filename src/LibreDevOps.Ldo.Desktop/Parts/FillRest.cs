using System.Windows;
using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Parts;

/// <summary>
/// The part of a page that scrolls which fills what is left of the window, and asks for no more than
/// its MinHeight. A page that scrolls measures with no limit on height: measured as it is, this part
/// would ask for all its content and make the page as long, so the scrollers inside it would never
/// scroll. Asked like that, it measures its content at its MinHeight, so in a tall window it fills
/// the rest, and in a short one the page grows by that much and scrolls, where before the part was
/// squeezed to nothing.
/// </summary>
public sealed class FillRest : Decorator
{
    /// <inheritdoc />
    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is not { } child)
        {
            return default;
        }

        Size room = double.IsPositiveInfinity(constraint.Height) ? new Size(constraint.Width, MinHeight) : constraint;
        child.Measure(room);
        return new Size(child.DesiredSize.Width, Math.Min(child.DesiredSize.Height, room.Height));
    }
}
